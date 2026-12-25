using Microsoft.Extensions.Caching.Memory;
using System.Net;

namespace DomainComputer.Web.Services
{
    public class DomainCredentialStore(IMemoryCache cache)
    {
        private readonly IMemoryCache _cache = cache;

        public void Save(string sessionId, string domain, string username, string password)
        {
            var credential = new NetworkCredential(username, password, domain);

            _cache.Set(
                GetKey(sessionId),
                credential,
                new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(20)
                }
            );
        }

        public NetworkCredential? Get(string sessionId)
        {
            return _cache.Get<NetworkCredential>(GetKey(sessionId));
        }

        public void Remove(string sessionId)
        {
            _cache.Remove(GetKey(sessionId));
        }

        private static string GetKey(string sessionId)
        {
            return $"DomainCredential_{sessionId}";
        }
    }
}
