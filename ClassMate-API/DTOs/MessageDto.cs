namespace ClassMate_API.DTOs
{
    public class MessageDto
    {
        public int Id { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime SentAtUtc { get; set; }
    }
}
