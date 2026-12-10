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
    [Route("api/trades")]
    [Authorize]
    public class TradesController : ControllerBase
    {
        private readonly TradeService _service;

        public TradesController(TradeService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTradeRequest req, CancellationToken ct)
        {
            var result = await _service.CreateTradeAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpGet("{tradeId:guid}")]
        public async Task<IActionResult> Get(Guid tradeId, CancellationToken ct)
        {
            var result = await _service.GetTradeAsync(User.GetPlayerId(), tradeId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{tradeId:guid}/offer")]
        public async Task<IActionResult> UpdateOffer(Guid tradeId, [FromBody] TradeOfferRequest req, CancellationToken ct)
        {
            var result = await _service.UpdateOfferAsync(User.GetPlayerId(), tradeId, req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{tradeId:guid}/lock")]
        public async Task<IActionResult> Lock(Guid tradeId, [FromBody] TradeLockRequest req, CancellationToken ct)
        {
            var result = await _service.LockAsync(User.GetPlayerId(), tradeId, req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{tradeId:guid}/confirm")]
        public async Task<IActionResult> Confirm(Guid tradeId, CancellationToken ct)
        {
            var result = await _service.ConfirmAsync(User.GetPlayerId(), tradeId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{tradeId:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid tradeId, CancellationToken ct)
        {
            var result = await _service.CancelAsync(User.GetPlayerId(), tradeId, ct);
            return result.ToActionResult(Request);
        }
    }
}
