using System;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Services;
using AF.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AF.Backend.Controllers
{
    [ApiController]
    [Route("api/players")]
    [Authorize]
    public class PlayersController : ControllerBase
    {
        private readonly AuthAndPlayerService _service;

        public PlayersController(AuthAndPlayerService service)
        {
            _service = service;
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
    }
}
