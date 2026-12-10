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
            var result = await _service.GetHomesteadAsync(User.GetPlayerId(), ct);
            return result.ToActionResult();
        }

        [HttpPut("me/settings")]
        public async Task<IActionResult> UpdateSettings([FromBody] HomesteadSettingsRequest req, CancellationToken ct)
        {
            var result = await _service.UpdateSettingsAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult();
        }

        [HttpPost("me/plant")]
        public async Task<IActionResult> Plant([FromBody] PlantCropRequest req, CancellationToken ct)
        {
            var result = await _service.PlantAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult();
        }

        [HttpPost("me/water")]
        public async Task<IActionResult> Water([FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.WaterAsync(User.GetPlayerId(), req?.PlotIndex ?? -1, ct);
            return result.ToActionResult();
        }

        [HttpPost("me/harvest")]
        public async Task<IActionResult> Harvest([FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.HarvestAsync(User.GetPlayerId(), req?.PlotIndex ?? -1, ct);
            return result.ToActionResult();
        }

        [HttpGet("{ownerPlayerId:guid}")]
        public async Task<IActionResult> GetByOwner(Guid ownerPlayerId, CancellationToken ct)
        {
            var result = await _service.GetHomesteadAsync(ownerPlayerId, ct);
            return result.ToActionResult();
        }

        [HttpPost("{ownerPlayerId:guid}/help-water")]
        public async Task<IActionResult> HelpWater(Guid ownerPlayerId, [FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.HelpWaterAsync(User.GetPlayerId(), ownerPlayerId, req?.PlotIndex ?? -1, ct);
            return result.ToActionResult();
        }

        [HttpPost("{ownerPlayerId:guid}/steal")]
        public async Task<IActionResult> Steal(Guid ownerPlayerId, [FromBody] PlotActionRequest req, CancellationToken ct)
        {
            var result = await _service.StealAsync(User.GetPlayerId(), ownerPlayerId, req?.PlotIndex ?? -1, ct);
            return result.ToActionResult();
        }
    }
}
