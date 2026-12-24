USE db_University
GO

-- Student Inserts
CREATE PROCEDURE pr_Student_Insert
	@student_id VARCHAR(10),
    @first_name VARCHAR(100),
    @last_name VARCHAR(100),
    @national_id CHAR(10),
    @gender TINYINT,
    @birth_date DATE,
    @phone VARCHAR(15),
    @entry_semester_id CHAR(4),
    @department_id INT,
    @status_id INT
	AS
	BEGIN
	
		IF EXISTS (SELECT 1 FROM Students WHERE student_id = @student_id)
			THROW 50001, 'Student ID already exists.', 1;

		IF EXISTS (SELECT 1 FROM Students WHERE national_id = @national_id)
			THROW 50002, 'National ID already exists.', 1;

		IF @gender NOT IN (1, 2) AND @gender IS NOT NULL
			THROW 50003, 'Invalid gender.', 1;

		IF NOT EXISTS (SELECT 1 FROM Semesters WHERE semester_id = @entry_semester_id)
			THROW 50005, 'Entry semester does not exist.', 1;

		IF NOT EXISTS (SELECT 1 FROM Departments WHERE department_id = @department_id)
			THROW 50004, 'Department does not exist.', 1;

		IF NOT EXISTS (SELECT 1 FROM Student_Status WHERE status_id = @status_id)
			THROW 50007, 'Student status does not exist.', 1;

		INSERT INTO Students
			(student_id, first_name, last_name, national_id, gender,
			 birth_date, phone, department_id, entry_semester_id, status_id)
		VALUES
			(@student_id, @first_name, @last_name, @national_id, @gender,
			 @birth_date, @phone, @department_id, @entry_semester_id, @status_id);
	END;
GO

-- Student ID Generation
CREATE PROCEDURE pr_Student_Generate_Id
	@entry_semester_id CHAR(4),
    @department_id INT,
	@generated_id CHAR(10) OUTPUT
	AS
	BEGIN
		DECLARE @last_student_id VARCHAR(10)
		DECLARE @student_id_prefix VARCHAR(6)
		DECLARE @last_seq INT
		DECLARE @next_seq INT

		SET @student_id_prefix = CONCAT(@entry_semester_id, @department_id)

		SELECT @last_student_id = MAX(student_id) FROM Students WITH(UPDLOCK, HOLDLOCK) WHERE LEFT(student_id, 6) = @student_id_prefix

		SET @last_seq = ISNULL (CAST(RIGHT(@last_student_id, 4) AS INT), 1000)
		SET @next_seq = @last_seq + 1

		IF @next_seq > 9999
			THROW 50008, 'Student ID sequence limit reached.', 1;

		SET @generated_id = CONCAT(@student_id_prefix, RIGHT('0000' + CAST(@next_seq AS VARCHAR(4)), 4))

	END;
GO

-- Students Registery
CREATE PROCEDURE pr_Student_Register
    @first_name VARCHAR(100),
    @last_name VARCHAR(100),
    @national_id CHAR(10),
    @gender TINYINT,
    @birth_date DATE,
    @phone VARCHAR(15),
    @department_id INT,
    @status_id INT = 1,
    @entry_semester_id CHAR(4) = NULL,
    @student_id CHAR(10) OUTPUT
	AS
	BEGIN
		SET NOCOUNT ON
		BEGIN TRY
			IF @entry_semester_id IS NULL BEGIN
				SET @entry_semester_id = (SELECT TOP (1) semester_id FROM Semesters WHERE is_current = 1)
				IF @entry_semester_id IS NULL
						THROW 50006, 'No current semester is set.', 1;
			END

			DECLARE @student_id_out VARCHAR(10)
			BEGIN TRANSACTION
				EXEC pr_Student_Generate_Id
					@entry_semester_id = @entry_semester_id, @department_id = @department_id,
					@generated_id = @student_id_out OUTPUT
			
				EXEC pr_Student_Insert
					@student_id = @student_id_out, @first_name = @first_name, @last_name = @last_name,
					@national_id =  @national_id, @gender = @gender, @birth_date = @birth_date, @phone = @phone,
					@entry_semester_id = @entry_semester_id, @department_id = @department_id, @status_id = @status_id
			COMMIT TRANSACTION

            SET @student_id = @student_id_out;

		END TRY
		BEGIN CATCH
			IF @@TRANCOUNT > 0
				ROLLBACK TRANSACTION;

			THROW;
		END CATCH
	END;
