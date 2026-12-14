using System.Collections.Concurrent;
using System.Threading;

namespace Blazor_RightBar.Session
{
    public sealed class BrowserAccountStore : IDisposable
    {
        private sealed record Entry(string Jid, string Password, DateTime ExpiresUtc);

        private const int DefaultMinutes = 480;

        private readonly ConcurrentDictionary<string, Entry> _items = new();
        private readonly Timer _sweeper;

        public BrowserAccountStore()
        {
            _sweeper = new Timer(_ => Sweep(), null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        }
        public event Action<string>? Changed;
        public static TimeSpan Lifetime
        {
            get
            {
                var raw = UserSession.Config["WebKitX:LifeTime"];
                return int.TryParse(raw, out var minutes) && minutes > 0
                    ? TimeSpan.FromMinutes(minutes)
                    : TimeSpan.FromMinutes(DefaultMinutes);
            }
        }
        public (string Jid, string Password)? Get(string browserId)
        {
            if (!_items.TryGetValue(browserId, out var e)) return null;
            if (e.ExpiresUtc <= DateTime.UtcNow)
            {
                Expire(browserId);
                return null;
            }
            return (e.Jid, e.Password);
        }
        public void Set(string browserId, string jid, string password, bool renew = true)
        {
            _items.TryGetValue(browserId, out var old);

            var sameLive = old is not null
                           && old.ExpiresUtc > DateTime.UtcNow
                           && string.Equals(old.Jid, jid, StringComparison.OrdinalIgnoreCase);

            var expires = sameLive && !renew ? old!.ExpiresUtc : DateTime.UtcNow + Lifetime;
            _items[browserId] = new Entry(jid, password, expires);

            if (!sameLive) RaiseChanged(browserId);
        }

        public void Clear(string browserId)
        {
            if (_items.TryRemove(browserId, out _))
                RaiseChanged(browserId);
        }

        private void Expire(string browserId)
        {
            if (_items.TryRemove(browserId, out _))
                RaiseChanged(browserId);
        }

        private void Sweep()
        {
            var now = DateTime.UtcNow;
            foreach (var kv in _items)
                if (kv.Value.ExpiresUtc <= now)
                    Expire(kv.Key);
        }

        private void RaiseChanged(string browserId)
        {
            try { Changed?.Invoke(browserId); }
            catch (Exception ex) { Console.WriteLine(ex); }
        }

        public void Dispose() => _sweeper.Dispose();
    }
}
