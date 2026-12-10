using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Backend.Hubs;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AF.Backend.Services
{
    public class LobbyService
    {
        private readonly AFDbContext _db;
        private readonly IHubContext<GameHub> _hub;
        private readonly TimeProvider _timeProvider;

        public LobbyService(AFDbContext db, IHubContext<GameHub> hub, TimeProvider timeProvider)
        {
            _db = db;
            _hub = hub;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<LobbyDto>> CreateLobbyAsync(Guid callerId, CreateLobbyRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Name) || req.MaxPlayers < 1 || req.MaxPlayers > 4 || req.Port < 0 || req.Port > 65535)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_LOBBY", "Lobby name is required, maxPlayers must be 1..4, and port must be 0..65535.");
            }

            var name = req.Name.Trim();
            var relayJoinCode = req.RelayJoinCode?.Trim() ?? string.Empty;
            var hostAddress = string.IsNullOrWhiteSpace(req.HostAddress) ? "127.0.0.1" : req.HostAddress.Trim();

            if (name.Length > 100 || relayJoinCode.Length > 64 || hostAddress.Length > 64)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_LOBBY", "Lobby name (<=100), relayJoinCode (<=64), or hostAddress (<=64) exceeds max length.");
            }

            var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == callerId, ct);
            if (player == null)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var lobby = new LobbyEntity
            {
                Id = Guid.NewGuid(),
                Name = name,
                HostPlayerId = callerId,
                RelayJoinCode = relayJoinCode,
                HostAddress = hostAddress,
                Port = req.Port > 0 ? req.Port : 7777,
                MaxPlayers = req.MaxPlayers,
                Status = LobbyStatus.Waiting,
                CreatedAtUtc = now
            };

            lobby.Members.Add(new LobbyMemberEntity
            {
                LobbyId = lobby.Id,
                PlayerId = callerId,
                DisplayName = player.DisplayName,
                JoinedAtUtc = now
            });

            _db.Lobbies.Add(lobby);
            await _db.SaveChangesAsync(ct);

            var dto = MapLobby(lobby);
            return ServiceResult<LobbyDto>.Created(dto);
        }

        public async Task<ServiceResult<List<LobbyDto>>> ListLobbiesAsync(CancellationToken ct)
        {
            var lobbies = await _db.Lobbies
                .Include(l => l.Members)
                .Where(l => l.Status != LobbyStatus.Closed)
                .OrderByDescending(l => l.CreatedAtUtc)
                .ToListAsync(ct);

            return ServiceResult<List<LobbyDto>>.Ok(lobbies.Select(MapLobby).ToList());
        }

        public async Task<ServiceResult<LobbyDto>> JoinLobbyAsync(Guid callerId, Guid lobbyId, CancellationToken ct)
        {
            var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == callerId, ct);
            if (player == null)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var lobby = await _db.Lobbies
                .FromSqlInterpolated($"SELECT * FROM \"Lobbies\" WHERE \"Id\" = {lobbyId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (lobby == null)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status404NotFound, "LOBBY_NOT_FOUND", "Lobby not found.");
            }

            if (lobby.Status == LobbyStatus.Closed)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status409Conflict, "LOBBY_CLOSED", "Lobby is closed.");
            }

            await _db.Entry(lobby).Collection(l => l.Members).LoadAsync(ct);

            if (lobby.Members.Any(m => m.PlayerId == callerId))
            {
                await tx.CommitAsync(ct);
                return ServiceResult<LobbyDto>.Ok(MapLobby(lobby));
            }

            if (lobby.Members.Count >= lobby.MaxPlayers)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status409Conflict, "LOBBY_FULL", "Lobby has reached maximum capacity.");
            }

            var member = new LobbyMemberEntity
            {
                LobbyId = lobby.Id,
                PlayerId = callerId,
                DisplayName = player.DisplayName,
                JoinedAtUtc = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime)
            };

            lobby.Members.Add(member);
            _db.LobbyMembers.Add(member);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = MapLobby(lobby);
            await BroadcastLobbyUpdateAsync(dto, ct);
            return ServiceResult<LobbyDto>.Ok(dto);
        }

        public async Task<ServiceResult<LobbyDto>> LeaveLobbyAsync(Guid callerId, Guid lobbyId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var lobby = await _db.Lobbies
                .FromSqlInterpolated($"SELECT * FROM \"Lobbies\" WHERE \"Id\" = {lobbyId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (lobby == null)
            {
                return ServiceResult<LobbyDto>.Fail(StatusCodes.Status404NotFound, "LOBBY_NOT_FOUND", "Lobby not found.");
            }

            await _db.Entry(lobby).Collection(l => l.Members).LoadAsync(ct);

            var member = lobby.Members.FirstOrDefault(m => m.PlayerId == callerId);
            if (member != null)
            {
                lobby.Members.Remove(member);
                _db.LobbyMembers.Remove(member);

                if (lobby.Members.Count == 0)
                {
                    lobby.Status = LobbyStatus.Closed;
                }
                else if (lobby.HostPlayerId == callerId)
                {
                    lobby.HostPlayerId = lobby.Members.OrderBy(m => m.JoinedAtUtc).First().PlayerId;
                }

                await _db.SaveChangesAsync(ct);
            }

            await tx.CommitAsync(ct);

            var dto = MapLobby(lobby);
            await BroadcastLobbyUpdateAsync(dto, ct);
            return ServiceResult<LobbyDto>.Ok(dto);
        }

        private async Task BroadcastLobbyUpdateAsync(LobbyDto dto, CancellationToken ct)
        {
            await _hub.Clients.Group(GameHub.LobbyGroup(dto.Id)).SendAsync("LobbyUpdated", dto, ct);
            foreach (var member in dto.Members)
            {
                await _hub.Clients.Group(GameHub.PlayerGroup(member.PlayerId)).SendAsync("LobbyUpdated", dto, ct);
            }
        }

        private static LobbyDto MapLobby(LobbyEntity lobby)
        {
            return new LobbyDto
            {
                Id = lobby.Id,
                Name = lobby.Name,
                HostPlayerId = lobby.HostPlayerId,
                RelayJoinCode = lobby.RelayJoinCode,
                HostAddress = lobby.HostAddress,
                Port = lobby.Port,
                MaxPlayers = lobby.MaxPlayers,
                Status = lobby.Status,
                CreatedAtUtc = DateTimeUtcHelper.EnsureUtc(lobby.CreatedAtUtc),
                Members = lobby.Members
                    .OrderBy(m => m.JoinedAtUtc)
                    .Select(m => new LobbyMemberDto
                    {
                        PlayerId = m.PlayerId,
                        DisplayName = m.DisplayName,
                        JoinedAtUtc = DateTimeUtcHelper.EnsureUtc(m.JoinedAtUtc)
                    })
                    .ToList()
            };
        }
    }
}
