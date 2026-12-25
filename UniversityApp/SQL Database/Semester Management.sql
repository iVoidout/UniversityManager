USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Semester_Save
    @semester_id CHAR(4),
    @semester_type INT,
    @start_date DATE,
    @end_date DATE,
    @is_new BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @semester_id IS NULL OR LEN(LTRIM(RTRIM(@semester_id))) <> 4
        THROW 50120, 'Semester ID must contain four characters.', 1;
    IF @start_date IS NULL OR @end_date IS NULL OR @start_date >= @end_date
        THROW 50121, 'End date must be after start date.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Semester_Types WHERE type_id = @semester_type)
        THROW 50122, 'Semester type does not exist.', 1;
    IF @is_new = 1
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Semesters WHERE semester_id = @semester_id)
            THROW 50123, 'Semester ID already exists.', 1;
        INSERT dbo.Semesters (semester_id, semester_type, start_date, end_date, is_current)
        VALUES (@semester_id, @semester_type, @start_date, @end_date, 0);
    END
    ELSE
    BEGIN
        UPDATE dbo.Semesters
        SET semester_type = @semester_type, start_date = @start_date, end_date = @end_date
        WHERE semester_id = @semester_id;
        IF @@ROWCOUNT = 0 THROW 50124, 'Semester does not exist.', 1;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.pr_Semester_Set_Current
    @semester_id CHAR(4)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @count INT;
        SELECT @count = COUNT(*) FROM dbo.Semesters WITH (TABLOCKX, HOLDLOCK);
        IF NOT EXISTS (SELECT 1 FROM dbo.Semesters WHERE semester_id = @semester_id)
            THROW 50124, 'Semester does not exist.', 1;
        UPDATE dbo.Semesters SET is_current = 0 WHERE is_current = 1;
        UPDATE dbo.Semesters SET is_current = 1 WHERE semester_id = @semester_id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
