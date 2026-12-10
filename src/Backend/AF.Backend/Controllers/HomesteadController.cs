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
    [Route("api/homestead")]
    [Authorize]
    public class HomesteadController : ControllerBase
    {
        private readonly HomesteadService _service;

        public HomesteadController(HomesteadService service)
        {
            _service = service;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMine(CancellationToken ct)
        {
            var playerId = User.GetPlayerId();
            var result = await _service.GetHomesteadAsync(playerId, playerId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPut("me/settings")]
        public async Task<IActionResult> UpdateSettings([FromBody] HomesteadSettingsRequest req, CancellationToken ct)
        {
            var result = await _service.UpdateSettingsAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/structures/place")]
        public async Task<IActionResult> PlaceStructure([FromBody] PlaceStructureRequest req, CancellationToken ct)
        {
            var result = await _service.PlaceStructureAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPut("me/structures/{structureId:guid}/move")]
        public async Task<IActionResult> MoveStructure(Guid structureId, [FromBody] MoveStructureRequest req, CancellationToken ct)
        {
            var result = await _service.MoveStructureAsync(User.GetPlayerId(), structureId, req, ct);
            return result.ToActionResult(Request);
        }

        [HttpDelete("me/structures/{structureId:guid}")]
        public async Task<IActionResult> DemolishStructure(Guid structureId, CancellationToken ct)
        {
            var result = await _service.DemolishStructureAsync(User.GetPlayerId(), structureId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/plant")]
        public async Task<IActionResult> Plant([FromBody] PlantCropRequest req, CancellationToken ct)
        {
            var result = await _service.PlantAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/water")]
        public async Task<IActionResult> Water([FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.WaterAsync(User.GetPlayerId(), req?.PlotIndex ?? -1, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/harvest")]
        public async Task<IActionResult> Harvest([FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.HarvestAsync(User.GetPlayerId(), req?.PlotIndex ?? -1, ct);
            return result.ToActionResult(Request);
        }

        [HttpGet("{ownerPlayerId:guid}")]
        public async Task<IActionResult> GetByOwner(Guid ownerPlayerId, CancellationToken ct)
        {
            var result = await _service.GetHomesteadAsync(ownerPlayerId, User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{ownerPlayerId:guid}/help-water")]
        public async Task<IActionResult> HelpWater(Guid ownerPlayerId, [FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.HelpWaterAsync(User.GetPlayerId(), ownerPlayerId, req?.PlotIndex ?? -1, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{ownerPlayerId:guid}/steal")]
        public async Task<IActionResult> Steal(Guid ownerPlayerId, [FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.StealAsync(User.GetPlayerId(), ownerPlayerId, req?.PlotIndex ?? -1, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/fertilize")]
        public async Task<IActionResult> Fertilize([FromBody] FertilizePlotRequest req, CancellationToken ct)
        {
            var result = await _service.FertilizeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/sell")]
        public async Task<IActionResult> Sell([FromBody] FarmSellRequest req, CancellationToken ct)
        {
            var result = await _service.SellItemAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/shop/buy")]
        public async Task<IActionResult> BuyShopItem([FromBody] FarmShopBuyRequest req, CancellationToken ct)
        {
            var result = await _service.BuyShopItemAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/orders/complete")]
        public async Task<IActionResult> CompleteOrder([FromBody] CompleteOrderRequest req, CancellationToken ct)
        {
            var result = await _service.CompleteOrderAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/sleep")]
        public async Task<IActionResult> SleepDay(CancellationToken ct)
        {
            var result = await _service.SleepDayAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/skins/unlock")]
        public async Task<IActionResult> UnlockSkin([FromBody] UnlockSkinRequest req, CancellationToken ct)
        {
            var result = await _service.UnlockSkinAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("me/skins/equip")]
        public async Task<IActionResult> EquipSkin([FromBody] EquipSkinRequest req, CancellationToken ct)
        {
            var result = await _service.EquipSkinAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }
    }
}
