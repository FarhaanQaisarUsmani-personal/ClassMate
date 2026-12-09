using System.ComponentModel.DataAnnotations;

namespace ClassMate.Models
{
    public class LoginForm
    {
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public class ProfileForm
    {
        [Required, StringLength(150), Display(Name = "Display name")]
        public string DisplayName { get; set; } = "";
    }

    public record AccountProfile(string Id, string? DisplayName, string? Email, int InstitutionId, string InstitutionName);

    public record ProfilePage(AccountProfile Profile, ProfileForm Form, bool CanManageUsers);

    public record AdminUserRow(string Id, string? DisplayName, string? Email, string InstitutionName,
        IReadOnlyList<string> Roles, bool IsDisabled);
}
