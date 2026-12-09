using System.ComponentModel.DataAnnotations;
using ClassMate_API.Identity;

namespace ClassMate_API.Models;

public class Message
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    [Required]
    public string SenderId { get; set; } = "";
    public ConversationParticipant Sender { get; set; } = null!;
    [Required, StringLength(4000)] public string Body { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
