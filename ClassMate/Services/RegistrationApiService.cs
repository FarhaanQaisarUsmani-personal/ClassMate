using System.Net;
using ClassMate.Models;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Services
{
    public record RegistrationInstitution(int Id, string Name);

    public class RegistrationApiService
    {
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
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, sessionCookie: null, ct);

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/register")
            {
                Content = JsonContent.Create(new { form.DisplayName, form.Email, form.Password, form.InstitutionId })
            };
            antiforgery.Apply(request);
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

    }
}
