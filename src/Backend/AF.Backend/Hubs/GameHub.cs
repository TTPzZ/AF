using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AF.Backend.Hubs
{
    [Authorize]
    public class GameHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var playerId = GetPlayerId();
            if (playerId != Guid.Empty)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup(playerId));
            }

            await base.OnConnectedAsync();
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