GO


-- Generating Course Offering ID
CREATE PROCEDURE pr_CourseOffering_Generate_Id
	@course_id INT,
	@current_semester_id CHAR(4),
	@generated_group_number INT OUTPUT,
	@generated_offering_ID CHAR(11) OUTPUT
	AS
	BEGIN
		DECLARE @offering_postfix CHAR(8)
		DECLARE @last_offering CHAR(11)

		SET @offering_postfix = CONCAT(@current_semester_id, @course_id)

		SELECT @last_offering = MAX(offering_id) FROM Course_Offerings WITH(UPDLOCK, HOLDLOCK) WHERE RIGHT(offering_id, 8) = @offering_postfix

		IF @last_offering IS NULL
			SET @generated_group_number = 1
		ELSE
			SET @generated_group_number = CAST(LEFT(@last_offering, 2) AS INT) + 1
			
		IF @generated_group_number > 99
			THROW 50009, 'Maximum group number reached for this course and semester.', 1;

		SET @generated_offering_ID = CONCAT(RIGHT('00' + CAST(@generated_group_number AS VARCHAR(2)), 2), '-',@offering_postfix)

	END;
GO

-- Course_Offering Adding
CREATE PROCEDURE pr_CourseOffering_Add
	@course_id INT,
	@staff_id INT,
	@capacity INT = 30,
	@exam_date DATE,
	@current_semester_id CHAR(4) = NULL
	AS
	BEGIN
		SET NOCOUNT ON;
	BEGIN TRY
		 DECLARE @offering_id VARCHAR(11)
		 DECLARE @group_number INT

		 IF @current_semester_id IS NULL BEGIN
				SET @current_semester_id = (SELECT TOP (1) semester_id FROM Semesters WHERE is_current = 1)
				IF @current_semester_id IS NULL
						THROW 50006, 'No current semester is set.', 1;
		END

		IF NOT EXISTS (SELECT 1 FROM Semesters WHERE semester_id = @current_semester_id)
			THROW 50005, 'Entry semester does not exist.', 1;

		IF NOT EXISTS (SELECT 1 FROM Courses WHERE course_id = @course_id)
			THROW 50011, 'Course ID does not exists.', 1;

		IF NOT EXISTS (SELECT 1 FROM Instructors WHERE staff_id = @staff_id)
			THROW 50012, 'Instructor does not exists.', 1;

		DECLARE @semester_start DATE, @semester_end DATE;

			SELECT @semester_start = start_date, @semester_end = end_date FROM Semesters 
			WHERE semester_id = @current_semester_id;

			IF @exam_date > @semester_end
				THROW 50013, 'Exam Date is after semester finish.', 1;

			IF @exam_date < @semester_start
				THROW 50014, 'Exam Date is before semester start.', 1;

		BEGIN TRANSACTION
			EXEC pr_CourseOffering_Generate_Id
				@course_id = @course_id, @current_semester_id = @current_semester_id,
				@generated_group_number = @group_number OUTPUT, @generated_offering_ID = @offering_id OUTPUT		

			INSERT INTO Course_Offerings (offering_id, course_id, staff_id, semester_id, group_number, capacity, exam_date)
			VALUES (@offering_id, @course_id, @staff_id, @current_semester_id, @group_number, @capacity, @exam_date)
		COMMIT TRANSACTION
	END TRY
	BEGIN CATCH
		IF @@TRANCOUNT > 0
				ROLLBACK TRANSACTION;

			THROW;
	END CATCH
	END;
GO

