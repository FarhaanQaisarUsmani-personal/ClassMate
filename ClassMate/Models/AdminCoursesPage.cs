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

    public class AdminCoursesPage
    {
        public IReadOnlyList<InstitutionDto> Institutions { get; set; }
        public IReadOnlyList<SemesterDto> Semesters { get; set; }
        public IReadOnlyList<CourseDto> Courses { get; set; }
        public int? InstitutionId { get; set; }
        public int? SemesterId { get; set; }
        public int? EditId { get; set; }
        public AdminCourseForm Form { get; set; }

        public AdminCoursesPage(IReadOnlyList<InstitutionDto> institutions,
            IReadOnlyList<SemesterDto> semesters, IReadOnlyList<CourseDto> courses,
            int? institutionId, int? semesterId, int? editId, AdminCourseForm form)
        {
            Institutions = institutions;
            Semesters = semesters;
            Courses = courses;
            InstitutionId = institutionId;
            SemesterId = semesterId;
            EditId = editId;
            Form = form;
        }
    }
}
