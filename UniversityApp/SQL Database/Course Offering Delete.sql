USE db_University
GO
CREATE OR ALTER PROCEDURE dbo.pr_CourseOffering_Delete
    @offering_id CHAR(11)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Course_Offerings WITH (UPDLOCK, HOLDLOCK) WHERE offering_id = @offering_id)
            THROW 50130, 'Offering not found.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Enrollments WHERE offering_id = @offering_id)
            THROW 50131, 'Offering has enrollments.', 1;
        DELETE FROM dbo.Course_Schedule WHERE offering_id = @offering_id;
        DELETE FROM dbo.Course_Offerings WHERE offering_id = @offering_id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO
