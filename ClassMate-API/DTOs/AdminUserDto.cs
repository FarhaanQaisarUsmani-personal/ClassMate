namespace ClassMate_API.DTOs
{
    public record AdminUserDto(string Id, string? DisplayName, string? Email, string InstitutionName,
        IReadOnlyList<string> Roles, bool IsDisabled);
}
