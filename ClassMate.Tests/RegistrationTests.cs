using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Models;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace ClassMate.Tests
{
    [TestClass]
    public class RegistrationTests
    {
        [TestMethod]
        public async Task Migration_PreservesExistingUserAndStudentRole()
        {
            await using var database = await TestDatabase.OpenAsync();
            var context = database.Context;
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261209031516_SeedApplicationRoles");
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO Institutions (Id, Name, MaxCourseEnrollment) VALUES (700, 'Legacy institution', 5)");
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO AspNetUsers (Id, InstitutionId, UserName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount) VALUES ('legacy-user', 700, 'legacy-user', 0, 0, 0, 0, 0)");
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO AspNetUserRoles (UserId, RoleId) SELECT 'legacy-user', Id FROM AspNetRoles WHERE NormalizedName = 'STUDENT'");

            await migrator.MigrateAsync();

            var existingUser = await database.Users.FindByIdAsync("legacy-user");
            Assert.IsNotNull(existingUser);
            Assert.AreEqual(700, existingUser.InstitutionId);
            Assert.IsNull(existingUser.DisplayName);
            Assert.IsTrue(await database.Users.IsInRoleAsync(existingUser, ApplicationRoles.Student));
            Assert.IsFalse(context.Database.HasPendingModelChanges());
        }

        [TestMethod]
        public async Task Migration_UpdatesSheridanDomainAndPreservesExistingAccount()
        {
            await using var database = await TestDatabase.OpenAsync();
            var context = database.Context;
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261209155240_AddDefaultCourseChat");
            const string oldDomain = "sheridaninstitute.ca";
            const string correctedDomain = "shernet.sheridancollege.ca";
            Assert.AreEqual(oldDomain, await context.InstitutionEmailDomains.Where(domain => domain.Id == 2)
                .Select(domain => domain.Domain).SingleAsync());
            var existingEmail = $"existing@{oldDomain}";
            Assert.IsTrue((await database.Registration.RegisterAsync(Request(existingEmail, 1))).Succeeded);
            var existingId = (await database.Users.FindByEmailAsync(existingEmail))!.Id;

            await migrator.MigrateAsync();

            var corrected = await context.InstitutionEmailDomains.AsNoTracking().SingleAsync(domain => domain.Id == 2);
            Assert.AreEqual(1, corrected.InstitutionId);
            Assert.AreEqual(correctedDomain, corrected.Domain);
            context.ChangeTracker.Clear();
            var existing = await database.Users.FindByEmailAsync(existingEmail);
            Assert.IsNotNull(existing);
            Assert.AreEqual(existingId, existing.Id);
            Assert.IsTrue(await database.Users.IsInRoleAsync(existing, ApplicationRoles.Student));
            Assert.IsTrue((await database.Registration.RegisterAsync(Request($"new@{correctedDomain}", 1))).Succeeded);
            var rejected = await database.Registration.RegisterAsync(Request($"new@{oldDomain}", 1));
            Assert.AreEqual("UnapprovedDomain", rejected.Errors.Single().Code);
            Assert.IsFalse(context.Database.HasPendingModelChanges());
        }

        [TestMethod]
        public async Task Register_ApprovedDomain_PersistsDisplayNameAndStudentRole()
        {
            await using var database = await TestDatabase.OpenAsync();
            await database.Context.Database.MigrateAsync();
            var institution = await AddInstitutionAsync(database.Context, "Approved institution", "approved.example");

            var result = await database.Registration.RegisterAsync(Request("learner@APPROVED.example", institution.Id));

            Assert.IsTrue(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));
            database.Context.ChangeTracker.Clear();
            var user = await database.Users.FindByEmailAsync("learner@approved.example");
            Assert.IsNotNull(user);
            Assert.AreEqual("Test Learner", user.DisplayName);
            Assert.AreEqual(institution.Id, user.InstitutionId);
            Assert.IsTrue(await database.Users.IsInRoleAsync(user, ApplicationRoles.Student));
            Assert.IsFalse(await database.Users.IsInRoleAsync(user, ApplicationRoles.Admin));
        }

        [TestMethod]
        public async Task Register_UnknownDeletedAndWrongInstitutionDomains_AreRejected()
        {
            await using var database = await TestDatabase.OpenAsync();
            var context = database.Context;
            await context.Database.MigrateAsync();
            var institution = await AddInstitutionAsync(context, "Approved institution", "approved.example");
            var other = await AddInstitutionAsync(context, "Other institution", "other.example");
            var deleted = new InstitutionEmailDomain { InstitutionId = institution.Id, Domain = "deleted.example" };
            context.InstitutionEmailDomains.Add(deleted);
            await context.SaveChangesAsync();
            context.InstitutionEmailDomains.Remove(deleted);
            await context.SaveChangesAsync();

            foreach (var request in new[]
            {
                Request("learner@unknown.example", institution.Id),
                Request("learner@deleted.example", institution.Id),
                Request("learner@approved.example", other.Id)
            })
            {
                var result = await database.Registration.RegisterAsync(request);
                Assert.AreEqual("UnapprovedDomain", result.Errors.Single().Code, request.Email);
                Assert.IsNull(await database.Users.FindByEmailAsync(request.Email));
            }
        }

        [TestMethod]
        public async Task Register_DuplicateEmail_RejectsDifferentCasing()
        {
            await using var database = await TestDatabase.OpenAsync();
            await database.Context.Database.MigrateAsync();
            var institution = await AddInstitutionAsync(database.Context, "Approved institution", "approved.example");
            Assert.IsTrue((await database.Registration.RegisterAsync(Request("learner@approved.example", institution.Id))).Succeeded);

            var result = await database.Registration.RegisterAsync(Request("LEARNER@APPROVED.example", institution.Id));

            Assert.IsFalse(result.Succeeded);
            Assert.IsTrue(result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)));
            Assert.AreEqual(1, await database.Context.Users.CountAsync(user => user.InstitutionId == institution.Id));
        }

        private static RegisterRequest Request(string email, int institutionId) => new()
        {
            Email = email,
            InstitutionId = institutionId,
            DisplayName = " Test Learner ",
            Password = "Disposable-test!8"
        };

        private static async Task<Institution> AddInstitutionAsync(AppDbContext context, string name, string domain)
        {
            var institution = new Institution { Name = name };
            context.InstitutionEmailDomains.Add(new InstitutionEmailDomain { Institution = institution, Domain = domain });
            await context.SaveChangesAsync();
            return institution;
        }

        private sealed class TestDatabase : IAsyncDisposable
        {
            private readonly SqliteConnection _connection;
            private readonly ServiceProvider _provider;
            private readonly AsyncServiceScope _scope;

            private TestDatabase(SqliteConnection connection, ServiceProvider provider)
            {
                _connection = connection;
                _provider = provider;
                _scope = provider.CreateAsyncScope();
            }

            public AppDbContext Context => _scope.ServiceProvider.GetRequiredService<AppDbContext>();
            public UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            public RegistrationService Registration => _scope.ServiceProvider.GetRequiredService<RegistrationService>();

            public static async Task<TestDatabase> OpenAsync()
            {
                var connection = new SqliteConnection("Data Source=:memory:");
                await connection.OpenAsync();
                var services = new ServiceCollection();
                services.AddLogging();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
                services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
                    .AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDbContext>();
                services.AddScoped<RegistrationService>();
                return new TestDatabase(connection, services.BuildServiceProvider());
            }

            public async ValueTask DisposeAsync()
            {
                await _scope.DisposeAsync();
                await _provider.DisposeAsync();
                await _connection.DisposeAsync();
            }
        }
    }
}
