using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Data;

internal static class DevelopmentDemo
{
    private const string Email = "admin@classmate.test";

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        logger.LogInformation("Development SQLite database: {Database}", db.Database.GetDbConnection().DataSource);
        var newDatabase = !(await db.Database.GetAppliedMigrationsAsync()).Any();
        await db.Database.MigrateAsync();
        if (newDatabase || configuration.GetValue<bool>("DevelopmentDemo:ImportCourseCatalog"))
        {
            await DevelopmentCourseCatalog.ImportAsync(db, scope.ServiceProvider.GetRequiredService<ICourseService>());
        }

        var password = configuration["DevelopmentDemo:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(Email) is { } existing)
        {
            if (!await users.IsInRoleAsync(existing, ApplicationRoles.Admin))
            {
                logger.LogWarning("Demo Admin provisioning skipped because the demo email belongs to an account without the Admin role.");
            }
            return;
        }

        var sheridanId = await db.Institutions.Where(institution => institution.Name == "Sheridan College")
            .Select(institution => institution.Id).SingleAsync();
        var admin = new ApplicationUser
        {
            UserName = Email,
            Email = Email,
            DisplayName = "Demo Admin",
            InstitutionId = sheridanId
        };
        await using var transaction = await db.Database.BeginTransactionAsync();
        EnsureSucceeded(await users.CreateAsync(admin, password));
        EnsureSucceeded(await users.AddToRoleAsync(admin, ApplicationRoles.Admin));
        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Demo Admin provisioning failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }
}
