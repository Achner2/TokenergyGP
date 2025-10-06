using Microsoft.AspNetCore.Mvc;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Models.Dto.Rsp;
using TokenergyEpmApi.Services.Abstractions;
using Microsoft.Extensions.Logging;

namespace TokenergyEpmApi.Controllers
{
    [ApiController]
    [Route("api/token")]
    public class TokenController : ControllerBase
    {

        // 𒄬 Servicio de tokens
        private readonly ITokenService _tokenService;



        // 𒄬 Logger de control
        private readonly ILogger<TokenController> _logger;


        // 𒄬 Constructor: inyecta dependencias
        public TokenController(ITokenService tokenService, ILogger<TokenController> logger)
        {
            _tokenService = tokenService;
            _logger = logger;
        }



        // 𒄬 Genera un token de acceso
        [HttpPost("generate")]
        [ProducesResponseType(typeof(GenerateTokenResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Generate([FromBody] GenerateTokenRequest req, CancellationToken ct)
        {
            var rsp = await _tokenService.GenerateAsync(req, ct);
            return Ok(rsp);
        }
    }
}
