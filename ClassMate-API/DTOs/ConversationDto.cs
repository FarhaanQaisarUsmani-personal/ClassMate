namespace ClassMate_API.DTOs
{
    public class ConversationDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? CourseCode { get; set; }

        public bool IsArchived { get; set; }

        public List<MessageDto> Messages { get; set; } = new();
    }
}
