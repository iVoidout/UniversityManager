-- Run in your connected SQL editor and save the results as a text file.
-- Read-only metadata and academic data; no Identity account secrets are selected.
USE db_University;
GO
SELECT DB_NAME() AS database_name, s.name AS schema_name, o.name, o.type_desc
FROM sys.objects o JOIN sys.schemas s ON s.schema_id = o.schema_id
WHERE o.is_ms_shipped = 0 ORDER BY o.type_desc, s.name, o.name;
SELECT s.name AS schema_name, t.name AS table_name, c.name AS column_name,
       ty.name AS data_type, c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity
FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id JOIN sys.types ty ON ty.user_type_id = c.user_type_id
ORDER BY s.name, t.name, c.column_id;
SELECT fk.name, OBJECT_SCHEMA_NAME(fk.parent_object_id) AS parent_schema,
       OBJECT_NAME(fk.parent_object_id) AS parent_table, COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS parent_column,
       OBJECT_NAME(fk.referenced_object_id) AS referenced_table,
       COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS referenced_column
FROM sys.foreign_keys fk JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id;
SELECT OBJECT_NAME(parent_object_id) AS table_name, name, definition FROM sys.check_constraints;
SELECT OBJECT_NAME(i.object_id) AS table_name, i.name, i.is_primary_key, i.is_unique,
       COL_NAME(ic.object_id, ic.column_id) AS column_name, ic.key_ordinal
FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
WHERE i.index_id > 0 ORDER BY table_name, i.name, ic.key_ordinal;
SELECT OBJECT_SCHEMA_NAME(o.object_id) AS schema_name, o.name, o.type_desc, m.definition
FROM sys.objects o JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.is_ms_shipped = 0 ORDER BY o.type_desc, o.name;
GO
SELECT * FROM dbo.Departments;
SELECT * FROM dbo.Course_Types;
SELECT * FROM dbo.Courses ORDER BY course_id;
SELECT * FROM dbo.Semesters;
SELECT * FROM dbo.Course_Offerings;
SELECT * FROM dbo.Course_Schedule;
SELECT * FROM dbo.Classrooms;
SELECT * FROM dbo.Department_Curriculum;
SELECT * FROM dbo.Prerequisite_Courses;
SELECT i.staff_id, s.department_id FROM dbo.Instructors i JOIN dbo.Staff s ON s.staff_id = i.staff_id;
GO
USE db_UniversityAuth;
GO
-- Structure only for the authentication database.
SELECT s.name AS schema_name, t.name AS table_name, c.name AS column_name, ty.name AS data_type,
       c.max_length, c.is_nullable
FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id JOIN sys.types ty ON ty.user_type_id = c.user_type_id
ORDER BY s.name, t.name, c.column_id;
SELECT name, OBJECT_NAME(parent_object_id) AS table_name, definition FROM sys.check_constraints;
GO
