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
    [Route("api/smithing")]
    public class MiningBlacksmithController : ControllerBase
    {
        private readonly MiningBlacksmithService _service;

        public MiningBlacksmithController(MiningBlacksmithService service)
        {
            _service = service;
        }

        [HttpPost("mine/strike")]
        public async Task<IActionResult> MineStrikeV2([FromBody] MineStrikeV2Request req, CancellationToken ct)
        {
            var result = await _service.MineStrikeV2Async(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("pickaxe/craft")]
        public async Task<IActionResult> CraftPickaxe([FromBody] PickaxeCraftRequest req, CancellationToken ct)
        {
            var result = await _service.CraftPickaxeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("pickaxe/equip")]
        public async Task<IActionResult> EquipPickaxe([FromBody] PickaxeEquipRequest req, CancellationToken ct)
        {
            var result = await _service.EquipPickaxeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("mine/rank-up")]
        public async Task<IActionResult> MiningRankUp(CancellationToken ct)
        {
            var result = await _service.MiningRankUpAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("geode/crack")]
        public async Task<IActionResult> CrackGeode([FromBody] CrackGeodeRequest req, CancellationToken ct)
        {
            var result = await _service.CrackGeodeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("mineral-almanac/claim")]
        public async Task<IActionResult> ClaimMineralMilestone([FromBody] ClaimMineralMilestoneRequest req, CancellationToken ct)
        {
            var result = await _service.ClaimMineralMilestoneAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("forge")]
        public async Task<IActionResult> ForgeV2([FromBody] ForgeV2Request req, CancellationToken ct)
        {
            var result = await _service.ForgeV2Async(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("enhance")]
        public async Task<IActionResult> Enhance([FromBody] EnhanceEquipmentRequest req, CancellationToken ct)
        {
            var result = await _service.EnhanceEquipmentAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("blacksmith/rank-up")]
        public async Task<IActionResult> BlacksmithRankUp(CancellationToken ct)
        {
            var result = await _service.BlacksmithRankUpAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("gem/socket")]
        public async Task<IActionResult> SocketGem([FromBody] SocketGemRequest req, CancellationToken ct)
        {
            var result = await _service.SocketGemAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("repair")]
        public async Task<IActionResult> Repair([FromBody] RepairEquipmentRequest req, CancellationToken ct)
        {
            var result = await _service.RepairEquipmentAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("dismantle")]
        public async Task<IActionResult> Dismantle([FromBody] DismantleEquipmentRequest req, CancellationToken ct)
        {
            var result = await _service.DismantleEquipmentAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("charm/buy")]
        public async Task<IActionResult> BuyProtectionCharm([FromBody] BuyProtectionCharmRequest req, CancellationToken ct)
        {
            var result = await _service.BuyProtectionCharmAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("monster/drop")]
        public async Task<IActionResult> ClaimMonsterDrop([FromBody] MonsterDropRequest req, CancellationToken ct)
        {
            var result = await _service.ClaimMonsterDropAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }
    }
}
