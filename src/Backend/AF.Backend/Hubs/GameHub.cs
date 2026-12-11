using System;
using System.Security.Claims;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AF.Backend.Hubs
{
    [Authorize]
    public class GameHub : Hub
    {
        private readonly OnlinePlayerTracker _tracker;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeProvider _timeProvider;

        public GameHub(
            OnlinePlayerTracker tracker,
            IServiceScopeFactory scopeFactory,
            TimeProvider timeProvider)
        {
            _tracker = tracker;
            _scopeFactory = scopeFactory;
            _timeProvider = timeProvider;
        }

        public override async Task OnConnectedAsync()
        {
            var playerId = GetPlayerId();
            if (playerId != Guid.Empty)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup(playerId));

                string username = Context.User?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
                string displayName = username;
                using (var scope = _scopeFactory.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<AFDbContext>();
                    var info = await db.Players
                        .AsNoTracking()
                        .Where(p => p.Id == playerId)
                        .Select(p => new { p.Username, p.DisplayName })
                        .FirstOrDefaultAsync();
                    if (info != null)
                    {
                        username = info.Username;
                        displayName = info.DisplayName;
                    }
                }

                _tracker.RegisterSignalRConnection(
                    playerId,
                    Context.ConnectionId,
                    username,
                    displayName,
                    DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime));
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var playerId = GetPlayerId();
            if (playerId != Guid.Empty)
            {
                _tracker.UnregisterSignalRConnection(
                    playerId,
                    Context.ConnectionId,
                    DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime));
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinLobbyGroup(string lobbyId)
        {
            if (!string.IsNullOrWhiteSpace(lobbyId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, LobbyGroup(lobbyId));
            }
        }

        public async Task LeaveLobbyGroup(string lobbyId)
        {
            if (!string.IsNullOrWhiteSpace(lobbyId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, LobbyGroup(lobbyId));
            }
        }

        public static string PlayerGroup(Guid playerId) => $"player:{playerId}";
        public static string LobbyGroup(string lobbyId) => $"lobby:{lobbyId}";
        public static string LobbyGroup(Guid lobbyId) => $"lobby:{lobbyId}";

        private Guid GetPlayerId()
        {
            var sub = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Context.User?.FindFirstValue("sub");
            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }
}
