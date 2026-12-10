using System.Net;
using ClassMate.Models;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Services
{
    public class CoursesApiService
    {
        private readonly HttpClient _httpClient;

        public CoursesApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public Task<InstitutionDto> GetInstitutionAsync(string session, CancellationToken ct) =>
            GetAsync<InstitutionDto>("api/catalog/institution", session, ct);

        public Task<List<SemesterDto>> GetSemestersAsync(string session, CancellationToken ct) =>
            GetAsync<List<SemesterDto>>("api/catalog/semesters", session, ct);

        public Task<List<InstitutionDto>> GetAdminInstitutionsAsync(string session, CancellationToken ct) =>
            GetAsync<List<InstitutionDto>>("api/institutions", session, ct);

        public Task<List<SemesterDto>> GetAdminSemestersAsync(string session, CancellationToken ct) =>
            GetAsync<List<SemesterDto>>("api/semesters", session, ct);

        public Task<List<CourseDto>> GetAdminCoursesAsync(string session, CancellationToken ct) =>
            GetAsync<List<CourseDto>>("api/courses", session, ct);

        public async Task<string?> ChangeCourseAsync(string session, int? id, AdminCourseForm? form, CancellationToken ct)
        {
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, session, ct);
            var method = form is null ? HttpMethod.Delete : id.HasValue ? HttpMethod.Put : HttpMethod.Post;
            using var request = new HttpRequestMessage(method, id.HasValue ? $"api/courses/{id}" : "api/courses");
            if (form is not null)
            {
                request.Content = JsonContent.Create(form);
            }
            antiforgery.Apply(request, session);
            using var response = await _httpClient.SendAsync(request, ct);
            switch (response.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                case HttpStatusCode.Conflict:
                    if (response.Content.Headers.ContentType?.MediaType == "text/plain")
                    {
                        return await response.Content.ReadAsStringAsync(ct);
                    }
                    return "The API rejected the course change. Check the form and try again.";
                case HttpStatusCode.NotFound:
                    return "This course no longer exists.";
                default:
                    response.EnsureSuccessStatusCode();
                    return null;
            }
        }

        public Task<List<CourseDto>> GetAvailableAsync(string session, int semesterId, CancellationToken ct) =>
            GetAsync<List<CourseDto>>($"api/catalog/courses?semesterId={semesterId}", session, ct);

        public Task<List<CourseDto>> GetEnrolledAsync(string session, int semesterId, CancellationToken ct) =>
            GetAsync<List<CourseDto>>($"api/enrollments?semesterId={semesterId}", session, ct);

        public Task<List<DashboardDeadline>> GetDeadlinesAsync(string session, int semesterId, bool courseScope, CancellationToken ct) =>
            GetAsync<List<DashboardDeadline>>(
                $"api/deadlines?semesterId={semesterId}&scope={(courseScope ? "course" : "personal")}", session, ct);

        public Task<List<CourseConversation>> GetChatsAsync(string session, CancellationToken ct) =>
            GetAsync<List<CourseConversation>>("api/conversations", session, ct);

        public async Task<bool> HasStudentAccessAsync(string session, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/conversations");
            request.Headers.Add("Cookie", session);
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            return response.IsSuccessStatusCode;
        }

        public Task<CourseConversation> GetChatAsync(string session, int conversationId, CancellationToken ct) =>
            GetAsync<CourseConversation>($"api/conversations/{conversationId}", session, ct);

        public async Task<string?> ChangeEnrollmentAsync(string session, int courseId, bool withdraw, CancellationToken ct)
        {
            var antiforgery = await ApiAntiforgery.GetAsync(_httpClient, session, ct);
            using var request = new HttpRequestMessage(withdraw ? HttpMethod.Delete : HttpMethod.Post, $"api/enrollments/{courseId}");
            antiforgery.Apply(request, session);
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return (await response.Content.ReadFromJsonAsync<ProblemDetails>(ct))?.Title ?? "Enrollment could not be changed.";
            }
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return withdraw ? "You are not enrolled in that course." : "That course is unavailable.";
            }
            response.EnsureSuccessStatusCode();
            return null;
        }

        private async Task<T> GetAsync<T>(string path, string session, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("Cookie", session);
            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new HttpRequestException("The API returned an empty response.");
        }
    }
}
