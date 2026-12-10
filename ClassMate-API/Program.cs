using ClassMate_API.Data;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // MVC filter services provide anti-forgery validation for cookie-authenticated JSON requests.
            builder.Services.AddControllersWithViews(options =>
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
            builder.Services.AddProblemDetails();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(
                builder.Configuration.GetConnectionString("DefaultConnection")));
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // TODO (Farhaan): decide email confirmation policy and implement the email sender.
                options.SignIn.RequireConfirmedAccount = false;
            }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<ApiTicketStore>();
            builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
                .Configure<ApiTicketStore>((options, tickets) => options.SessionStore = tickets);
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "__Host-ClassMate.Api";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = DisabledAccount.ValidatePrincipalAsync;
                // API clients need status codes, rather than an HTML login redirect.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";
                options.Cookie.Name = "__Host-ClassMate.Api.Antiforgery";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
            });
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ApplicationRoles.Student, policy => policy.RequireAuthenticatedUser().RequireRole(ApplicationRoles.Student));
                options.AddPolicy(ApplicationRoles.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(ApplicationRoles.Admin));
            });

            //Allows admin bypass, comment out the above authorization policy first.
            //builder.Services.AddAuthorization(options =>
            //{
            //    options.AddPolicy(ApplicationRoles.Student,
            //        policy => policy.RequireAuthenticatedUser()
            //                        .RequireRole(ApplicationRoles.Student));

            //    options.AddPolicy(ApplicationRoles.Admin, policy =>
            //    {
            //        if (builder.Environment.IsDevelopment())
            //        {
            //            // Temporary local-development bypass:
            //            // any authenticated user can access admin endpoints.
            //            policy.RequireAuthenticatedUser();
            //        }
            //        else
            //        {
            //            policy.RequireAuthenticatedUser()
            //                  .RequireRole(ApplicationRoles.Admin);
            //        }
            //    });
            //});


            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IRequestUser, RequestUser>();
            builder.Services.AddScoped<IInstitutionService, InstitutionService>();
            builder.Services.AddScoped<RegistrationService>();
            builder.Services.AddScoped<ProfileService>();
            builder.Services.AddScoped<AdminUserService>();
            builder.Services.AddScoped<IEmailDomainService, EmailDomainService>();
            builder.Services.AddScoped<ISemesterService, SemesterService>();
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<IDeadlineService, DeadlineService>();
            builder.Services.AddScoped<ICatalogService, CatalogService>();
            builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
            // Artem (messaging): the chat service layer
            builder.Services.AddScoped<IConversationService, ConversationService>();

            var app = builder.Build();
            app.UseExceptionHandler();
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }
    }
}
