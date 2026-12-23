USE db_University
GO

-- Show Average Grades of Departments
CREATE VIEW vw_Semester_Average_Grades_Departments
AS
	SELECT d.department_id, d.department_name AS Department, co.semester_id AS Semester, CAST(AVG(g.grade) AS DECIMAL(4,2)) AS [Average Grades] FROM Enrollments e 
	INNER JOIN Course_Offerings co ON e.offering_id = co.offering_id 
	INNER JOIN Students s ON e.student_id = s.student_id
	INNER JOIN Departments d ON s.department_id = d.department_id
	INNER JOIN Grades g ON e.enrollment_id = g.enrollment_id
	GROUP BY d.department_name, d.department_id,co.semester_id
GO

-- Show Course all offerings 
CREATE VIEW vw_CourseOfferings_per_Semester
AS
	SELECT co.semester_id as Semester, c.course_title as Course, c.credits as Credits, st.first_name + ' ' +  st.last_name as Instructor,
	offering_id as [Offering ID], exam_date as [Exam Date], capacity as Capacity
	FROM Course_Offerings co INNER JOIN Courses c on co.course_id = c.course_id
	INNER JOIN Staff st on co.staff_id = st.staff_id 
GO
