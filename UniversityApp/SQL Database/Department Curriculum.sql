USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_DepartmentCurriculum_Add
    @department_id INT,
    @course_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE department_id = @department_id)
            THROW 50004, 'Department does not exist.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.Courses WHERE course_id = @course_id)
            THROW 50011, 'Course does not exist.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Department_Curriculum WITH (UPDLOCK, HOLDLOCK)
                   WHERE department_id = @department_id AND course_id = @course_id)
            THROW 50110, 'Course is already assigned to this department.', 1;
        INSERT dbo.Department_Curriculum (department_id, course_id)
        VALUES (@department_id, @course_id);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.pr_DepartmentCurriculum_Remove
    @department_id INT,
    @course_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE department_id = @department_id)
        THROW 50004, 'Department does not exist.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Courses WHERE course_id = @course_id)
        THROW 50011, 'Course does not exist.', 1;
    DELETE FROM dbo.Department_Curriculum
    WHERE department_id = @department_id AND course_id = @course_id;
    IF @@ROWCOUNT = 0
        THROW 50111, 'Course is not assigned to this department.', 1;
END
GO
