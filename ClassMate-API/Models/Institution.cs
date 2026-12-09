using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Institution
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Range(1, 50)] public int MaxCourseEnrollment { get; set; } = 1;
    public ICollection<InstitutionEmailDomain> EmailDomains { get; set; } = new List<InstitutionEmailDomain>();
    public ICollection<Semester> Semesters { get; set; } = new List<Semester>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
}
