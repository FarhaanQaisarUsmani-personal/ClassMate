BEGIN IMMEDIATE;

INSERT INTO Semesters (InstitutionId, Name, StartDate, EndDate)
SELECT Id, 'CM-203 Enrollment Demo', '2027-01-11', '2027-04-23'
FROM Institutions
WHERE Name = 'Sheridan College'
ON CONFLICT (InstitutionId, Name) DO NOTHING;

WITH RECURSIVE demo_courses(InstitutionId, SemesterId, Number, CourseLimit) AS (
    SELECT i.Id, s.Id, 1, i.MaxCourseEnrollment
    FROM Institutions i
    JOIN Semesters s ON s.InstitutionId = i.Id
    WHERE i.Name = 'Sheridan College' AND s.Name = 'CM-203 Enrollment Demo'
    UNION ALL
    SELECT InstitutionId, SemesterId, Number + 1, CourseLimit
    FROM demo_courses
    WHERE Number <= CourseLimit
)
INSERT INTO Courses (InstitutionId, SemesterId, Code, Title)
SELECT InstitutionId, SemesterId, printf('CMDEMO%02d', Number), printf('Demo Course %02d', Number)
FROM demo_courses
WHERE true
ON CONFLICT (InstitutionId, SemesterId, Code) DO NOTHING;

COMMIT;
