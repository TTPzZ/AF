using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Backend.Services;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace AF.Backend.Controllers
{
    [ApiController]
    [Route("api/players")]
    [Authorize]
    public class PlayersController : ControllerBase
    {
        private readonly AuthAndPlayerService _service;
        private readonly IHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly OnlinePlayerTracker _onlineTracker;
        private readonly AFDbContext _db;
        private readonly TimeProvider _timeProvider;

        public PlayersController(
            AuthAndPlayerService service,
            IHostEnvironment env,
            IConfiguration config,
            OnlinePlayerTracker onlineTracker,
            AFDbContext db,
            TimeProvider timeProvider)
        {
            _service = service;
            _env = env;
            _config = config;
            _onlineTracker = onlineTracker;
            _db = db;
            _timeProvider = timeProvider;
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me(CancellationToken ct)
        {
            var result = await _service.GetProfileAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpGet("online")]
        public async Task<IActionResult> Online(CancellationToken ct)
        {
            var callerId = User.GetPlayerId();
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            var callerInfo = await _db.Players
                .AsNoTracking()
                .Where(p => p.Id == callerId)
                .Select(p => new { p.Username, p.DisplayName })
                .FirstOrDefaultAsync(ct);

            if (callerInfo != null)
            {
                _onlineTracker.TouchPlayer(callerId, callerInfo.Username, callerInfo.DisplayName, now);
            }

            var snapshot = _onlineTracker.GetSnapshot(now, TimeSpan.FromMinutes(15));
            var trackedIds = snapshot.Select(s => s.PlayerId).ToList();
            var validIds = await _db.Players
                .AsNoTracking()
                .Where(p => trackedIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync(ct);
            var validSet = new HashSet<Guid>(validIds);

            var openLobbies = await _db.Lobbies
                .AsNoTracking()
                .Include(l => l.Members)
                .Where(l => l.Status != LobbyStatus.Closed)
                .OrderByDescending(l => l.CreatedAtUtc)
                .ToListAsync(ct);

            var lobbyByPlayer = new Dictionary<Guid, (Guid LobbyId, string Name)>();
            foreach (var l in openLobbies)
            {
                foreach (var m in l.Members)
                {
                    if (!lobbyByPlayer.ContainsKey(m.PlayerId))
                    {
                        lobbyByPlayer[m.PlayerId] = (l.Id, l.Name);
                    }
                }
            }

            var result = new List<OnlinePlayerDto>();
            foreach (var entry in snapshot)
            {
                if (!validSet.Contains(entry.PlayerId)) continue;
                lobbyByPlayer.TryGetValue(entry.PlayerId, out var lob);
                result.Add(new OnlinePlayerDto
                {
                    PlayerId = entry.PlayerId,
                    Username = entry.Username,
                    DisplayName = entry.DisplayName,
                    IsOnline = entry.IsOnline,
                    ActiveLobbyId = lob.LobbyId != Guid.Empty ? lob.LobbyId : (Guid?)null,
                    ActiveLobbyName = lob.Name ?? string.Empty,
                    LastSeenUtc = entry.LastSeenUtc
                });
            }

            return Ok(result);
        }

        [HttpPost("me/gather")]
        public async Task<IActionResult> Gather([FromBody] GatherRequest req, CancellationToken ct)
        {
            var result = await _service.GatherAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/cook")]
        public async Task<IActionResult> Cook([FromBody] CookRequest req, CancellationToken ct)
        {
            var result = await _service.CookAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/forge")]
        public async Task<IActionResult> Forge([FromBody] ForgeRequest req, CancellationToken ct)
        {
            var result = await _service.ForgeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/fish")]
        public async Task<IActionResult> Fish([FromBody] FishCatchRequest req, CancellationToken ct)
        {
            var result = await _service.FishAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/equipment/{equipmentInstanceId:guid}/equip")]
        public async Task<IActionResult> Equip(
            Guid equipmentInstanceId,
            [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] EquipRequest req,
            CancellationToken ct)
        {
            var result = await _service.EquipAsync(User.GetPlayerId(), equipmentInstanceId, req?.TargetSlot, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/death-penalty")]
        public async Task<IActionResult> DeathPenalty([FromBody] DeathPenaltyRequest req, CancellationToken ct)
        {
            var result = await _service.ApplyDeathPenaltyAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/dev/grant-kit")]
        public async Task<IActionResult> GrantDevTestKit([FromBody] DevTestKitRequest req, CancellationToken ct)
        {
            bool devEnabled = _env.IsDevelopment() ||
                              string.Equals(_config["AF_ENABLE_DEV_ADMIN"], "true", StringComparison.OrdinalIgnoreCase);
            if (!devEnabled)
            {
                return ServiceResult<PlayerProfileDto>.Fail(
                    StatusCodes.Status403Forbidden,
                    "DEV_ONLY_FORBIDDEN",
                    "Admin test kit is disabled in Production.").ToActionResult(Request);
            }

            if (req == null || !Enum.IsDefined(typeof(DevTestKitType), req.Kit))
            {
                return ServiceResult<PlayerProfileDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "INVALID_REQUEST",
                    "Valid DevTestKitType is required.").ToActionResult(Request);
            }

            var result = await _service.GrantDevTestKitAsync(User.GetPlayerId(), req.Kit, ct);
            return result.ToActionResult(Request);
        }
    }
}
