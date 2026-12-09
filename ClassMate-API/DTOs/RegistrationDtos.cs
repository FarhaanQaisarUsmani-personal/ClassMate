using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.DTOs
{
    public record RegistrationInstitutionDto(int Id, string Name);

    public class RegisterRequest
    {
        [Required, StringLength(150)]
        public string DisplayName { get; set; } = "";

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required]
        public string Password { get; set; } = "";

        [Range(1, int.MaxValue)]
        public int InstitutionId { get; set; }
    }
}
