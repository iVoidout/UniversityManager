USE db_University
GO
CREATE OR ALTER PROCEDURE dbo.pr_Course_Delete
    @course_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Courses WITH (UPDLOCK, HOLDLOCK) WHERE course_id = @course_id)
            THROW 50107, 'Course not found.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Course_Offerings WHERE course_id = @course_id)
           OR EXISTS (SELECT 1 FROM dbo.Department_Curriculum WHERE course_id = @course_id)
           OR EXISTS (SELECT 1 FROM dbo.Prerequisite_Courses WHERE course_id = @course_id OR prerequisite_course_id = @course_id)
            THROW 50108, 'Course is used by offerings, a curriculum, or prerequisites.', 1;
        DELETE FROM dbo.Courses WHERE course_id = @course_id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
