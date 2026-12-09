using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.DTOs
{
    public class InstitutionRequest
    {
        [Required, StringLength(150, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 50)]
        public int MaxCourseEnrollment { get; set; }
    }

    public class InstitutionDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int MaxCourseEnrollment { get; set; }
    }

    public class EmailDomainRequest
    {
        [Range(1, int.MaxValue)]
        public int InstitutionId { get; set; }

        [Required, StringLength(253, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z0-9](?:[a-zA-Z0-9-]*[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]*[a-zA-Z0-9])?)+$")]
        public string Domain { get; set; } = string.Empty;
    }

    public class EmailDomainDto
    {
        public int Id { get; set; }

        public int InstitutionId { get; set; }

        public string Domain { get; set; } = string.Empty;
    }

    public class SemesterRequest
    {
        [Range(1, int.MaxValue)]
        public int InstitutionId { get; set; }

        [Required, StringLength(80, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }
    }

    public class SemesterDto
    {
        public int Id { get; set; }

        public int InstitutionId { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }
    }

    public class CourseRequest
    {
        [Range(1, int.MaxValue)]
        public int InstitutionId { get; set; }

        [Range(1, int.MaxValue)]
        public int SemesterId { get; set; }

        [Required, StringLength(30, MinimumLength = 1)]
        public string Code { get; set; } = string.Empty;

        [Required, StringLength(150, MinimumLength = 1)]
        public string Title { get; set; } = string.Empty;
    }

    public class CourseDto
    {
        public int Id { get; set; }

        public int InstitutionId { get; set; }

        public int SemesterId { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
    }
}
