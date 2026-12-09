using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClassMate.Models
{
    public class RegistrationForm
    {
        [Required, StringLength(150), Display(Name = "Display name")]
        public string DisplayName { get; set; } = "";

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Select an institution."), Display(Name = "Institution")]
        public int InstitutionId { get; set; }

        [BindNever]
        public IReadOnlyList<SelectListItem> Institutions { get; set; } = [];
    }
}
