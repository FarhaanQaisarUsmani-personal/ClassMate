using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Deadline
{
    public int Id { get; set; }
    public int InstitutionId { get; set; }
    public int SemesterId { get; set; }
    public Semester Semester { get; set; } = null!;
    [Required]
    public string OwnerId { get; set; } = "";
    public ApplicationUser Owner { get; set; } = null!;
    // A null CourseId means a personal deadline. Ownership always records the creator.
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [StringLength(2000)] public string? Description { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
