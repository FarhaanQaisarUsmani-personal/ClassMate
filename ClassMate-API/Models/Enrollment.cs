using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Enrollment
{
    [Required]
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int SemesterId { get; set; }
    public int InstitutionId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
