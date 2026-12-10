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
    [Route("api/escrow")]
    [Authorize]
    public class EscrowController : ControllerBase
    {
        private readonly EscrowService _service;

        public EscrowController(EscrowService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateEscrowRequest req, CancellationToken ct)
        {
            var result = await _service.CreateAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct)
        {
            var result = await _service.ListAsync(User.GetPlayerId(), ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{contractId:guid}/accept")]
        public async Task<IActionResult> Accept(Guid contractId, CancellationToken ct)
        {
            var result = await _service.AcceptAsync(User.GetPlayerId(), contractId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{contractId:guid}/complete")]
        public async Task<IActionResult> Complete(Guid contractId, CancellationToken ct)
        {
            var result = await _service.CompleteAsync(User.GetPlayerId(), contractId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{contractId:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid contractId, CancellationToken ct)
        {
            var result = await _service.CancelAsync(User.GetPlayerId(), contractId, ct);
            return result.ToActionResult(Request);
        }
    }
}
