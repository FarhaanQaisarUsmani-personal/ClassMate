-- Demo selections using Sheridan course codes and titles.
-- Reuse an existing placeholder's ID when upgrading the Fall 2026 fixture.
WITH sample_courses(OldCode, Code, Title) AS (
    VALUES
        ('CMF2601', 'SYST25693', 'Advanced Web Application Development'),
        ('CMF2602', 'INFO24178', 'Computer & Network Security'),
        ('CMF2603', 'PROG32356', '.Net Technologies using C#'),
        ('CMF2604', 'TELE13167', 'Introduction to Data Communications and Networking'),
        ('CMF2605', 'SYST15123', 'Operating Systems – Linux'),
        ('CMF2606', 'MATH18584', 'Computer Math Fundamentals'),
        ('CMF2607', 'CULT17545GD', 'Introduction to Studies in Creativity')
)
INSERT INTO Courses (Id, InstitutionId, SemesterId, Code, Title)
SELECT old.Id, i.Id, s.Id, sample.Code, sample.Title
FROM Institutions AS i
JOIN Semesters AS s ON s.InstitutionId = i.Id
CROSS JOIN sample_courses AS sample
LEFT JOIN Courses AS old ON old.InstitutionId = i.Id
    AND old.SemesterId = s.Id AND old.Code = sample.OldCode
WHERE i.Name = 'Sheridan College' AND s.Name = 'Fall 2026'
ON CONFLICT (Id) DO UPDATE SET Code = excluded.Code, Title = excluded.Title
ON CONFLICT (InstitutionId, SemesterId, Code) DO NOTHING;
