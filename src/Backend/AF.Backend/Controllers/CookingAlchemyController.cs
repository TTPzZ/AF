using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Hubs;
using AF.Backend.Services;
using AF.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AF.Backend.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/cooking")]
    public class CookingAlchemyController : ControllerBase
    {
        private readonly CookingAlchemyService _service;

        public CookingAlchemyController(CookingAlchemyService service)
        {
            _service = service;
        }

        [HttpPost("craft")]
        public async Task<IActionResult> Craft([FromBody] CookCraftV2Request req, CancellationToken ct)
        {
            var result = await _service.CraftV2Async(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("consume")]
        public async Task<IActionResult> Consume([FromBody] ConsumeConsumableRequest req, CancellationToken ct)
        {
            var result = await _service.ConsumeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("flask/upgrade")]
        public async Task<IActionResult> UpgradeFlask(CancellationToken ct)
        {
            var result = await _service.UpgradeFlaskAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("rank-up")]
        public async Task<IActionResult> RankUp(CancellationToken ct)
        {
            var result = await _service.RankUpAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("almanac/claim")]
        public async Task<IActionResult> ClaimAlmanac([FromBody] ClaimCulinaryAlmanacRequest req, CancellationToken ct)
        {
            var result = await _service.ClaimAlmanacMilestoneAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }
    }
}
