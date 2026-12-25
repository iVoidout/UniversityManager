USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Department_Save
    @department_id INT = NULL,
    @department_name VARCHAR(100),
    @required_credits INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NULLIF(LTRIM(RTRIM(@department_name)), '') IS NULL
        THROW 50130, 'Department name is required.', 1;
    IF @required_credits IS NOT NULL AND @required_credits < 1
        THROW 50131, 'Required credits must be positive.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Departments
               WHERE department_name = LTRIM(RTRIM(@department_name))
                 AND (@department_id IS NULL OR department_id <> @department_id))
        THROW 50132, 'Department name already exists.', 1;
    IF @department_id IS NULL
        INSERT dbo.Departments (department_name, required_graduation_credits)
        VALUES (LTRIM(RTRIM(@department_name)), @required_credits);
    ELSE
    BEGIN
        UPDATE dbo.Departments
        SET department_name = LTRIM(RTRIM(@department_name)),
            required_graduation_credits = @required_credits
        WHERE department_id = @department_id;
        IF @@ROWCOUNT = 0 THROW 50133, 'Department does not exist.', 1;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.pr_Department_Head_Update
    @department_id INT,
    @head_id INT = NULL,
    @expected_head_id INT = NULL,
    @previous_head_role_id INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @old_head INT, @found BIT = 0;
        SELECT @old_head = department_head_id, @found = 1
        FROM dbo.Departments WITH (UPDLOCK, HOLDLOCK) WHERE department_id = @department_id;
        IF @found = 0 THROW 50133, 'Department does not exist.', 1;
        IF (@old_head <> @expected_head_id)
           OR (@old_head IS NULL AND @expected_head_id IS NOT NULL)
           OR (@old_head IS NOT NULL AND @expected_head_id IS NULL)
            THROW 50138, 'Department head changed. Reload the department.', 1;

        IF (@old_head IS NULL AND @head_id IS NOT NULL)
           OR (@old_head IS NOT NULL AND (@head_id IS NULL OR @old_head <> @head_id))
        BEGIN
            IF @head_id IS NOT NULL AND NOT EXISTS (
                SELECT 1 FROM dbo.Staff WITH (UPDLOCK, HOLDLOCK)
                WHERE staff_id = @head_id AND department_id = @department_id)
                THROW 50134, 'Select staff from this department.', 1;
            IF @head_id IS NOT NULL AND EXISTS (
                SELECT 1 FROM dbo.Departments WHERE department_head_id = @head_id AND department_id <> @department_id)
                THROW 50137, 'Staff member already heads another department.', 1;
            IF @old_head IS NOT NULL
            BEGIN
                IF @previous_head_role_id IS NULL OR @previous_head_role_id NOT IN (1, 3)
                    THROW 50135, 'Select an academic role for the previous head.', 1;
                IF @previous_head_role_id = 1 AND NOT EXISTS (
                    SELECT 1 FROM dbo.Instructors WHERE staff_id = @old_head)
                    THROW 50136, 'Previous head is not an instructor.', 1;
                UPDATE dbo.Staff SET role_id = @previous_head_role_id WHERE staff_id = @old_head;
            END
            IF @head_id IS NOT NULL
                UPDATE dbo.Staff SET role_id = 2 WHERE staff_id = @head_id;
            UPDATE dbo.Departments SET department_head_id = @head_id WHERE department_id = @department_id;
        END
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
