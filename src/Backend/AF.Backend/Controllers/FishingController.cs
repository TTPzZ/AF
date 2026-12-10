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
    [Route("api/fishing")]
    public class FishingController : ControllerBase
    {
        private readonly FishingService _service;

        public FishingController(FishingService service)
        {
            _service = service;
        }

        [HttpPost("catch")]
        public async Task<IActionResult> CatchV2([FromBody] FishingCatchV2Request req, CancellationToken ct)
        {
            var result = await _service.CatchV2Async(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("rod/craft")]
        public async Task<IActionResult> CraftRod([FromBody] FishingRodActionRequest req, CancellationToken ct)
        {
            var result = await _service.CraftRodAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("rod/equip")]
        public async Task<IActionResult> EquipRod([FromBody] FishingRodActionRequest req, CancellationToken ct)
        {
            var result = await _service.EquipRodAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("bait/equip")]
        public async Task<IActionResult> EquipBait([FromBody] FishingBaitEquipRequest req, CancellationToken ct)
        {
            var result = await _service.EquipBaitAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("rank-up")]
        public async Task<IActionResult> RankUp(CancellationToken ct)
        {
            var result = await _service.RankUpAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("almanac/claim")]
        public async Task<IActionResult> ClaimAlmanacMilestone([FromBody] FishingAlmanacClaimRequest req, CancellationToken ct)
        {
            var result = await _service.ClaimAlmanacMilestoneAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("aquarium/toggle")]
        public async Task<IActionResult> ToggleAquarium([FromBody] FishingAquariumToggleRequest req, CancellationToken ct)
        {
            var result = await _service.ToggleAquariumAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("aquarium/collect")]
        public async Task<IActionResult> CollectAquariumReward(CancellationToken ct)
        {
            var result = await _service.CollectAquariumRewardAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("sell")]
        public async Task<IActionResult> SellCaughtFish([FromBody] FishingSellFishRequest req, CancellationToken ct)
        {
            var result = await _service.SellCaughtFishAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }
    }
}
