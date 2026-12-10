using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Services;
using AF.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AF.Backend.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly AuthAndPlayerService _service;

        public AuthController(AuthAndPlayerService service)
        {
            _service = service;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] AuthRegisterRequest req, CancellationToken ct)
        {
            var result = await _service.RegisterAsync(req, ct);
            return result.ToActionResult(Request);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthLoginRequest req, CancellationToken ct)
        {
            var result = await _service.LoginAsync(req, ct);
            return result.ToActionResult(Request);
        }
    }
}
