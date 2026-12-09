using ClassMate_API.Models;
using ClassMate_API.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Data;

internal static class DemoData
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "classmate-student", Name = ApplicationRoles.Student, NormalizedName = "STUDENT", ConcurrencyStamp = "classmate-student-v1" },
            new IdentityRole { Id = "classmate-admin", Name = ApplicationRoles.Admin, NormalizedName = "ADMIN", ConcurrencyStamp = "classmate-admin-v1" });
        // Illustrative configuration only: limits, domains, dates, and offerings need institutional confirmation.
        // Never seed accounts, credentials, messages, or personal information.
        b.Entity<Institution>().HasData(
            new Institution { Id = 1, Name = "Sheridan College", MaxCourseEnrollment = 7 },
            new Institution { Id = 2, Name = "Humber Polytechnic", MaxCourseEnrollment = 6 },
            new Institution { Id = 3, Name = "Seneca Polytechnic", MaxCourseEnrollment = 5 });
        b.Entity<InstitutionEmailDomain>().HasData(
            new InstitutionEmailDomain { Id = 1, InstitutionId = 1, Domain = "sheridancollege.ca" },
            new InstitutionEmailDomain { Id = 2, InstitutionId = 1, Domain = "shernet.sheridancollege.ca" },
            new InstitutionEmailDomain { Id = 3, InstitutionId = 2, Domain = "humber.ca" },
            new InstitutionEmailDomain { Id = 4, InstitutionId = 3, Domain = "myseneca.ca" });
        b.Entity<Semester>().HasData(
            new Semester { Id = 1, InstitutionId = 1, Name = "Fall 2026", StartDate = new(2026, 9, 8), EndDate = new(2026, 12, 18) },
            new Semester { Id = 2, InstitutionId = 1, Name = "Winter 2027", StartDate = new(2027, 1, 11), EndDate = new(2027, 4, 23) },
            new Semester { Id = 3, InstitutionId = 2, Name = "Winter 2027", StartDate = new(2027, 1, 11), EndDate = new(2027, 4, 23) },
            new Semester { Id = 4, InstitutionId = 3, Name = "Winter 2027", StartDate = new(2027, 1, 11), EndDate = new(2027, 4, 23) });
        b.Entity<Course>().HasData(
            new Course { Id = 1, InstitutionId = 1, SemesterId = 1, Code = "PROG30000", Title = "Enterprise Software Systems" },
            new Course { Id = 2, InstitutionId = 1, SemesterId = 2, Code = "PROG30000", Title = "Enterprise Software Systems (Demo)" },
            new Course { Id = 3, InstitutionId = 2, SemesterId = 3, Code = "DEMO100", Title = "Software Development (Demo)" },
            new Course { Id = 4, InstitutionId = 3, SemesterId = 4, Code = "DEMO100", Title = "Database Systems (Demo)" });
    }
}
