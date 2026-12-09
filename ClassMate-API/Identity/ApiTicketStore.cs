using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace ClassMate_API.Identity
{
    internal sealed class ApiTicketStore(IMemoryCache cache) : ITicketStore
    {
        public Task<string> StoreAsync(AuthenticationTicket ticket)
        {
            var key = $"classmate-api-ticket:{Guid.NewGuid():N}";
            cache.Set(key, new TicketEntry(ticket), new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(30)
            });
            return Task.FromResult(key);
        }

        public Task RenewAsync(string key, AuthenticationTicket ticket)
        {
            if (cache.TryGetValue<TicketEntry>(key, out var entry) && entry is not null)
            {
                // A concurrent renewal cannot put a removed ticket back into the cache.
                Volatile.Write(ref entry.Ticket, ticket);
            }
            return Task.CompletedTask;
        }

        public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
            Task.FromResult(cache.TryGetValue<TicketEntry>(key, out var entry) && entry is not null
                ? Volatile.Read(ref entry.Ticket)
                : null);

        public Task RemoveAsync(string key)
        {
            cache.Remove(key);
            return Task.CompletedTask;
        }

        private sealed class TicketEntry(AuthenticationTicket ticket)
        {
            public AuthenticationTicket Ticket = ticket;
        }
    }
}
