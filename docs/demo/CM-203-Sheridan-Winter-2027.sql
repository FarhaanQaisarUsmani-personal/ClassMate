-- Sheridan course titles used as demo selections, not official Winter 2027 offerings.
WITH sample_courses(Code, Title) AS (
    VALUES
        ('SYST31472', 'Cloud Infrastructure'),
        ('TELE31890', 'Virtualization'),
        ('CULT17545GD', 'Introduction to Studies in Creativity'),
        ('MATH11044', 'Linear Algebra'),
        ('MATH37198', 'Statistics for Data Science'),
        ('INFO23431', 'Introduction to Information Systems Security'),
        ('INFO23875', 'Operating Systems and Network Services')
)
INSERT INTO Courses (InstitutionId, SemesterId, Code, Title)
SELECT i.Id, s.Id, sample.Code, sample.Title
FROM Institutions AS i
JOIN Semesters AS s ON s.InstitutionId = i.Id
CROSS JOIN sample_courses AS sample
WHERE i.Name = 'Sheridan College' AND s.Name = 'Winter 2027'
ON CONFLICT (InstitutionId, SemesterId, Code) DO NOTHING;
