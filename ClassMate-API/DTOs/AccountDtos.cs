using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.DTOs
{
    public class LoginRequest
    {
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required]
        public string Password { get; set; } = "";
    }

    public class UpdateProfileRequest
    {
        [Required, StringLength(150)]
        public string DisplayName { get; set; } = "";
    }

    public record ProfileDto(string Id, string? DisplayName, string? Email, int InstitutionId, string InstitutionName);
}
