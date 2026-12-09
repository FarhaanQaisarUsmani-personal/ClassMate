using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class ConversationParticipant
{
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    [Required]
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public int InstitutionId { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
