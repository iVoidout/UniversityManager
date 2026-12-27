USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Log_Delete
    @log_id BIGINT,
    @deleted BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DELETE FROM dbo.Table_Logs WHERE log_id = @log_id;
    SET @deleted = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;
END
GO
