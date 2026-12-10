using System;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Services;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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

        public PlayersController(AuthAndPlayerService service, IHostEnvironment env, IConfiguration config)
        {
            _service = service;
            _env = env;
            _config = config;
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me(CancellationToken ct)
        {
            var result = await _service.GetProfileAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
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
