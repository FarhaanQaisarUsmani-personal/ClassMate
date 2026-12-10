using System.Net;
using System.Text.Json;
using ClassMate.Models;

namespace ClassMate.Services
{
    public class DashboardService
    {
        private readonly AccountApiService _accounts;
        private readonly CoursesApiService _courses;

        public DashboardService(AccountApiService accounts, CoursesApiService courses)
        {
            _accounts = accounts;
            _courses = courses;
        }

        public async Task<DashboardPage?> LoadAsync(string session, CancellationToken ct)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(6));
            var token = timeout.Token;

            var profile = await TryLoadAsync(() => _accounts.GetProfileAsync(session, token), ct);
            if (profile is null)
            {
                return null;
            }

            var semesters = TryLoadAsync(() => _courses.GetSemestersAsync(session, token), ct);
            var enrolled = LoadEnrollmentsAsync();
            var deadlines = LoadDeadlinesAsync();
            var conversations = TryLoadAsync(LoadConversationsAsync, ct);
            var admin = TryLoadAsync(async () => new AdminAccess(await _accounts.CanManageUsersAsync(session, token)), ct);
            await Task.WhenAll(enrolled, deadlines, conversations, admin);

            var chat = await conversations;
            return new DashboardPage(profile.DisplayName, await enrolled, await deadlines,
                chat?.Count, chat?.HasStudentAccess ?? true, (await admin)?.Allowed ?? false);

            async Task<ConversationSummary> LoadConversationsAsync()
            {
                try
                {
                    return new ConversationSummary((await _courses.GetChatsAsync(session, token)).Count, true);
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
                {
                    return new ConversationSummary(0, false);
                }
            }

            async Task<CourseDto[]?> LoadEnrollmentsAsync()
            {
                var terms = await semesters;
                if (terms is null)
                {
                    return null;
                }

                return await TryLoadAsync(async () =>
                {
                    try
                    {
                        var results = await Task.WhenAll(terms.Select(term => _courses.GetEnrolledAsync(session, term.Id, token)));
                        return results.SelectMany(result => result)
                            .OrderBy(course => course.Code).ThenBy(course => course.Id).ToArray();
                    }
                    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
                    {
                        return Array.Empty<CourseDto>();
                    }
                }, ct);
            }

            async Task<DashboardDeadline[]?> LoadDeadlinesAsync()
            {
                var terms = await semesters;
                if (terms is null)
                {
                    return null;
                }

                return await TryLoadAsync(async () =>
                {
                    var personal = Task.WhenAll(terms.Select(term =>
                        _courses.GetDeadlinesAsync(session, term.Id, courseScope: false, token)));
                    var enrolledCourses = await enrolled;
                    var courseIds = enrolledCourses?.Select(course => course.Id).ToHashSet() ?? [];
                    var course = Task.WhenAll((enrolledCourses ?? []).Select(course => course.SemesterId).Distinct()
                        .Select(semesterId => _courses.GetDeadlinesAsync(session, semesterId, courseScope: true, token)));
                    await Task.WhenAll(personal, course);
                    var now = DateTimeOffset.UtcNow;
                    return (await personal).SelectMany(result => result)
                        .Concat((await course).SelectMany(result => result)
                            .Where(deadline => deadline.CourseId is int id && courseIds.Contains(id)))
                        .Where(deadline => deadline.DueAtUtc >= now)
                        .OrderBy(deadline => deadline.DueAtUtc).ThenBy(deadline => deadline.Title).ToArray();
                }, ct);
            }
        }

        private sealed class ConversationSummary
        {
            public int Count { get; set; }
            public bool HasStudentAccess { get; set; }

            public ConversationSummary(int count, bool hasStudentAccess)
            {
                Count = count;
                HasStudentAccess = hasStudentAccess;
            }
        }
        private sealed class AdminAccess
        {
            public bool Allowed { get; set; }

            public AdminAccess(bool allowed)
            {
                Allowed = allowed;
            }
        }

        private static async Task<T?> TryLoadAsync<T>(Func<Task<T>> load, CancellationToken ct) where T : class
        {
            try
            {
                return await load();
            }
            catch (HttpRequestException ex) when (ex.StatusCode != HttpStatusCode.Unauthorized)
            {
                return null;
            }
            catch (Exception ex) when (ex is JsonException or FormatException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                return null;
            }
        }
    }
}
