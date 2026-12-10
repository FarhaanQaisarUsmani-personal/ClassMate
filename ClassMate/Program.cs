using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddScoped<DashboardService>();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.Name = "__Host-ClassMate.Mvc.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
            });
            builder.Services.AddHttpClient<ICatalogApiService, CatalogApiService>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]!);
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                // Pooled handlers must never retain one student's authentication cookies for another.
                UseCookies = false,
                AllowAutoRedirect = false
            });
            builder.Services.AddHttpClient<RegistrationApiService>(client =>
            {
                if (!Uri.TryCreate(builder.Configuration["ApiSettings:BaseUrl"], UriKind.Absolute, out var address)
                    || address.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Registration requires an HTTPS API base URL.");
                }
                client.BaseAddress = address;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                UseCookies = false,
                AllowAutoRedirect = false
            });
            builder.Services.AddHttpClient<AccountApiService>(client =>
            {
                if (!Uri.TryCreate(builder.Configuration["ApiSettings:BaseUrl"], UriKind.Absolute, out var address)
                    || address.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Account requests require an HTTPS API base URL.");
                }
                client.BaseAddress = address;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                UseCookies = false,
                AllowAutoRedirect = false
            }).RedactLoggedHeaders(["Cookie", "Set-Cookie", "X-CSRF-TOKEN"]);
            builder.Services.AddHttpClient<CoursesApiService>(client =>
            {
                if (!Uri.TryCreate(builder.Configuration["ApiSettings:BaseUrl"], UriKind.Absolute, out var address)
                    || address.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Courses require an HTTPS API base URL.");
                }
                client.BaseAddress = address;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                UseCookies = false,
                AllowAutoRedirect = false
            }).RedactLoggedHeaders(["Cookie", "Set-Cookie", "X-CSRF-TOKEN"]);
            builder.Services.AddHttpClient<ChatApiService>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]!);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false })
            .RedactLoggedHeaders(["Cookie", "Set-Cookie", "X-CSRF-TOKEN"]);

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseSession();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
