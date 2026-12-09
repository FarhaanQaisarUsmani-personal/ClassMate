using System.Net;
using ClassMate.Models;

namespace ClassMate.Services
{
    public class AccountApiService
    {
        private const string SessionCookieName = "__Host-ClassMate.Api";
        private readonly HttpClient _httpClient;

        public AccountApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string?> LoginAsync(LoginForm form, CancellationToken ct)
        {
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, sessionCookie: null, ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
            {
                Content = JsonContent.Create(new { form.Email, form.Password })
            };
            antiforgery.Apply(request);
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return ApiAntiforgery.ReadCookie(response, SessionCookieName);
        }

        public async Task<AccountProfile> GetProfileAsync(string sessionCookie, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/profile/me");
            request.Headers.Add("Cookie", sessionCookie);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<AccountProfile>(ct)
                ?? throw new HttpRequestException("The API did not return a profile.");
        }

        public Task UpdateProfileAsync(string sessionCookie, ProfileForm form, CancellationToken ct) =>
            SendProtectedAsync(HttpMethod.Put, "api/profile/me", sessionCookie, JsonContent.Create(new { form.DisplayName }), ct);

        public Task LogoutAsync(string sessionCookie, CancellationToken ct) =>
            SendProtectedAsync(HttpMethod.Post, "api/auth/logout", sessionCookie, null, ct);

        public async Task<bool> CanManageUsersAsync(string sessionCookie, CancellationToken ct)
        {
            using var response = await RequestAdminUsersAsync(sessionCookie, ct);
            return response.IsSuccessStatusCode;
        }

        public async Task<IReadOnlyList<AdminUserRow>> ListUsersAsync(string sessionCookie, CancellationToken ct)
        {
            using var response = await RequestAdminUsersAsync(sessionCookie, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<AdminUserRow>>(ct)
                ?? throw new HttpRequestException("The API did not return a user list.");
        }

        public Task DisableUserAsync(string sessionCookie, string id, CancellationToken ct) =>
            SendProtectedAsync(HttpMethod.Post, $"api/admin/users/{Uri.EscapeDataString(id)}/disable", sessionCookie, null, ct);

        private async Task<HttpResponseMessage> RequestAdminUsersAsync(string sessionCookie, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/users");
            request.Headers.Add("Cookie", sessionCookie);
            return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }

        private async Task SendProtectedAsync(HttpMethod method, string path, string sessionCookie, HttpContent? content,
            CancellationToken ct)
        {
            using var request = new HttpRequestMessage(method, path) { Content = content };
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, sessionCookie, ct);
            antiforgery.Apply(request, sessionCookie);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }
    }
}
