using System.Net;
using ClassMate.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace ClassMate.Services
{
    public record RegistrationInstitution(int Id, string Name);

    public class RegistrationApiService
    {
        private const string CookieName = "__Host-ClassMate.Api.Antiforgery";
        private const string TokenHeader = "X-CSRF-TOKEN";
        private readonly HttpClient _httpClient;

        public RegistrationApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IReadOnlyList<RegistrationInstitution>> GetInstitutionsAsync(CancellationToken ct)
        {
            return await _httpClient.GetFromJsonAsync<List<RegistrationInstitution>>(
                "api/institutions/registration-options", ct) ?? [];
        }

        public async Task<ValidationProblemDetails?> RegisterAsync(RegistrationForm form, CancellationToken ct)
        {
            using var bootstrap = await _httpClient.GetAsync("api/auth/registration-antiforgery", ct);
            bootstrap.EnsureSuccessStatusCode();
            var tokens = await bootstrap.Content.ReadFromJsonAsync<RegistrationTokens>(ct);
            if (tokens is null || tokens.HeaderName != TokenHeader || string.IsNullOrWhiteSpace(tokens.RequestToken)
                || !bootstrap.Headers.TryGetValues("Set-Cookie", out var headers))
            {
                throw new HttpRequestException("The registration API did not issue antiforgery credentials.");
            }

            var cookie = SetCookieHeaderValue.ParseList(headers.ToList())
                .SingleOrDefault(entry => entry.Name.Value == CookieName);
            if (cookie is null || !cookie.Value.HasValue)
            {
                throw new HttpRequestException("The registration API did not issue its antiforgery cookie.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/register")
            {
                Content = JsonContent.Create(new { form.DisplayName, form.Email, form.Password, form.InstitutionId })
            };
            request.Headers.Add("Cookie", $"{CookieName}={cookie.Value}");
            request.Headers.Add(TokenHeader, tokens.RequestToken);
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            {
                return await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct)
                    ?? throw new HttpRequestException("The API did not return registration validation details.");
            }

            response.EnsureSuccessStatusCode();
            if (response.StatusCode != HttpStatusCode.Created)
            {
                throw new HttpRequestException("The API did not confirm account creation.");
            }
            return null;
        }

        private record RegistrationTokens(string RequestToken, string HeaderName);
    }
}
