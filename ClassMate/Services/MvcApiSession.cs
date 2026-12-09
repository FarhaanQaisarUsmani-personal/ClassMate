namespace ClassMate.Services
{
    internal static class MvcApiSession
    {
        private const string CookieKey = "ClassMate.Api.Session";

        public static async Task<string?> ReadAsync(ISession session, CancellationToken ct)
        {
            await session.LoadAsync(ct);
            return session.GetString(CookieKey);
        }

        public static void Store(ISession session, string cookie) => session.SetString(CookieKey, cookie);
    }
}
