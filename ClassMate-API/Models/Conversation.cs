using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

// TODO (Artem): implement membership authorization and coordinate archive fields before adding migrations.
public class Conversation
{
    public int Id { get; set; }
    public int InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public bool IsDefaultCourseChat { get; set; }
    public bool IsArchived { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
