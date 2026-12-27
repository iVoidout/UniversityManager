-- Remove only the previously seeded Computer Engineering demo courses.
-- Run before Seed Department 10 Courses.sql. First run with @confirm = 0;
-- review the output, then set @confirm = 1 and run again to delete.
USE db_University
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
DECLARE @confirm BIT = 1;

DECLARE @expected TABLE (course_id INT PRIMARY KEY, title VARCHAR(150));
INSERT @expected VALUES
 (2001, 'Data Structures and Algorithms'), (2002, 'Computer Architecture'),
 (2003, 'Operating Systems'), (2004, 'Computer Networks'),
 (2005, 'Embedded Systems'), (2006, 'Digital Systems Design'),
 (2007, 'Software Engineering'), (2008, 'Microprocessors and Interfacing'),
 (2009, 'Introduction to Robotics'), (2010, 'Computer Security Fundamentals');

BEGIN TRY
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM dbo.Courses c WITH (UPDLOCK, HOLDLOCK)
               JOIN @expected e ON e.course_id = c.course_id
               WHERE c.department_id <> 10 OR c.course_title <> e.title)
        THROW 50124, 'An ID belongs to a different course. Nothing was deleted.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Enrollments e
               JOIN dbo.Course_Offerings o ON o.offering_id = e.offering_id
               JOIN @expected c ON c.course_id = o.course_id)
        THROW 50125, 'A demo offering has student enrollments. Nothing was deleted.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Course_Offerings o JOIN @expected c ON c.course_id = o.course_id
               WHERE o.group_number NOT IN (1, 2) OR o.staff_id NOT IN (100, 101))
       OR (SELECT COUNT(DISTINCT o.semester_id) FROM dbo.Course_Offerings o
           JOIN @expected c ON c.course_id = o.course_id) > 1
        THROW 50128, 'Offerings differ from the seed. Review them manually.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Prerequisite_Courses p
               WHERE p.course_id IN (SELECT course_id FROM @expected)
                  OR p.prerequisite_course_id IN (SELECT course_id FROM @expected))
        THROW 50126, 'A demo course has prerequisite links. Review them before deleting.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Department_Curriculum dc
               JOIN @expected c ON c.course_id = dc.course_id WHERE dc.department_id <> 10)
        THROW 50127, 'A demo course belongs to another department curriculum.', 1;

    -- Review these result sets to see exactly what will be removed.
    SELECT c.course_id, c.course_title FROM dbo.Courses c
    JOIN @expected e ON e.course_id = c.course_id;
    SELECT o.offering_id, o.course_id, o.semester_id FROM dbo.Course_Offerings o
    JOIN @expected e ON e.course_id = o.course_id;

    IF @confirm = 0
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END;

    DELETE cs FROM dbo.Course_Schedule cs
    JOIN dbo.Course_Offerings o ON o.offering_id = cs.offering_id
    JOIN @expected e ON e.course_id = o.course_id;
    DELETE o FROM dbo.Course_Offerings o JOIN @expected e ON e.course_id = o.course_id;
    DELETE dc FROM dbo.Department_Curriculum dc JOIN @expected e ON e.course_id = dc.course_id
    WHERE dc.department_id = 10;
    DELETE c FROM dbo.Courses c JOIN @expected e ON e.course_id = c.course_id
    WHERE c.department_id = 10 AND c.course_title = e.title;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
