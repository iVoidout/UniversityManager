-- Demo: 10 Computer Engineering courses, two sections each, one meeting per section.
-- Sections intentionally overlap across courses to demonstrate the enrollment planner.
USE db_University
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @department_id INT = 10;
-- Set these explicitly if the automatically selected records are unsuitable.
DECLARE @type_id INT = NULL, @staff_id INT = NULL, @room_id INT = NULL;
DECLARE @alternate_staff INT = 101, @alternate_room INT = 2;
-- The snapshot has only one department 10 instructor. The second instructor
-- is from department 20; change this if a second department 10 instructor exists.
DECLARE @semester_id CHAR(4);
SELECT @type_id = COALESCE(@type_id, MIN(type_id)) FROM dbo.Course_Types;
SELECT @staff_id = COALESCE(@staff_id, MIN(i.staff_id))
FROM dbo.Instructors i JOIN dbo.Staff s ON s.staff_id = i.staff_id
WHERE s.department_id = @department_id;
SELECT @room_id = COALESCE(@room_id, MIN(room_id)) FROM dbo.Classrooms
WHERE available = 1 AND capacity >= 30;
IF (SELECT COUNT(*) FROM dbo.Semesters WHERE is_current = 1) <> 1
    THROW 50120, 'Set exactly one current semester first.', 1;
SELECT @semester_id = semester_id FROM dbo.Semesters WHERE is_current = 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE department_id = @department_id)
   OR NOT EXISTS (SELECT 1 FROM dbo.Course_Types WHERE type_id = @type_id)
   OR NOT EXISTS (SELECT 1 FROM dbo.Instructors i JOIN dbo.Staff s ON s.staff_id = i.staff_id
                  WHERE i.staff_id = @staff_id AND s.department_id = @department_id)
   OR NOT EXISTS (SELECT 1 FROM dbo.Classrooms WHERE room_id = @room_id AND available = 1 AND capacity >= 30)
   OR @alternate_staff = @staff_id OR @alternate_room = @room_id
   OR NOT EXISTS (SELECT 1 FROM dbo.Instructors WHERE staff_id = @alternate_staff)
   OR NOT EXISTS (SELECT 1 FROM dbo.Classrooms WHERE room_id = @alternate_room AND available = 1 AND capacity >= 25)
    THROW 50121, 'Check department, course type, department instructor and available room capacity.', 1;

-- Computer Engineering courses. Types: 1 General, 2 Basic, 3 Specialized, 4 Elective.
DECLARE @courses TABLE (id INT PRIMARY KEY, title VARCHAR(150), type_id INT, credits TINYINT);
INSERT @courses VALUES
 (2001, 'Data Structures and Algorithms', 3, 3),
 (2002, 'Computer Architecture', 2, 3),
 (2003, 'Operating Systems', 3, 3),
 (2004, 'Computer Networks', 3, 3),
 (2005, 'Embedded Systems', 3, 3),
 (2006, 'Digital Systems Design', 2, 3),
 (2007, 'Software Engineering', 3, 3),
 (2008, 'Microprocessors and Interfacing', 3, 3),
 (2009, 'Introduction to Robotics', 4, 3),
 (2010, 'Computer Security Fundamentals', 4, 3);

BEGIN TRY
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM dbo.Courses WITH (UPDLOCK, HOLDLOCK) WHERE course_id BETWEEN 2001 AND 2010)
        THROW 50122, 'One or more requested course IDs already exist.', 1;
    SET IDENTITY_INSERT dbo.Courses ON;
    INSERT dbo.Courses (course_id, course_title, credits, type_id, department_id)
    SELECT id, title, credits, type_id, @department_id FROM @courses;
    SET IDENTITY_INSERT dbo.Courses OFF;

    -- The enrollment page only lists courses in the student's department curriculum.
    INSERT dbo.Department_Curriculum (department_id, course_id)
    SELECT @department_id, id FROM @courses;

    DECLARE @id INT = 2001, @section INT, @day TINYINT, @offering CHAR(11),
            @start TIME(0), @end TIME(0), @teacher INT, @room INT, @capacity INT,
            @slot INT, @minutes INT;
    WHILE @id <= 2010
    BEGIN
        SET @section = 1;
        WHILE @section <= 2
        BEGIN
            SET @teacher = CASE WHEN @section = 1 THEN @staff_id ELSE @alternate_staff END;
            SET @room = CASE WHEN @section = 1 THEN @room_id ELSE @alternate_room END;
            SET @capacity = CASE WHEN @section = 1 THEN 30 ELSE 25 END;
            EXEC dbo.pr_CourseOffering_Add @course_id = @id, @staff_id = @teacher,
                 @capacity = @capacity, @exam_date = NULL, @current_semester_id = @semester_id;
            SET @offering = NULL;
            SELECT @offering = offering_id FROM dbo.Course_Offerings
            WHERE course_id = @id AND semester_id = @semester_id AND group_number = @section;
            IF @offering IS NULL THROW 50123, 'Offering was not created.', 1;
            SET @day = 1 + ((@id - 2001) % 6); -- Saturday through Thursday
            -- Swap section times so different courses can overlap for students.
            SET @slot = CASE WHEN @section = 1 THEN (@id - 2001) / 6
                             ELSE 1 - ((@id - 2001) / 6) END;
            SET @start = DATEADD(HOUR, 4 * @slot, CAST('12:00' AS TIME(0)));
            SET @minutes = 90 + 30 * ((@id - 2001) % 6); -- 90 to 240 minutes
            SET @end = DATEADD(MINUTE, @minutes, @start);
            EXEC dbo.pr_CourseSchedule_Add @offering_id = @offering, @day = @day,
                 @start_time = @start, @end_time = @end, @room_id = @room;
            SET @section += 1;
        END;
        SET @id += 1;
    END;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET IDENTITY_INSERT dbo.Courses OFF;
    THROW;
END CATCH;
