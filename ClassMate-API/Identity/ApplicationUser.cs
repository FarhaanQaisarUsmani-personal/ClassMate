using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using ClassMate_API.Models;

namespace ClassMate_API.Identity;

// Extends Farhaan's IdentityUser in the same namespace; there is only one user table.
// TODO (Farhaan): use this type for registration, profiles, and Identity services.
public class ApplicationUser : IdentityUser
{
    [StringLength(150)]
    public string? DisplayName { get; set; }

    [Range(1, int.MaxValue)]
    public int InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Deadline> Deadlines { get; set; } = new List<Deadline>();
}