-- Course_Schedule Adding
CREATE PROCEDURE pr_CourseSchedule_Add
    @offering_id CHAR(11),
    @day TINYINT,
    @start_time TIME,
    @end_time TIME,
    @room_id INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        DECLARE @semester_id CHAR(4), @staff_id INT

        IF NOT EXISTS (SELECT 1 FROM Course_Offerings WHERE offering_id = @offering_id)
            THROW 50017, 'Course offering does not exist.', 1;

        IF NOT EXISTS (SELECT 1 FROM Classrooms WHERE room_id = @room_id AND available = 1)
            THROW 50018, 'Classroom does not exist or is unavailable.', 1;
	
        IF @day IS NULL OR @day NOT BETWEEN 1 AND 7
            THROW 50019, 'Invalid day. Day must be between 1 and 7.', 1;

        IF @start_time IS NULL OR @end_time IS NULL OR @start_time >= @end_time
            THROW 50020, 'Invalid schedule time.', 1;

        SELECT @semester_id = semester_id, @staff_id = staff_id FROM Course_Offerings WHERE offering_id = @offering_id;

        BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Course_Schedule WHERE offering_id = @offering_id AND day = @day AND start_time < @end_time
				AND end_time > @start_time)
                THROW 50021, 'This offering already has a schedule during this time.', 1;

            IF EXISTS (SELECT 1 FROM Course_Schedule cs INNER JOIN Course_Offerings co ON co.offering_id = cs.offering_id
                WHERE co.semester_id = @semester_id AND cs.room_id = @room_id AND cs.day = @day AND cs.offering_id <> @offering_id
                    AND cs.start_time < @end_time AND cs.end_time > @start_time)
                THROW 50022, 'Classroom is already occupied during this time.', 1;

            IF EXISTS (SELECT 1 FROM Course_Schedule cs INNER JOIN Course_Offerings co ON co.offering_id = cs.offering_id
                WHERE co.semester_id = @semester_id AND co.staff_id = @staff_id AND cs.day = @day AND cs.offering_id <> @offering_id
                    AND cs.start_time < @end_time AND cs.end_time > @start_time)
                THROW 50023, 'Instructor already has a class during this time.', 1;

            INSERT INTO Course_Schedule
                (offering_id, day, start_time, end_time, room_id)
            VALUES
                (@offering_id, @day, @start_time, @end_time, @room_id);

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO

-- Enrollments add student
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

-- Grades adding
CREATE PROCEDURE pr_Grade_Add
    @enrollment_id INT,
    @grade DECIMAL(4,2)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        IF NOT EXISTS (SELECT 1 FROM Enrollments WHERE enrollment_id = @enrollment_id)
            THROW 50034, 'Enrollment does not exist.', 1;

        IF @grade IS NULL OR @grade NOT BETWEEN 0 AND 20
            THROW 50035, 'Grade must be between 0 and 20.', 1;

        IF EXISTS (SELECT 1 FROM Grades WHERE enrollment_id = @enrollment_id)
			UPDATE Grades SET grade = @grade, entry_date = SYSDATETIME() WHERE enrollment_id = @enrollment_id
		ELSE 
			INSERT INTO Grades (enrollment_id, grade) VALUES (@enrollment_id, @grade)

    END TRY
    BEGIN CATCH
        THROW;
    END CATCH;
END;
GO

