USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Staff_Update
    @staff_id INT,
    @first_name VARCHAR(100),
    @last_name VARCHAR(100),
    @gender TINYINT,
    @birth_date DATE,
    @phone VARCHAR(15),
    @hiring_date DATE,
    @department_id INT,
    @role_id INT,
    @is_instructor BIT,
    @degree VARCHAR(100) = NULL,
    @specialization VARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @old_role_id INT;
        SELECT @old_role_id = role_id FROM Staff WITH (UPDLOCK, HOLDLOCK) WHERE staff_id = @staff_id;
        IF @old_role_id IS NULL THROW 50068, 'Staff member does not exist.', 1;
        IF NULLIF(LTRIM(RTRIM(@first_name)), '') IS NULL OR NULLIF(LTRIM(RTRIM(@last_name)), '') IS NULL
            THROW 50060, 'First and last names are required.', 1;
        IF @gender IS NOT NULL AND @gender NOT IN (1, 2)
            THROW 50062, 'Invalid gender.', 1;
        IF @hiring_date IS NULL THROW 50063, 'Hiring date is required.', 1;
        IF @birth_date > @hiring_date OR @birth_date > CONVERT(DATE, GETDATE())
            THROW 50064, 'Invalid birth date.', 1;
        DECLARE @head_id INT, @department_found BIT = 0;
        SELECT @head_id = department_head_id, @department_found = 1
        FROM Departments WITH (UPDLOCK, HOLDLOCK) WHERE department_id = @department_id;
        IF @department_found = 0 THROW 50004, 'Department does not exist.', 1;
        IF @role_id IS NULL OR @role_id NOT IN (1, 2, 3)
           OR NOT EXISTS (SELECT 1 FROM Staff_Roles WHERE role_id = @role_id)
            THROW 50066, 'Invalid staff role.', 1;
        IF @is_instructor IS NULL OR (@role_id = 1 AND @is_instructor = 0)
            THROW 50070, 'The Instructor academic role requires instructor status.', 1;
        IF @role_id = 2 AND @head_id IS NOT NULL AND @head_id <> @staff_id
            THROW 50067, 'Department already has a head.', 1;
        IF @is_instructor = 0 AND EXISTS (SELECT 1 FROM Course_Offerings WHERE staff_id = @staff_id)
            THROW 50069, 'Instructor has course offerings and cannot be removed.', 1;

        UPDATE Departments SET department_head_id = NULL
        WHERE department_head_id = @staff_id AND (@role_id <> 2 OR department_id <> @department_id);
        UPDATE Staff SET first_name = LTRIM(RTRIM(@first_name)), last_name = LTRIM(RTRIM(@last_name)),
            gender = @gender, birth_date = @birth_date, phone = @phone, hiring_date = @hiring_date,
            department_id = @department_id, role_id = @role_id
        WHERE staff_id = @staff_id;
        IF @is_instructor = 1
        BEGIN
            UPDATE Instructors SET degree = NULLIF(LTRIM(RTRIM(@degree)), ''),
                specialization = NULLIF(LTRIM(RTRIM(@specialization)), '') WHERE staff_id = @staff_id;
            IF @@ROWCOUNT = 0
                INSERT INTO Instructors (staff_id, degree, specialization)
                VALUES (@staff_id, NULLIF(LTRIM(RTRIM(@degree)), ''), NULLIF(LTRIM(RTRIM(@specialization)), ''));
        END
        ELSE
            DELETE FROM Instructors WHERE staff_id = @staff_id;
        IF @role_id = 2
            UPDATE Departments SET department_head_id = @staff_id WHERE department_id = @department_id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
