USE db_University
GO

-- Deploy after the university tables and Department_Curriculum rename.
IF OBJECT_ID(N'dbo.Enrollment_Windows', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Enrollment_Windows (
        department_id INT NOT NULL REFERENCES dbo.Departments(department_id),
        semester_id CHAR(4) NOT NULL REFERENCES dbo.Semesters(semester_id),
        enrollment_start_utc DATETIME2(0) NOT NULL,
        enrollment_end_utc DATETIME2(0) NOT NULL,
        withdrawal_deadline_utc DATETIME2(0) NOT NULL,
        CONSTRAINT PK_Enrollment_Windows PRIMARY KEY (department_id, semester_id),
        CONSTRAINT CK_Enrollment_Windows_Dates CHECK (
            enrollment_start_utc < enrollment_end_utc AND
            enrollment_end_utc <= withdrawal_deadline_utc)
    );
END
GO

-- Align existing windows with the enrollment end.
UPDATE dbo.Enrollment_Windows
SET withdrawal_deadline_utc = enrollment_end_utc
WHERE withdrawal_deadline_utc <> enrollment_end_utc;
GO

CREATE OR ALTER PROCEDURE dbo.pr_EnrollmentWindow_Save
    @department_id INT = NULL,
    @semester_id CHAR(4),
    @start_utc DATETIME2(0),
    @end_utc DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @start_utc IS NULL OR @end_utc IS NULL OR @start_utc >= @end_utc
        THROW 50050, 'Invalid enrollment window dates.', 1;
    IF @department_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Departments WHERE department_id = @department_id)
        THROW 50051, 'Department does not exist.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Semesters WHERE semester_id = @semester_id)
        THROW 50052, 'Semester does not exist.', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE w WITH (UPDLOCK, HOLDLOCK)
        SET enrollment_start_utc = @start_utc, enrollment_end_utc = @end_utc,
            withdrawal_deadline_utc = @end_utc
        FROM dbo.Enrollment_Windows w
        WHERE (@department_id IS NULL OR w.department_id = @department_id)
          AND w.semester_id = @semester_id;
        INSERT dbo.Enrollment_Windows
            (department_id, semester_id, enrollment_start_utc, enrollment_end_utc, withdrawal_deadline_utc)
        SELECT d.department_id, @semester_id, @start_utc, @end_utc, @end_utc
        FROM dbo.Departments d
        WHERE (@department_id IS NULL OR d.department_id = @department_id)
          AND NOT EXISTS (
              SELECT 1 FROM dbo.Enrollment_Windows w WITH (UPDLOCK, HOLDLOCK)
              WHERE w.department_id = d.department_id AND w.semester_id = @semester_id);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE pr_Enrollments_Add
    @student_id CHAR(10),
    @offering_id CHAR(11)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        DECLARE @course_id INT
        DECLARE @semester_id CHAR(4)
        DECLARE @capacity INT
        DECLARE @credits TINYINT
        DECLARE @attempt_number INT
		DECLARE @start_time TIME
		DECLARE @end_time TIME
		DECLARE @day TINYINT
		DECLARE @department_id INT

        BEGIN TRANSACTION;

            IF NOT EXISTS ( SELECT 1 FROM Students WITH (UPDLOCK, HOLDLOCK) WHERE student_id = @student_id)
                THROW 50025, 'Student does not exist.', 1;
			
            SELECT @course_id = co.course_id, @semester_id = co.semester_id, @capacity = co.capacity, @credits = c.credits
            FROM Course_Offerings co WITH (UPDLOCK, HOLDLOCK)
			INNER JOIN Courses c ON c.course_id = co.course_id
            WHERE co.offering_id = @offering_id;

            IF @course_id IS NULL
                THROW 50026, 'Course offering does not exist.', 1;

            DECLARE @window_department_id INT =
                (SELECT department_id FROM Students WHERE student_id = @student_id);
            IF NOT EXISTS (
                SELECT 1 FROM Enrollment_Windows WITH (HOLDLOCK)
                WHERE department_id = @window_department_id AND semester_id = @semester_id
                  AND SYSUTCDATETIME() >= enrollment_start_utc
                  AND SYSUTCDATETIME() < enrollment_end_utc
            )
                THROW 50048, 'Enrollment is outside the department enrollment window.', 1;

			SELECT @department_id = department_id FROM Students
			WHERE student_id = @student_id

			IF NOT EXISTS (SELECT 1 FROM Department_Curriculum WHERE course_id = @course_id AND department_id = @department_id)
				THROW 50046, 'Department does not have access to this course.', 1;

            IF (SELECT COUNT(*) FROM Enrollments WITH (UPDLOCK, HOLDLOCK) WHERE offering_id = @offering_id) >= @capacity
                THROW 50027, 'Course offering is full.', 1;

            IF EXISTS (SELECT 1 FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
                WHERE e.student_id = @student_id AND co.course_id = @course_id AND co.semester_id = @semester_id)
                THROW 50028, 'Student is already enrolled in this course this semester.', 1;

            IF EXISTS (SELECT 1 FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
                INNER JOIN Grades g ON g.enrollment_id = e.enrollment_id
                WHERE e.student_id = @student_id AND co.course_id = @course_id AND g.grade >= 10)
                THROW 50029, 'Student has already passed this course.', 1;

            IF EXISTS (SELECT 1 FROM Prerequisite_Courses pc WHERE pc.course_id = @course_id
                    AND NOT EXISTS (SELECT 1 FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
                        INNER JOIN Grades g ON g.enrollment_id = e.enrollment_id WHERE e.student_id = @student_id
                            AND co.course_id = pc.prerequisite_course_id AND g.grade >= 10))
                THROW 50030, 'Student has not passed all prerequisite courses.', 1;

            IF (SELECT ISNULL(SUM(c.credits), 0) FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
                INNER JOIN Courses c ON c.course_id = co.course_id
                WHERE e.student_id = @student_id AND co.semester_id = @semester_id) + @credits > 20
                THROW 50031, 'Enrollment would exceed the 20-credit semester limit.', 1;

            IF EXISTS (SELECT 1 FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
			INNER JOIN Course_Schedule cs ON cs.offering_id = e.offering_id INNER JOIN Course_Schedule new_cs
            ON new_cs.offering_id = @offering_id
                WHERE e.student_id = @student_id
                    AND co.semester_id = @semester_id AND e.offering_id <> @offering_id AND cs.day = new_cs.day
                    AND cs.start_time < new_cs.end_time AND cs.end_time > new_cs.start_time
            )
                THROW 50032, 'Schedule conflicts with another enrolled course.', 1;

            SELECT @attempt_number = ISNULL(MAX(e.attempt_number), 0) + 1
            FROM Enrollments e INNER JOIN Course_Offerings co
                ON co.offering_id = e.offering_id WHERE e.student_id = @student_id AND co.course_id = @course_id;


            INSERT INTO Enrollments
                (offering_id, student_id, attempt_number)
            VALUES
                (@offering_id, @student_id, @attempt_number);

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE pr_Enrollments_Remove
	@enrollment_id INT = NULL,
    @student_id CHAR(10) = NULL,
	@offering_id CHAR(11) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

		IF @enrollment_id IS NULL AND @student_id IS NOT NULL AND @offering_id IS NOT NULL
			SELECT @enrollment_id = enrollment_id FROM Enrollments WHERE student_id = @student_id AND offering_id = @offering_id
		ELSE IF @enrollment_id IS NULL OR @student_id IS NOT NULL OR @offering_id IS NOT NULL
			THROW 50047, 'Enter enrollment id or student id and offering id', 1;

		IF @enrollment_id IS NULL
			THROW 50041, 'Enrollment does not exist.', 1;

        IF NOT EXISTS (
            SELECT 1 FROM Enrollments e
            INNER JOIN Students s ON s.student_id = e.student_id
            INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
            INNER JOIN Enrollment_Windows w WITH (HOLDLOCK)
                ON w.department_id = s.department_id AND w.semester_id = co.semester_id
            WHERE e.enrollment_id = @enrollment_id
              AND SYSUTCDATETIME() >= w.enrollment_start_utc
              AND SYSUTCDATETIME() < w.enrollment_end_utc
        )
            THROW 50049, 'Withdrawal is outside the department withdrawal window.', 1;

			DELETE FROM Grades
			WHERE enrollment_id = @enrollment_id;

			DELETE FROM Enrollments
			WHERE enrollment_id = @enrollment_id;

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;

    END CATCH
END;
GO
