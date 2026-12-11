using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace AF.Backend.Services
{
    public class OnlinePlayerRecord
    {
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public DateTime LastSeenUtc { get; set; }
        public HashSet<string> ConnectionIds { get; } = new HashSet<string>();
    }

    public class OnlinePlayerTracker
    {
        private readonly ConcurrentDictionary<Guid, OnlinePlayerRecord> _records = new();

        public void TouchPlayer(Guid playerId, string username, string displayName, DateTime utcNow)
        {
            if (playerId == Guid.Empty) return;
            var rec = _records.GetOrAdd(playerId, id => new OnlinePlayerRecord { PlayerId = id });
            lock (rec)
            {
                if (!string.IsNullOrWhiteSpace(username)) rec.Username = username;
                if (!string.IsNullOrWhiteSpace(displayName)) rec.DisplayName = displayName;
                if (utcNow > rec.LastSeenUtc) rec.LastSeenUtc = utcNow;
            }
        }

        public void RegisterSignalRConnection(Guid playerId, string connectionId, string username, string displayName, DateTime utcNow)
        {
            if (playerId == Guid.Empty || string.IsNullOrWhiteSpace(connectionId)) return;
            var rec = _records.GetOrAdd(playerId, id => new OnlinePlayerRecord { PlayerId = id });
            lock (rec)
            {
                if (!string.IsNullOrWhiteSpace(username)) rec.Username = username;
                if (!string.IsNullOrWhiteSpace(displayName)) rec.DisplayName = displayName;
                rec.ConnectionIds.Add(connectionId);
                if (utcNow > rec.LastSeenUtc) rec.LastSeenUtc = utcNow;
            }
        }

        public void UnregisterSignalRConnection(Guid playerId, string connectionId, DateTime utcNow)
        {
            if (playerId == Guid.Empty || string.IsNullOrWhiteSpace(connectionId)) return;
            if (_records.TryGetValue(playerId, out var rec))
            {
                lock (rec)
                {
                    rec.ConnectionIds.Remove(connectionId);
                    if (utcNow > rec.LastSeenUtc) rec.LastSeenUtc = utcNow;
                }
            }
        }

        public List<(Guid PlayerId, string Username, string DisplayName, bool IsOnline, DateTime LastSeenUtc)> GetSnapshot(
            DateTime utcNow,
            TimeSpan recentWindow)
        {
            var result = new List<(Guid, string, string, bool, DateTime)>();
            var cutoff = utcNow - recentWindow;
            var onlineHttpCutoff = utcNow - TimeSpan.FromMinutes(2);

            foreach (var kvp in _records)
            {
                var rec = kvp.Value;
                lock (rec)
                {
                    bool hasWs = rec.ConnectionIds.Count > 0;
                    if (!hasWs && rec.LastSeenUtc < cutoff)
                    {
                        continue;
                    }
                    bool isOnline = hasWs || rec.LastSeenUtc >= onlineHttpCutoff;
                    result.Add((rec.PlayerId, rec.Username, rec.DisplayName, isOnline, rec.LastSeenUtc));
                }
            }

            return result
                .OrderByDescending(x => x.Item4)
                .ThenBy(x => x.Item3, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
