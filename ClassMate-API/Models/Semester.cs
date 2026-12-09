using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Semester
{
    public int Id { get; set; }
    public int InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;
    [Required, StringLength(80)] public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<Deadline> Deadlines { get; set; } = new List<Deadline>();
}
