USE db_University
GO

-- Run once on databases created with the previous table name.
-- Redeploy the affected procedure definitions from Procedures.sql after renaming.
IF OBJECT_ID(N'dbo.Department_Course_Access', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.Department_Curriculum', N'U') IS NULL
BEGIN
    EXEC sp_rename N'dbo.Department_Course_Access', N'Department_Curriculum';
END
GO
