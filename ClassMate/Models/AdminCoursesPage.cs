using System.ComponentModel.DataAnnotations;

namespace ClassMate.Models
{
    public class AdminCourseForm
    {
        [Range(1, int.MaxValue, ErrorMessage = "Select an institution.")]
        public int InstitutionId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a semester.")]
        public int SemesterId { get; set; }

        [Required, StringLength(30), Display(Name = "Course code")]
        public string Code { get; set; } = "";

        [Required, StringLength(150)]
        public string Title { get; set; } = "";
    }

    public record AdminCoursesPage(
        IReadOnlyList<InstitutionDto> Institutions,
        IReadOnlyList<SemesterDto> Semesters,
        IReadOnlyList<CourseDto> Courses,
        int? InstitutionId,
        int? SemesterId,
        int? EditId,
        AdminCourseForm Form);
}
