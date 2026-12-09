using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class RegistrationService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _users;

        public RegistrationService(AppDbContext context, UserManager<ApplicationUser> users)
        {
            _context = context;
            _users = users;
        }

        public async Task<IdentityResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
            string email = request.Email.Trim();
            if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            {
                return IdentityResult.Failed(new IdentityErrorDescriber().InvalidEmail(email));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            string domain = address.Host.ToLowerInvariant();
            if (!await _context.InstitutionEmailDomains.AnyAsync(
                entry => entry.InstitutionId == request.InstitutionId && entry.Domain == domain, ct))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "UnapprovedDomain",
                    Description = "Use an email address with an approved domain for the selected institution."
                });
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = request.DisplayName.Trim(),
                InstitutionId = request.InstitutionId
            };
            var result = await _users.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return result;
            }

            result = await _users.AddToRoleAsync(user, ApplicationRoles.Student);
            if (result.Succeeded)
            {
                await transaction.CommitAsync(ct);
            }

            return result;
        }
    }
}
