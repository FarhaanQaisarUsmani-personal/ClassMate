using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.DTOs
{
    public class SendMessageDto
    {
        [Required, StringLength(4000)]
        public string Body { get; set; } = string.Empty;
    }
}
