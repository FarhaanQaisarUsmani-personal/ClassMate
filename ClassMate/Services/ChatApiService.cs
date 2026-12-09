using System.Net;
using ClassMate.Models;

namespace ClassMate.Services
{
    public class ChatApiService
    {
        private readonly HttpClient _httpClient;

        public ChatApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<CourseConversation>> GetChatsAsync(string session, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/conversations");
            request.Headers.Add("Cookie", session);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<CourseConversation>>(ct) ?? new List<CourseConversation>();
        }

        public async Task<CourseConversation?> GetChatAsync(string session, int id, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/conversations/{id}");
            request.Headers.Add("Cookie", session);
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<CourseConversation>(ct);
        }

        public async Task<string?> SendMessageAsync(string session, int id, string body, CancellationToken ct)
        {
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, session, ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"api/conversations/{id}/messages");
            request.Content = JsonContent.Create(new { body });
            antiforgery.Apply(request, session);
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                return "Messages must be between 1 and 4000 characters.";
            }
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            {
                return "You can't send messages to this chat.";
            }
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return "This chat is archived and read-only.";
            }
            response.EnsureSuccessStatusCode();
            return null;
        }

        public async Task<List<CourseConversation>> GetAllChatsAsync(string session, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/conversations");
            request.Headers.Add("Cookie", session);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<CourseConversation>>(ct) ?? new List<CourseConversation>();
        }

        public async Task ArchiveChatAsync(string session, int id, CancellationToken ct)
        {
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, session, ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"api/admin/conversations/{id}/archive");
            antiforgery.Apply(request, session);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }
    }
}
