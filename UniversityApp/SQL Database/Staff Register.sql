USE db_University
GO

CREATE OR ALTER PROCEDURE dbo.pr_Staff_Register
    @first_name VARCHAR(100),
    @last_name VARCHAR(100),
    @national_id VARCHAR(100),
    @gender TINYINT,
    @birth_date DATE,
    @phone VARCHAR(15),
    @department_id INT,
    @role_id INT,
    @hiring_date DATE,
    @degree VARCHAR(100) = NULL,
    @specialization VARCHAR(100) = NULL,
    @staff_id INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @staff_id = NULL;
    SET @first_name = LTRIM(RTRIM(@first_name));
    SET @last_name = LTRIM(RTRIM(@last_name));
    SET @national_id = LTRIM(RTRIM(@national_id));

    BEGIN TRY
        BEGIN TRANSACTION;
        IF NULLIF(@first_name, '') IS NULL OR NULLIF(@last_name, '') IS NULL
            THROW 50060, 'First and last names are required.', 1;
        IF @national_id IS NULL OR LEN(@national_id) <> 10
            THROW 50061, 'National ID must contain 10 characters.', 1;
        IF @gender IS NOT NULL AND @gender NOT IN (1, 2)
            THROW 50062, 'Invalid gender.', 1;
        IF @hiring_date IS NULL
            THROW 50063, 'Hiring date is required.', 1;
        IF @birth_date > @hiring_date OR @birth_date > CONVERT(DATE, GETDATE())
            THROW 50064, 'Birth date cannot be after hiring or today.', 1;
        IF EXISTS (SELECT 1 FROM Staff WITH (UPDLOCK, HOLDLOCK) WHERE national_id = @national_id)
            THROW 50065, 'National ID already exists.', 1;

        DECLARE @head_id INT, @department_found BIT = 0;
        SELECT @head_id = department_head_id, @department_found = 1
        FROM Departments WITH (UPDLOCK, HOLDLOCK) WHERE department_id = @department_id;
        IF @department_found = 0
            THROW 50004, 'Department does not exist.', 1;
        IF @role_id IS NULL OR @role_id NOT IN (1, 2, 3)
            THROW 50066, 'Invalid staff role.', 1;
        IF NOT EXISTS (SELECT 1 FROM Staff_Roles WHERE role_id = @role_id)
            THROW 50066, 'Staff role does not exist.', 1;
        IF @role_id = 2 AND @head_id IS NOT NULL
            THROW 50067, 'Department already has a head.', 1;

        INSERT INTO Staff (first_name, last_name, national_id, gender, birth_date, phone,
                           department_id, role_id, hiring_date)
        VALUES (@first_name, @last_name, @national_id, @gender, @birth_date, @phone,
                @department_id, @role_id, @hiring_date);
        SET @staff_id = CONVERT(INT, SCOPE_IDENTITY());

        IF @role_id = 1
            INSERT INTO Instructors (staff_id, degree, specialization)
            VALUES (@staff_id, NULLIF(LTRIM(RTRIM(@degree)), ''),
                    NULLIF(LTRIM(RTRIM(@specialization)), ''));
        ELSE IF @role_id = 2
            UPDATE Departments SET department_head_id = @staff_id
            WHERE department_id = @department_id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @staff_id = NULL;
        THROW;
    END CATCH
END
GO
