using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Data;

internal static class DevelopmentCourseCatalog
{
    private static readonly (string Semester, string Code, string Title)[] SheridanCourses =
    [
        ("Fall 2026", "CULT17545GD", "Introduction to Studies in Creativity"),
        ("Fall 2026", "INFO24178", "Computer & Network Security"),
        ("Fall 2026", "MATH18584", "Computer Math Fundamentals"),
        ("Fall 2026", "PROG32356", ".Net Technologies using C#"),
        ("Fall 2026", "SYST15123", "Operating Systems – Linux"),
        ("Fall 2026", "SYST25693", "Advanced Web Application Development"),
        ("Fall 2026", "TELE13167", "Introduction to Data Communications and Networking"),
        ("Winter 2027", "CULT17545GD", "Introduction to Studies in Creativity"),
        ("Winter 2027", "INFO23431", "Introduction to Information Systems Security"),
        ("Winter 2027", "INFO23875", "Operating Systems and Network Services"),
        ("Winter 2027", "MATH11044", "Linear Algebra"),
        ("Winter 2027", "MATH37198", "Statistics for Data Science"),
        ("Winter 2027", "SYST31472", "Cloud Infrastructure"),
        ("Winter 2027", "TELE31890", "Virtualization")
    ];

    public static async Task ImportAsync(AppDbContext db, ICourseService courses)
    {
        var institutionId = await db.Institutions.Where(institution => institution.Name == "Sheridan College")
            .Select(institution => institution.Id).SingleAsync();
        var semesters = await db.Semesters.Where(semester => semester.InstitutionId == institutionId)
            .ToListAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var existing = (await courses.ListAsync()).Where(course => course.InstitutionId == institutionId)
            .Select(course => (course.SemesterId, course.Code.ToUpperInvariant())).ToHashSet();

        foreach (var (semester, code, title) in SheridanCourses)
        {
            var semesterId = semesters.Single(term => term.Name == semester).Id;
            if (existing.Add((semesterId, code)))
            {
                await courses.CreateAsync(new CourseRequest
                {
                    InstitutionId = institutionId,
                    SemesterId = semesterId,
                    Code = code,
                    Title = title
                });
            }
        }
        await transaction.CommitAsync();
    }
}
