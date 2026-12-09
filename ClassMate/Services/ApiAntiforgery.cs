using Microsoft.Net.Http.Headers;

namespace ClassMate.Services
{
    internal sealed record ApiAntiforgery(string Cookie, string Token)
    {
        private const string CookieName = "__Host-ClassMate.Api.Antiforgery";
        private const string TokenHeader = "X-CSRF-TOKEN";

        public static async Task<ApiAntiforgery> GetAsync(HttpClient client, string? sessionCookie, CancellationToken ct)
        {
            var path = sessionCookie is null ? "api/auth/registration-antiforgery" : "api/antiforgery";
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (sessionCookie is not null)
            {
                request.Headers.Add("Cookie", sessionCookie);
            }

            using var response = await client.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var tokens = await response.Content.ReadFromJsonAsync<Tokens>(ct);
            if (tokens is null || tokens.HeaderName != TokenHeader || string.IsNullOrWhiteSpace(tokens.RequestToken))
            {
                throw new HttpRequestException("The API did not issue a valid antiforgery token.");
            }
            return new ApiAntiforgery(ReadCookie(response, CookieName), tokens.RequestToken);
        }

        public void Apply(HttpRequestMessage request, string? sessionCookie = null)
        {
            request.Headers.Add("Cookie", sessionCookie is null ? Cookie : $"{sessionCookie}; {Cookie}");
            request.Headers.Add(TokenHeader, Token);
        }

        internal static string ReadCookie(HttpResponseMessage response, string name)
        {
            if (response.Headers.TryGetValues("Set-Cookie", out var headers))
            {
                var matches = SetCookieHeaderValue.ParseList(headers.ToList())
                    .Where(entry => entry.Name.Value == name).ToArray();
                if (matches.Length == 1 && matches[0].Value.HasValue && matches[0].Secure
                    && matches[0].HttpOnly && matches[0].Path.Value == "/")
                {
                    return $"{name}={matches[0].Value}";
                }
            }
            throw new HttpRequestException("The API did not issue the expected secure cookie.");
        }

        private record Tokens(string RequestToken, string HeaderName);
    }
}
