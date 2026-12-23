CREATE DATABASE db_University
GO
USE db_University
GO

CREATE TABLE Semester_Types (
    type_id INT PRIMARY KEY,
    type_title VARCHAR(50) NOT NULL UNIQUE
)

CREATE TABLE Semesters (
	semester_id CHAR(4) PRIMARY KEY,
	semester_type INT NOT NULL,
	start_date DATE NOT NULL,
	end_date DATE NOT NULL,
	is_current BIT NOT NULL DEFAULT 0,

	FOREIGN KEY (semester_type)
		REFERENCES Semester_Types(type_id),

	CHECK (start_date < end_date)
)


CREATE TABLE Course_Types (
    type_id INT PRIMARY KEY,
    type_title VARCHAR(50) NOT NULL UNIQUE
)


CREATE TABLE Staff_Roles (
    role_id INT PRIMARY KEY,
    role_title VARCHAR(50) NOT NULL UNIQUE
)

CREATE TABLE Student_Status (
    status_id INT PRIMARY KEY,
    status_title VARCHAR(50) NOT NULL UNIQUE
)

CREATE TABLE Classrooms (
    room_id INT PRIMARY KEY,
    room_number VARCHAR(50) NOT NULL UNIQUE,
	floor INT NOT NULL,
	capacity INT NOT NULL,
	available BIT NOT NULL DEFAULT 1,

	UNIQUE (room_number, floor)
)


CREATE TABLE Departments (
    department_id INT IDENTITY(10,10) PRIMARY KEY,
    department_name VARCHAR(100) NOT NULL UNIQUE,
	required_graduation_credits INT,
	department_head_id INT
)

CREATE TABLE Staff (
    staff_id INT IDENTITY(100,1) PRIMARY KEY,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    national_id CHAR(10) NOT NULL UNIQUE,
    gender TINYINT,
    birth_date DATE,
    phone VARCHAR(15),
    department_id INT NOT NULL,
    role_id INT NOT NULL,
    hiring_date DATE NOT NULL,

    FOREIGN KEY (department_id)
        REFERENCES Departments(department_id),

    FOREIGN KEY (role_id)
        REFERENCES Staff_Roles(role_id),

    CHECK (gender IN (1, 2) OR gender IS NULL)
)

ALTER TABLE Departments
ADD CONSTRAINT FK_Departments_Staff
FOREIGN KEY (department_head_id)
REFERENCES Staff(staff_id)


CREATE TABLE Instructors (
    staff_id INT PRIMARY KEY,
    degree VARCHAR(100),
    specialization VARCHAR(100),

    FOREIGN KEY (staff_id)
        REFERENCES Staff(staff_id)
)

CREATE TABLE Students (
    student_id CHAR(10) PRIMARY KEY,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    national_id CHAR(10) NOT NULL UNIQUE,
    gender TINYINT,
    birth_date DATE,
    phone VARCHAR(20),
    department_id INT NOT NULL,
    entry_semester_id CHAR(4) NOT NULL,
    status_id INT NOT NULL,

    FOREIGN KEY (department_id)
        REFERENCES Departments(department_id),

    FOREIGN KEY (entry_semester_id)
        REFERENCES Semesters(semester_id),

	FOREIGN KEY (status_id)
        REFERENCES Student_Status(status_id),

    CHECK (gender IN (1, 2) OR gender IS NULL)

)

CREATE TABLE Courses (
    course_id INT IDENTITY(1001,1) PRIMARY KEY,
    course_title VARCHAR(150) NOT NULL,
    credits TINYINT NOT NULL,
    type_id INT NOT NULL,
    department_id INT NOT NULL,

    FOREIGN KEY (type_id)
        REFERENCES Course_Types(type_id),

    FOREIGN KEY (department_id)
        REFERENCES Departments(department_id),

	CHECK (course_id BETWEEN 1001 AND 9999),
    CHECK (credits > 0)
)

CREATE TABLE Course_Offerings (
    offering_id CHAR(11) PRIMARY KEY,
    course_id INT NOT NULL,
    staff_id INT NOT NULL,
    semester_id CHAR(4) NOT NULL,
    group_number INT NOT NULL,
	capacity INT NOT NULL,
    exam_date DATE,

    FOREIGN KEY (course_id)
        REFERENCES Courses(course_id),

    FOREIGN KEY (staff_id)
        REFERENCES Instructors(staff_id),

    FOREIGN KEY (semester_id)
        REFERENCES Semesters(semester_id),

    UNIQUE (course_id, semester_id, group_number),

	CHECK (group_number BETWEEN 0 AND 99),
    CHECK (group_number >= 0),
	CHECK (capacity > 0)
)

CREATE TABLE Prerequisite_Courses (
    course_id INT NOT NULL,
    prerequisite_course_id INT NOT NULL,

    PRIMARY KEY (course_id, prerequisite_course_id),

    FOREIGN KEY (course_id)
        REFERENCES Courses(course_id),

    FOREIGN KEY (prerequisite_course_id)
        REFERENCES Courses(course_id),

    CHECK (course_id <> prerequisite_course_id)
)

CREATE TABLE Enrollments (
    enrollment_id INT IDENTITY(1,1) PRIMARY KEY,
    offering_id CHAR(11) NOT NULL,
    student_id CHAR(10) NOT NULL,
    enrollment_date DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    attempt_number TINYINT NOT NULL DEFAULT 1,

    FOREIGN KEY (offering_id)
        REFERENCES Course_Offerings(offering_id),

    FOREIGN KEY (student_id)
        REFERENCES Students(student_id),

    UNIQUE (student_id, offering_id),

    CHECK (attempt_number > 0)
)

CREATE TABLE Grades (
    grade_id INT IDENTITY(1,1) PRIMARY KEY,
    enrollment_id INT NOT NULL UNIQUE,
    grade DECIMAL(4,2) NOT NULL,
    entry_date DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    FOREIGN KEY (enrollment_id)
        REFERENCES Enrollments(enrollment_id),

    CHECK (grade BETWEEN 0 AND 20)
)


CREATE TABLE Course_Schedule (
    schedule_id INT IDENTITY(1,1) PRIMARY KEY,
    offering_id CHAR(11) NOT NULL,
    day TINYINT NOT NULL,
    start_time TIME(0) NOT NULL,
    end_time TIME(0) NOT NULL,
    room_id INT NOT NULL,

    FOREIGN KEY (offering_id)
        REFERENCES Course_Offerings(offering_id),

    FOREIGN KEY (room_id)
        REFERENCES Classrooms(room_id),

    CHECK (day BETWEEN 1 AND 7),
    CHECK (start_time < end_time)
)

CREATE TABLE Table_Logs (
    log_id BIGINT IDENTITY(1,1) PRIMARY KEY,
    action VARCHAR(10) NOT NULL,
    table_name VARCHAR(100) NOT NULL,
    record_id VARCHAR(100) NOT NULL,
    old_value VARCHAR(MAX),
    new_value VARCHAR(MAX),
    action_date DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CHECK (action IN ('INSERT', 'UPDATE', 'DELETE'))
)

CREATE TABLE Department_Curriculum (
	department_id INT,
	course_id INT,

	PRIMARY KEY(department_id, course_id),

	FOREIGN KEY(department_id)
		REFERENCES Departments(department_id),
	
	FOREIGN KEY(course_id)
		REFERENCES Courses(course_id)
)

