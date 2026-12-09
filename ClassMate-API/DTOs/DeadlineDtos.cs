using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.DTOs
{
    // Owner and institution are supplied by the authenticated account, never by the request body.
    public class DeadlineRequest
    {
        [Range(1, int.MaxValue)]
        public int SemesterId { get; set; }

        [Required, RegularExpression("^(personal|course)$")]
        public string Scope { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int? CourseId { get; set; }

        [Required, StringLength(150, MinimumLength = 1)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Display(Name = "Due date (UTC)")]
        public DateTime DueAtUtc { get; set; }
    }

    public class DeadlineDto
    {
        public int Id { get; set; }

        public int SemesterId { get; set; }

        public string Scope { get; set; } = string.Empty;

        public int? CourseId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime DueAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime UpdatedAtUtc { get; set; }
    }
}