-- Student Getting All Grades
CREATE PROCEDURE pr_Student_Get_Grades
    @student_id CHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        IF NOT EXISTS (SELECT 1 FROM Students WHERE student_id = @student_id)
            THROW 50025, 'Student does not exist.', 1;

        SELECT c.course_id, c.course_title, c.credits, co.semester_id, ct.type_title AS course_type, e.attempt_number, g.grade,
            CASE
                WHEN g.grade IS NULL THEN 'Not graded'
                WHEN g.grade >= 10 THEN 'Passed'
                ELSE 'Failed'
            END AS result
        FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
        INNER JOIN Courses c ON c.course_id = co.course_id
        INNER JOIN Course_Types ct ON ct.type_id = c.type_id
        LEFT JOIN Grades g ON g.enrollment_id = e.enrollment_id
        WHERE e.student_id = @student_id
        ORDER BY co.semester_id, c.course_title, e.attempt_number;


        DECLARE @earned_credits INT;
        DECLARE @required_credits INT;

        SELECT @required_credits = d.required_graduation_credits
        FROM Students s
        INNER JOIN Departments d ON d.department_id = s.department_id
        WHERE s.student_id = @student_id;

        SELECT @earned_credits = ISNULL(SUM(c.credits), 0)
		FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
		INNER JOIN Courses c ON c.course_id = co.course_id
		INNER JOIN Grades g ON g.enrollment_id = e.enrollment_id
		WHERE e.student_id = @student_id AND g.grade >= 10
		AND e.attempt_number = ( SELECT MAX(e2.attempt_number) FROM Enrollments e2
			INNER JOIN Course_Offerings co2 ON co2.offering_id = e2.offering_id
			WHERE e2.student_id = e.student_id AND co2.course_id = co.course_id)

        SELECT
            @earned_credits as [Earned Credits],
            @required_credits as [Required Credits],
            @required_credits - @earned_credits as [Remaining Credits],
            CASE
                WHEN @earned_credits >= @required_credits THEN 'Graduation requirement met'
                ELSE 'Graduation requirement not met'
            END as Status;

    END TRY
    BEGIN CATCH
        THROW;
    END CATCH;
END;
GO

