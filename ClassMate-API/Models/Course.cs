using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Course
{
    public int Id { get; set; }
    public int InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;
    public int SemesterId { get; set; }
    public Semester Semester { get; set; } = null!;
    [Required, StringLength(30)] public string Code { get; set; } = "";
    [Required, StringLength(150)] public string Title { get; set; } = "";
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Deadline> Deadlines { get; set; } = new List<Deadline>();
    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}
