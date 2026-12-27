USE db_University
GO

-- Logging Trigger: Student
CREATE TRIGGER tr_Student_Logs
	ON Students
	AFTER UPDATE, INSERT, DELETE
	AS
	BEGIN
		IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
				SELECT 'UPDATE', 'Students', i.student_id,
				(SELECT * FROM deleted  WHERE student_id = d.student_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				(SELECT * FROM inserted WHERE student_id = i.student_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i INNER JOIN deleted d ON i.student_id = d.student_id
			END
		ELSE IF EXISTS (SELECT 1 FROM inserted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
				SELECT 'INSERT', 'Students', i.student_id,
				(SELECT * FROM inserted WHERE student_id = i.student_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i 
			END
		ELSE IF EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
				SELECT 'DELETE', 'Students', d.student_id,
				(SELECT * FROM deleted WHERE student_id = d.student_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM deleted d 
			END

	END
GO

-- Logging Trigger: Department_Curriculum
CREATE OR ALTER TRIGGER dbo.tr_Department_Curriculum_Logs
ON dbo.Department_Curriculum
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
    SELECT
        CASE WHEN d.department_id IS NULL THEN 'INSERT'
             WHEN i.department_id IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
        'Department_Curriculum',
        CONCAT(COALESCE(i.department_id, d.department_id), '-', COALESCE(i.course_id, d.course_id)),
        CASE WHEN d.department_id IS NOT NULL THEN
            (SELECT d.department_id, d.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
        CASE WHEN i.department_id IS NOT NULL THEN
            (SELECT i.department_id, i.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
        SYSDATETIME()
    FROM inserted i
    FULL OUTER JOIN deleted d
      ON d.department_id = i.department_id AND d.course_id = i.course_id;
END
GO

-- Logging Trigger: Enrollment_Windows
CREATE OR ALTER TRIGGER dbo.tr_Enrollment_Windows_Logs
ON dbo.Enrollment_Windows
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
    SELECT
        CASE WHEN d.department_id IS NULL THEN 'INSERT'
             WHEN i.department_id IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
        'Enrollment_Windows',
        CONCAT(COALESCE(i.department_id, d.department_id), '-', COALESCE(i.semester_id, d.semester_id)),
        CASE WHEN d.department_id IS NOT NULL THEN
            (SELECT d.department_id, d.semester_id, d.enrollment_start_utc,
                    d.enrollment_end_utc, d.withdrawal_deadline_utc
             FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
        CASE WHEN i.department_id IS NOT NULL THEN
            (SELECT i.department_id, i.semester_id, i.enrollment_start_utc,
                    i.enrollment_end_utc, i.withdrawal_deadline_utc
             FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
        SYSDATETIME()
    FROM inserted i
    FULL OUTER JOIN deleted d
      ON d.department_id = i.department_id AND d.semester_id = i.semester_id;
END
GO

-- Logging Trigger: Staff
CREATE TRIGGER tr_Staff_Logs
	ON Staff
	AFTER UPDATE, INSERT, DELETE
	AS
	BEGIN
		IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
				SELECT 'UPDATE', 'Staff', i.staff_id,
				(SELECT * FROM deleted  WHERE staff_id = d.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				(SELECT * FROM inserted WHERE staff_id = i.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i INNER JOIN deleted d ON i.staff_id = d.staff_id
			END
		ELSE IF EXISTS (SELECT 1 FROM inserted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
				SELECT 'INSERT', 'Staff', i.staff_id,
				(SELECT * FROM inserted WHERE staff_id = i.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i 
			END
		ELSE IF EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
				SELECT 'DELETE', 'Staff', d.staff_id,
				(SELECT * FROM deleted WHERE staff_id = d.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM deleted d 
			END
	END
GO

-- Logging Trigger: Instructors
CREATE TRIGGER tr_Instructors_Logs
    ON Instructors
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Instructors', i.staff_id,
                (SELECT * FROM deleted WHERE staff_id = d.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE staff_id = i.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.staff_id = d.staff_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Instructors', i.staff_id,
                (SELECT * FROM inserted WHERE staff_id = i.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Instructors', d.staff_id,
                (SELECT * FROM deleted WHERE staff_id = d.staff_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Courses
CREATE TRIGGER tr_Courses_Logs
	ON Courses
	AFTER UPDATE, INSERT, DELETE
	AS
	BEGIN
		IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
				SELECT 'UPDATE', 'Courses', i.course_id,
				(SELECT * FROM deleted  WHERE course_id = d.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				(SELECT * FROM inserted WHERE course_id = i.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i INNER JOIN deleted d ON i.course_id = d.course_id
			END
		ELSE IF EXISTS (SELECT 1 FROM inserted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
				SELECT 'INSERT', 'Courses', i.course_id,
				(SELECT * FROM inserted WHERE course_id = i.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM inserted i 
			END
		ELSE IF EXISTS (SELECT 1 FROM deleted)
			BEGIN
				INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
				SELECT 'DELETE', 'Courses', d.course_id,
				(SELECT * FROM deleted WHERE course_id = d.course_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
				SYSDATETIME()
				FROM deleted d 
			END
	END
GO

-- Logging Trigger: Semesters
CREATE TRIGGER tr_Semesters_Logs
    ON Semesters
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Semesters', i.semester_id,
                (SELECT * FROM deleted WHERE semester_id = d.semester_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE semester_id = i.semester_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.semester_id = d.semester_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Semesters', i.semester_id,
                (SELECT * FROM inserted WHERE semester_id = i.semester_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Semesters', d.semester_id,
                (SELECT * FROM deleted WHERE semester_id = d.semester_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Course_Types
CREATE TRIGGER tr_Course_Types_Logs
    ON Course_Types
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Course_Types', i.type_id,
                (SELECT * FROM deleted WHERE type_id = d.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE type_id = i.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.type_id = d.type_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Course_Types', i.type_id,
                (SELECT * FROM inserted WHERE type_id = i.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Course_Types', d.type_id,
                (SELECT * FROM deleted WHERE type_id = d.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Semester_Types
CREATE TRIGGER tr_Semester_Types_Logs
    ON Semester_Types
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Semester_Types', i.type_id,
                (SELECT * FROM deleted WHERE type_id = d.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE type_id = i.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.type_id = d.type_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Semester_Types', i.type_id,
                (SELECT * FROM inserted WHERE type_id = i.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Semester_Types', d.type_id,
                (SELECT * FROM deleted WHERE type_id = d.type_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Staff_Roles
CREATE TRIGGER tr_Staff_Roles_Logs
    ON Staff_Roles
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Staff_Roles', i.role_id,
                (SELECT * FROM deleted WHERE role_id = d.role_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE role_id = i.role_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.role_id = d.role_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Staff_Roles', i.role_id,
                (SELECT * FROM inserted WHERE role_id = i.role_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Staff_Roles', d.role_id,
                (SELECT * FROM deleted WHERE role_id = d.role_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Student_Status
CREATE TRIGGER tr_Student_Status_Logs
    ON Student_Status
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Student_Status', i.status_id,
                (SELECT * FROM deleted WHERE status_id = d.status_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE status_id = i.status_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.status_id = d.status_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Student_Status', i.status_id,
                (SELECT * FROM inserted WHERE status_id = i.status_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Student_Status', d.status_id,
                (SELECT * FROM deleted WHERE status_id = d.status_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Classrooms
CREATE TRIGGER tr_Classrooms_Logs
    ON Classrooms
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Classrooms', i.room_id,
                (SELECT * FROM deleted WHERE room_id = d.room_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE room_id = i.room_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.room_id = d.room_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Classrooms', i.room_id,
                (SELECT * FROM inserted WHERE room_id = i.room_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Classrooms', d.room_id,
                (SELECT * FROM deleted WHERE room_id = d.room_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Departments
CREATE TRIGGER tr_Departments_Logs
    ON Departments
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Departments', i.department_id,
                (SELECT * FROM deleted WHERE department_id = d.department_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE department_id = i.department_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.department_id = d.department_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Departments', i.department_id,
                (SELECT * FROM inserted WHERE department_id = i.department_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Departments', d.department_id,
                (SELECT * FROM deleted WHERE department_id = d.department_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Courses_Offerings
CREATE TRIGGER tr_Course_Offerings_Logs
    ON Course_Offerings
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Course_Offerings', i.offering_id,
                (SELECT * FROM deleted WHERE offering_id = d.offering_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE offering_id = i.offering_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.offering_id = d.offering_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Course_Offerings', i.offering_id,
                (SELECT * FROM inserted WHERE offering_id = i.offering_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Course_Offerings', d.offering_id,
                (SELECT * FROM deleted WHERE offering_id = d.offering_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Prerequisite_Courses
CREATE TRIGGER tr_Prerequisite_Courses_Logs
    ON Prerequisite_Courses
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Prerequisite_Courses',
                CONCAT(i.course_id, '-', i.prerequisite_course_id),
                (SELECT * FROM deleted
                 WHERE course_id = d.course_id AND prerequisite_course_id = d.prerequisite_course_id
                 FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted
                 WHERE course_id = i.course_id AND prerequisite_course_id = i.prerequisite_course_id
                 FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
                INNER JOIN deleted d
                ON i.course_id = d.course_id
                AND i.prerequisite_course_id = d.prerequisite_course_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Prerequisite_Courses',
                CONCAT(i.course_id, '-', i.prerequisite_course_id),
                (SELECT * FROM inserted
                 WHERE course_id = i.course_id AND prerequisite_course_id = i.prerequisite_course_id
                 FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Prerequisite_Courses',
                CONCAT(d.course_id, '-', d.prerequisite_course_id),
                (SELECT * FROM deleted
                 WHERE course_id = d.course_id AND prerequisite_course_id = d.prerequisite_course_id
                 FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO
-- Logging Trigger: Enrollments
CREATE TRIGGER tr_Enrollments_Logs
    ON Enrollments
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Enrollments', i.enrollment_id,
                (SELECT * FROM deleted WHERE enrollment_id = d.enrollment_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE enrollment_id = i.enrollment_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.enrollment_id = d.enrollment_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Enrollments', i.enrollment_id,
                (SELECT * FROM inserted WHERE enrollment_id = i.enrollment_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Enrollments', d.enrollment_id,
                (SELECT * FROM deleted WHERE enrollment_id = d.enrollment_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Grades
CREATE TRIGGER tr_Grades_Logs
    ON Grades
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Grades', i.grade_id,
                (SELECT * FROM deleted WHERE grade_id = d.grade_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE grade_id = i.grade_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.grade_id = d.grade_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Grades', i.grade_id,
                (SELECT * FROM inserted WHERE grade_id = i.grade_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Grades', d.grade_id,
                (SELECT * FROM deleted WHERE grade_id = d.grade_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO

-- Logging Trigger: Course_Schedule
CREATE TRIGGER tr_Course_Schedule_Logs
    ON Course_Schedule
    AFTER UPDATE, INSERT, DELETE
    AS
    BEGIN
        IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, new_value, action_date)
                SELECT 'UPDATE', 'Course_Schedule', i.schedule_id,
                (SELECT * FROM deleted WHERE schedule_id = d.schedule_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                (SELECT * FROM inserted WHERE schedule_id = i.schedule_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i INNER JOIN deleted d ON i.schedule_id = d.schedule_id
            END
        ELSE IF EXISTS (SELECT 1 FROM inserted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, new_value, action_date)
                SELECT 'INSERT', 'Course_Schedule', i.schedule_id,
                (SELECT * FROM inserted WHERE schedule_id = i.schedule_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM inserted i
            END
        ELSE IF EXISTS (SELECT 1 FROM deleted)
            BEGIN
                INSERT INTO Table_Logs (action, table_name, record_id, old_value, action_date)
                SELECT 'DELETE', 'Course_Schedule', d.schedule_id,
                (SELECT * FROM deleted WHERE schedule_id = d.schedule_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                SYSDATETIME()
                FROM deleted d
            END
    END
GO
