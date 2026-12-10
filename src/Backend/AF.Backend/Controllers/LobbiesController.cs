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
    [Route("api/lobbies")]
    [Authorize]
    public class LobbiesController : ControllerBase
    {
        private readonly LobbyService _service;

        public LobbiesController(LobbyService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateLobbyRequest req, CancellationToken ct)
        {
            var result = await _service.CreateLobbyAsync(User.GetPlayerId(), req, ct);
            return result.ToActionResult(Request);
        }

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct)
        {
            var result = await _service.ListLobbiesAsync(ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{lobbyId:guid}/join")]
        public async Task<IActionResult> Join(Guid lobbyId, CancellationToken ct)
        {
            var result = await _service.JoinLobbyAsync(User.GetPlayerId(), lobbyId, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("{lobbyId:guid}/leave")]
        public async Task<IActionResult> Leave(Guid lobbyId, CancellationToken ct)
        {
            var result = await _service.LeaveLobbyAsync(User.GetPlayerId(), lobbyId, ct);
            return result.ToActionResult(Request);
        }
    }
}