-- Student Getting Score per Semester
CREATE PROCEDURE pr_Student_Overall_Grades
    @student_id CHAR(10),
	@student_score DECIMAL(4,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        IF NOT EXISTS (SELECT 1 FROM Students WHERE student_id = @student_id)
            THROW 50025, 'Student does not exist.', 1;

        SELECT co.semester_id as Semester, AVG(g.grade) AS Score,
            CASE
                WHEN AVG(g.grade) >= 17 THEN 'Excelent'
				WHEN AVG(g.grade) <= 10 THEN 'Failing'
                ELSE 'Normal'
            END AS Status
        FROM Enrollments e INNER JOIN Course_Offerings co ON co.offering_id = e.offering_id
        LEFT JOIN Grades g ON g.enrollment_id = e.enrollment_id
        WHERE e.student_id = @student_id
        GROUP BY co.semester_id
		ORDER BY co.semester_id

		SELECT @student_score = AVG(g.grade)
        FROM Enrollments e
        INNER JOIN Grades g ON g.enrollment_id = e.enrollment_id
        WHERE e.student_id = @student_id;

    END TRY
    BEGIN CATCH
        THROW;
    END CATCH;
END;
GO

-- Grades get averages per departments and semester
CREATE PROCEDURE pr_Get_AVG_Grades
	@department_id INT,
	@semester_Id CHAR(4) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	BEGIN TRY

		IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
			THROW 50038, 'Department does not exist.', 1;

		IF @semester_Id IS NULL BEGIN
				SET @semester_Id = (SELECT TOP (1) semester_id FROM Semesters WHERE is_current = 1)
				IF @semester_Id IS NULL
						THROW 50006, 'No current semester is set.', 1;

		END

		IF NOT EXISTS(SELECT 1 FROM Semesters WHERE semester_id = @semester_Id)
			THROW 50039, 'Semester does not exist.', 1;

		SELECT Department, Semester, [Average Grades] FROM vw_Semester_Average_Grades_Departments
		WHERE department_id = @department_id AND Semester = @semester_Id

	END TRY
	BEGIN CATCH
		THROW;
	END CATCH
END
GO

-- Course_Offerings Show
alter PROCEDURE pr_CourseOfferings_Show
	@semester_id CHAR(4) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	BEGIN TRY 
		
		IF @semester_id IS NULL BEGIN
			SELECT * FROM vw_CourseOfferings_per_Semester;
			return;
		END

		IF NOT EXISTS(SELECT 1 FROM Semesters WHERE semester_id = @semester_Id)
			THROW 50039, 'Semester does not exist.', 1;

		ELSE
			SELECT * FROM vw_CourseOfferings_per_Semester WHERE Semester = @semester_id
	END TRY
	BEGIN CATCH
		THROW;
	END CATCH
END
GO

-- Course_Offerings Show
CREATE PROCEDURE pr_CourseSchedule_Show
	@semester_id CHAR(4) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	BEGIN TRY 
		
		IF @semester_Id IS NULL BEGIN
				SET @semester_Id = (SELECT TOP (1) semester_id FROM Semesters WHERE is_current = 1)
				IF @semester_Id IS NULL
						THROW 50006, 'No current semester is set.', 1;
		END

		IF NOT EXISTS(SELECT 1 FROM Semesters WHERE semester_id = @semester_Id)
			THROW 50039, 'Semester does not exist.', 1;
	
			SELECT c.course_title as Course, st.first_name + ' ' +  st.last_name as Instructor,
			co.offering_id as [Offering ID],
			CASE
				WHEN cs.day = 1 THEN 'Saturday'
				WHEN cs.day = 2 THEN 'Sunday'
				WHEN cs.day = 3 THEN 'Monday'
				WHEN cs.day = 4 THEN 'Tuesday'
				WHEN cs.day = 5 THEN 'Wednesday'
				WHEN cs.day = 6 THEN 'Thursday'
				WHEN cs.day = 7 THEN 'Friday'
			END as Day,
			CONVERT(CHAR(5), cs.start_time, 108) AS [Starting Time],
            CONVERT(CHAR(5), cs.end_time, 108) AS [Ending Time],
			cr.room_number,
			exam_date as [Exam Date]
			FROM Course_Offerings co INNER JOIN Courses c on co.course_id = c.course_id
			INNER JOIN Staff st on co.staff_id = st.staff_id
			INNER JOIN Course_Schedule cs ON co.offering_id = cs.offering_id
			INNER JOIN Classrooms cr on cs.room_id = cr.room_id
			WHERE co.semester_id = @semester_id
			ORDER BY cs.day, cs.start_time

	END TRY
	BEGIN CATCH
		THROW;
	END CATCH
END
GO

-- Student Show Enrollments
CREATE PROCEDURE pr_Students_Enrollments
	@student_id CHAR(10),
	@semester_id CHAR(4) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	BEGIN TRY 

		IF NOT EXISTS (SELECT 1 FROM Students WHERE student_id = @student_id)
            THROW 50025, 'Student does not exist.', 1;

		IF @semester_Id IS NULL BEGIN
				SET @semester_Id = (SELECT TOP (1) semester_id FROM Semesters WHERE is_current = 1)
				IF @semester_Id IS NULL
						THROW 50006, 'No current semester is set.', 1;
		END

		IF NOT EXISTS(SELECT 1 FROM Semesters WHERE semester_id = @semester_Id)
			THROW 50041, 'Semester does not exist.', 1;

		SELECT c.course_title as Course, c.credits as Credits,
		st.first_name + ' ' +  st.last_name as Instructor,
		CASE
			WHEN cs.day = 1 THEN 'Saturday'
			WHEN cs.day = 2 THEN 'Sunday'
			WHEN cs.day = 3 THEN 'Monday'
			WHEN cs.day = 4 THEN 'Tuesday'
			WHEN cs.day = 5 THEN 'Wednesday'
			WHEN cs.day = 6 THEN 'Thursday'
			WHEN cs.day = 7 THEN 'Friday'
		END as Day,
		CONVERT(CHAR(5), cs.start_time, 108) AS [Starting Time],
        CONVERT(CHAR(5), cs.end_time, 108) AS [Ending Time],
		cr.floor as  Floor,
		cr.room_number as Classroom,
		exam_date as [Exam Date],
		co.offering_id as [Offering ID]
		FROM Enrollments e INNER JOIN Course_Offerings co ON e.offering_id = co.offering_id
		INNER JOIN Courses c ON co.course_id = c.course_id 
		INNER JOIN Staff st ON co.staff_id = st.staff_id
		LEFT JOIN Course_Schedule cs ON co.offering_id = cs.offering_id
		LEFT JOIN Classrooms cr ON cs.room_id = cr.room_id
		WHERE e.student_id = @student_id AND co.semester_id = @semester_id
		ORDER BY cs.day, cs.start_time

	END TRY
	BEGIN CATCH
		THROW;
	END CATCH
END
GO
-- NEED TO FIX
-- Enrollments Remove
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
              AND SYSUTCDATETIME() < w.withdrawal_deadline_utc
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

-- Course_Offering Update
CREATE PROCEDURE pr_CourseOffering_Update
    @offering_id CHAR(11),
    @staff_id INT,
    @capacity INT,
    @exam_date DATE
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY

        DECLARE @semester_id CHAR(4);
        DECLARE @semester_start DATE;
        DECLARE @semester_end DATE;
        DECLARE @enrolled_count INT;

        BEGIN TRANSACTION;

            SELECT @semester_id = semester_id FROM Course_Offerings WITH (UPDLOCK, HOLDLOCK) WHERE offering_id = @offering_id;

            IF @semester_id IS NULL
                THROW 50017, 'Course offering does not exist.', 1;

            IF NOT EXISTS (SELECT 1 FROM Instructors WHERE staff_id = @staff_id)
                THROW 50012, 'Instructor does not exist.', 1;

            IF @capacity IS NULL OR @capacity <= 0
                THROW 50042, 'Capacity must be greater than zero.', 1;

            SELECT @enrolled_count = COUNT(*) FROM Enrollments WHERE offering_id = @offering_id;

            IF @capacity < @enrolled_count
                THROW 50043, 'Capacity cannot be lower than the current enrollment count.', 1;

            SELECT @semester_start = start_date, @semester_end = end_date
            FROM Semesters WHERE semester_id = @semester_id;

            IF @exam_date IS NULL OR @exam_date < @semester_start
                THROW 50014, 'Exam date is before semester start.', 1;

            IF @exam_date > @semester_end
                THROW 50013, 'Exam date is after semester finish.', 1;

            UPDATE Course_Offerings
            SET
                staff_id = @staff_id,
                capacity = @capacity,
                exam_date = @exam_date
            WHERE offering_id = @offering_id;

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;

    END CATCH
END;
GO


-- Course_Schedule Update
CREATE PROCEDURE pr_CourseSchedule_Update
    @schedule_id INT,
    @day TINYINT,
    @start_time TIME(0),
    @end_time TIME(0),
    @room_id INT
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY

        DECLARE @offering_id CHAR(11);
        DECLARE @semester_id CHAR(4);
        DECLARE @staff_id INT;

        BEGIN TRANSACTION;

            SELECT @offering_id = cs.offering_id, @semester_id = co.semester_id, @staff_id = co.staff_id
            FROM Course_Schedule cs WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Course_Offerings co ON co.offering_id = cs.offering_id
            WHERE cs.schedule_id = @schedule_id;

            IF @offering_id IS NULL
                THROW 50044, 'Course schedule does not exist.', 1;

            IF NOT EXISTS (SELECT 1 FROM Classrooms WHERE room_id = @room_id AND available = 1)
                THROW 50018, 'Classroom does not exist or is unavailable.', 1;

            IF @day IS NULL OR @day NOT BETWEEN 1 AND 7
                THROW 50019, 'Invalid day. Day must be between 1 and 7.', 1;

            IF @start_time IS NULL OR @end_time IS NULL
                OR @start_time >= @end_time
                THROW 50020, 'Invalid schedule time.', 1;

            IF EXISTS (SELECT 1 FROM Course_Schedule WHERE offering_id = @offering_id
                    AND schedule_id <> @schedule_id AND day = @day
                    AND start_time < @end_time AND end_time > @start_time)
                THROW 50021, 'This offering already has a schedule during this time.', 1;

            IF EXISTS (SELECT 1 FROM Course_Schedule cs INNER JOIN Course_Offerings co ON co.offering_id = cs.offering_id
                WHERE co.semester_id = @semester_id
                    AND cs.room_id = @room_id
                    AND cs.day = @day
                    AND cs.schedule_id <> @schedule_id
                    AND cs.start_time < @end_time
                    AND cs.end_time > @start_time)
                THROW 50022, 'Classroom is already occupied during this time.', 1;

            IF EXISTS ( SELECT 1 FROM Course_Schedule cs
                INNER JOIN Course_Offerings co ON co.offering_id = cs.offering_id
                WHERE co.semester_id = @semester_id
                    AND co.staff_id = @staff_id
                    AND cs.day = @day
                    AND cs.schedule_id <> @schedule_id
                    AND cs.start_time < @end_time
                    AND cs.end_time > @start_time)
                THROW 50023, 'Instructor already has a class during this time.', 1;

            UPDATE Course_Schedule
            SET
                day = @day,
                start_time = @start_time,
                end_time = @end_time,
                room_id = @room_id
            WHERE schedule_id = @schedule_id;

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;

    END CATCH
END;
GO

-- Show Logs
CREATE PROCEDURE pr_Logs_Show
    @table_name VARCHAR(50)
AS
BEGIN
	SELECT * FROM Table_Logs WHERE table_name = @table_name
END;
GO

CREATE PROCEDURE pr_Semester_Update_Current
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        DECLARE @current_semester_id CHAR(4)
        DECLARE @next_semester_id CHAR(4)
        DECLARE @current_end_date DATE

        SELECT @current_semester_id = semester_id, @current_end_date = end_date FROM Semesters
        WHERE is_current = 1;

        IF @current_semester_id IS NULL
            THROW 50006, 'No current semester is set.', 1;

        SELECT TOP (1) @next_semester_id = semester_id
        FROM Semesters
        WHERE start_date > @current_end_date
        ORDER BY start_date ASC

        IF @next_semester_id IS NULL
            THROW 50045, 'No upcoming semester exists.', 1;

        BEGIN TRANSACTION

            UPDATE Semesters
            SET is_current = 0

            UPDATE Semesters
            SET is_current = 1
            WHERE semester_id = @next_semester_id;

        COMMIT TRANSACTION

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO

-- Department_Curriculum Adding
CREATE PROCEDURE pr_DepartmentCurriculum_Add
    @department_id INT,
	@course_id INT

AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

			IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
				THROW 50004, 'Department does not exist.', 1;

			IF NOT EXISTS(SELECT 1 FROM Courses WHERE course_id = @course_id)
				THROW 50011, 'Course ID does not exist.', 1;

		IF EXISTS(SELECT 1 FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id)
				THROW 50011, 'Course ID does not exist.', 1;

		INSERT INTO Department_Curriculum (department_id, course_id)
			VALUES (@department_id, @course_id)

        COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;

    END CATCH
END;
GO

-- Department_Curriculum Remvoing
CREATE PROCEDURE pr_DepartmentCurriculum_Remove
    @department_id INT,
	@course_id INT

AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

		IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
			THROW 50004, 'Department does not exist.', 1;

		IF NOT EXISTS(SELECT 1 FROM Courses WHERE course_id = @course_id)
			THROW 50011, 'Course ID does not exist.', 1;

		IF NOT EXISTS(SELECT 1 FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id)
			THROW 50046, 'Department-Course does not exist in curriculum.', 1;

		DELETE FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id;

    END TRY
    BEGIN CATCH
        THROW;

    END CATCH
END;
GO

-- Department_Curriculum Remvoing
CREATE PROCEDURE pr_DepartmentCurriculum_Show
    @department_id INT,
	@course_id INT

AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

		IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
			THROW 50004, 'Department does not exist.', 1;

		IF NOT EXISTS(SELECT 1 FROM Courses WHERE course_id = @course_id)
			THROW 50011, 'Course ID does not exist.', 1;

		IF NOT EXISTS(SELECT 1 FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id)
			THROW 50046, 'Department-Course does not exist in curriculum.', 1;

		DELETE FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id;

    END TRY
    BEGIN CATCH
        THROW;

    END CATCH
END;
GO

CREATE PROCEDURE pr_DepartmentCurriculum_Show
    @department_id INT = NULL,
	@course_id INT = NULL

AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
		
		IF @department_id IS NOT NULL AND @course_id IS NULL BEGIN
			IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
				THROW 50004, 'Department does not exist.', 1;
		SELECT * FROM Department_Curriculum WHERE department_id = @department_id
		END

		IF @department_id IS NULL AND @course_id IS NOT NULL BEGIN
			IF NOT EXISTS(SELECT 1 FROM Courses WHERE course_id = @course_id)
				THROW 50011, 'Course ID does not exist.', 1;
		SELECT * FROM Department_Curriculum WHERE course_id = @course_id;
		END
		
		ELSE IF @department_id IS NOT NULL AND @course_id IS NOT NULL BEGIN

			IF NOT EXISTS(SELECT 1 FROM Departments WHERE department_id = @department_id)
					THROW 50004, 'Department does not exist.', 1;

			IF NOT EXISTS(SELECT 1 FROM Courses WHERE course_id = @course_id)
				THROW 50011, 'Course ID does not exist.', 1;

		IF NOT EXISTS(SELECT 1 FROM Department_Curriculum WHERE department_id = @department_id AND course_id = @course_id)
				THROW 50046, 'Department-Course does not exist in curriculum.', 1;

		SELECT * FROM Department_Curriculum WHERE course_id = @course_id AND department_id = @department_id
		END
		ELSE
			THROW 50049, 'Enter at lease one parameter', 1;
    END TRY
    BEGIN CATCH
        THROW
    END CATCH
END;
GO

-- Semesters Show
ALTER PROCEDURE pr_Semesters_Show
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        semester_id,
        start_date,
        end_date,
        is_current
    FROM Semesters
    ORDER BY start_date ASC;
END;
GO


-- Update Students
CREATE OR ALTER PROCEDURE dbo.pr_Student_Update
    @student_id CHAR(10),
    @first_name VARCHAR(100),
    @last_name VARCHAR(100),
    @gender TINYINT = NULL,
    @birth_date DATE = NULL,
    @phone VARCHAR(20) = NULL,
    @department_id INT,
    @entry_semester_id CHAR(4),
    @status_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Students WITH (UPDLOCK, HOLDLOCK) WHERE student_id = @student_id)
            THROW 50025, 'Student does not exist.', 1;
        IF NULLIF(LTRIM(RTRIM(@first_name)), '') IS NULL OR NULLIF(LTRIM(RTRIM(@last_name)), '') IS NULL
            THROW 50051, 'First and last names are required.', 1;
        IF @gender IS NOT NULL AND @gender NOT IN (1, 2)
            THROW 50003, 'Invalid gender.', 1;
        IF @birth_date > CONVERT(DATE, GETDATE())
            THROW 50052, 'Birth date cannot be in the future.', 1;
        IF NOT EXISTS (SELECT 1 FROM Departments WHERE department_id = @department_id)
            THROW 50004, 'Department does not exist.', 1;
        IF NOT EXISTS (SELECT 1 FROM Semesters WHERE semester_id = @entry_semester_id)
            THROW 50005, 'Entry semester does not exist.', 1;
        IF NOT EXISTS (SELECT 1 FROM Student_Status WHERE status_id = @status_id)
            THROW 50007, 'Student status does not exist.', 1;

        UPDATE Students
        SET first_name = LTRIM(RTRIM(@first_name)), last_name = LTRIM(RTRIM(@last_name)),
            gender = @gender, birth_date = @birth_date, phone = @phone,
            department_id = @department_id, entry_semester_id = @entry_semester_id,
            status_id = @status_id
        WHERE student_id = @student_id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO