USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Course_Save
    @course_id INT = NULL OUTPUT,
    @course_title VARCHAR(150),
    @credits TINYINT,
    @type_id INT,
    @department_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@course_title)), '') IS NULL OR @credits IS NULL OR @credits = 0
        THROW 50100, 'A course title and positive credits are required.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Course_Types WHERE type_id = @type_id)
        THROW 50101, 'Course type does not exist.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE department_id = @department_id)
        THROW 50102, 'Department does not exist.', 1;

    IF @course_id IS NULL
    BEGIN
        INSERT dbo.Courses (course_title, credits, type_id, department_id)
        VALUES (LTRIM(RTRIM(@course_title)), @credits, @type_id, @department_id);
        SET @course_id = CONVERT(INT, SCOPE_IDENTITY());
    END
    ELSE
    BEGIN
        UPDATE dbo.Courses
        SET course_title = LTRIM(RTRIM(@course_title)), credits = @credits,
            type_id = @type_id, department_id = @department_id
        WHERE course_id = @course_id;
        IF @@ROWCOUNT = 0
            THROW 50103, 'Course does not exist.', 1;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.pr_Course_Prerequisites_Save
    @course_id INT,
    @prerequisite_ids VARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @type_id INT, @department_id INT;
        SELECT @type_id = type_id, @department_id = department_id
        FROM dbo.Courses WHERE course_id = @course_id;
        IF @type_id IS NULL THROW 50103, 'Course does not exist.', 1;

        DECLARE @ids TABLE (course_id INT PRIMARY KEY);
        IF EXISTS (SELECT 1 FROM STRING_SPLIT(COALESCE(@prerequisite_ids, ''), ',')
                   WHERE TRY_CONVERT(INT, value) IS NULL)
            THROW 50104, 'Invalid prerequisite selection.', 1;
        INSERT @ids SELECT DISTINCT CONVERT(INT, value)
        FROM STRING_SPLIT(COALESCE(@prerequisite_ids, ''), ',')
        WHERE NULLIF(LTRIM(RTRIM(value)), '') IS NOT NULL;

        IF EXISTS (SELECT 1 FROM @ids i LEFT JOIN dbo.Courses c ON c.course_id = i.course_id
                   WHERE c.course_id IS NULL OR c.course_id = @course_id
                      OR c.type_id <> @type_id OR c.department_id <> @department_id)
            THROW 50104, 'Prerequisites must be different courses of the same type and department.', 1;

        IF EXISTS (SELECT 1 FROM dbo.Prerequisite_Courses p
                   INNER JOIN dbo.Courses c ON c.course_id = p.course_id
                   WHERE p.prerequisite_course_id = @course_id
                     AND (c.type_id <> @type_id OR c.department_id <> @department_id))
            THROW 50105, 'Other courses use this prerequisite with a different type or department.', 1;

        DECLARE @cycle BIT = 0;
        ;WITH walk AS (
            SELECT course_id, CAST('/' + CONVERT(VARCHAR(12), course_id) + '/' AS VARCHAR(MAX)) AS path
            FROM @ids
            UNION ALL
            SELECT p.prerequisite_course_id,
                   CAST(w.path + CONVERT(VARCHAR(12), p.prerequisite_course_id) + '/' AS VARCHAR(MAX))
            FROM walk w INNER JOIN dbo.Prerequisite_Courses p ON p.course_id = w.course_id
            WHERE w.course_id <> @course_id
              AND CHARINDEX('/' + CONVERT(VARCHAR(12), p.prerequisite_course_id) + '/', w.path) = 0
        )
        SELECT TOP (1) @cycle = 1 FROM walk WHERE course_id = @course_id
        OPTION (MAXRECURSION 32767);
        IF @cycle = 1 THROW 50106, 'Prerequisites cannot form a cycle.', 1;

        DELETE FROM dbo.Prerequisite_Courses WHERE course_id = @course_id;
        INSERT dbo.Prerequisite_Courses (course_id, prerequisite_course_id)
        SELECT @course_id, course_id FROM @ids;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
