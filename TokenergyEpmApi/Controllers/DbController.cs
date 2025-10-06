using Microsoft.AspNetCore.Mvc;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Controllers
{
    [ApiController]
    [Route("api/db")]
    public class DbController : ControllerBase
    {






        // 𒄬 Repositorio de acceso a datos
        private readonly IDataRepository _repo;






        // 𒄬 Constructor: inyecta el repositorio
        public DbController(IDataRepository repo) => _repo = repo;






        // 𒄬 Ping a la base de datos para verificar conectividad
        [HttpGet("PingBaseDatos")]
        public async Task<IActionResult> Ping(CancellationToken ct)
            => (await _repo.PingAsync(ct))
               ? Ok(new PingDto("OK"))
               : StatusCode(500, new ErrorDto("DB not reachable"));






        // 𒄬 Obtiene configuración de cliente
        [HttpGet("ConfiguracionCliente")]
        public async Task<IActionResult> ClientConfig([FromQuery] string? clientId, CancellationToken ct)
        {
            var cfg = await _repo.GetClientConfigAsync(clientId, ct);
            return cfg is null ? NotFound(new ErrorDto("No config")) : Ok(cfg);
        }






        // 𒄬 Verifica si un medidor existe
        [HttpGet("MedidorExiste")]
        public async Task<IActionResult> MeterExists([FromQuery] string serial, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(serial)) return BadRequest(new ErrorDto("serial is required."));
            var exists = await _repo.MeterExistsAsync(serial, ct);
            return Ok(new MeterExistsDto(serial, exists));
        }






        // 𒄬 Solicita un nuevo TID para un medidor
        [HttpPost("SolicitarTid")]
        public async Task<IActionResult> TidSolicita([FromQuery] string serial, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(serial)) return BadRequest(new ErrorDto("serial is required."));
            var info = await _repo.TidSolicitaAsync(serial, ct);
            return Ok(info);
        }






        // 𒄬 Consulta el TID de un medidor
        [HttpGet("ConsultarTid")]
        public async Task<IActionResult> TidConsulta([FromQuery] string serial, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(serial)) return BadRequest(new ErrorDto("serial is required."));
            var info = await _repo.TidConsultaAsync(serial, ct);
            return info is null ? NotFound(new ErrorDto("Sin TID registrado")) : Ok(info);
        }






        // 𒄬 Consulta información asociada a un token
        [HttpGet("TokenAcceso")]
        public async Task<IActionResult> TokenAccess([FromQuery] string token, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(token)) return BadRequest(new ErrorDto("token is required."));
            var info = await _repo.ConsultaInfoTokenAsync(token, ct);
            return info is null ? NotFound(new ErrorDto("Token no encontrado")) : Ok(info);
        }






        // 𒄬 Registra solicitud completa de transacción
        [HttpPost("RegistrarSolicitud")]
        public async Task<IActionResult> RegistraSolicitud([FromBody] RegistraSolicitudRequest request, CancellationToken ct)
        {
            if (request == null) return BadRequest(new ErrorDto("Request body is required."));

            // Validaciones básicas de campos críticos
            if (string.IsNullOrWhiteSpace(request.NitEmpresa) ||
                string.IsNullOrWhiteSpace(request.Proyecto) ||
                string.IsNullOrWhiteSpace(request.Funcionario) ||
                string.IsNullOrWhiteSpace(request.Medidor) ||
                string.IsNullOrWhiteSpace(request.Class) ||
                string.IsNullOrWhiteSpace(request.SubClass) ||
                string.IsNullOrWhiteSpace(request.Valor) ||
                string.IsNullOrWhiteSpace(request.Tid))
            {
                return BadRequest(new ErrorDto("Campos críticos requeridos: NitEmpresa, Proyecto, Funcionario, Medidor, Class, SubClass, Valor, Tid."));
            }

            var result = await _repo.RegistraSolicitudAsync(
                request.IdHsm,
                request.IdHsmReg,
                request.IdTransaccionSP,
                request.NitEmpresa,
                request.Proyecto,
                request.Funcionario,
                request.Medidor,
                request.MeterPan,
                request.Class,
                request.SubClass,
                request.Valor,
                request.Tid,
                request.Descripcion,
                request.Solicitud,
                request.Estandar,
                request.Sgc,
                request.AnoBase,
                request.Ti,
                request.Ktc,
                request.Krn,
                request.Ken,
                request.EstandarNew,
                request.SgcNew,
                request.AnoBaseNew,
                request.TiNew,
                request.KtcNew,
                request.KrnNew,
                request.KenNew,
                request.CodRespHsm,
                request.Respuesta,
                request.Pin,
                request.FechaSolicitud,
                request.FechaRespuesta,
                request.Incrementar,
                ct);

            return Ok(result);
        }






        // 𒄬 Registra respuesta de transacción con resultado HSM
        [HttpPost("RegistrarRespuesta")]
        public async Task<IActionResult> RegistraRespuesta([FromBody] RegistraRespuestaRequest request, CancellationToken ct)
        {
            if (request == null) return BadRequest(new ErrorDto("Request body is required."));

            if (string.IsNullOrWhiteSpace(request.Medidor) ||
                string.IsNullOrWhiteSpace(request.Class) ||
                string.IsNullOrWhiteSpace(request.SubClass) ||
                string.IsNullOrWhiteSpace(request.Valor))
            {
                return BadRequest(new ErrorDto("Campos obligatorios: Medidor, Class, SubClass, Valor."));
            }

            var result = await _repo.RegistraRespuestaAsync(
                request.IdTransaccionSp,
                request.Medidor,
                request.Class,
                request.SubClass,
                request.Valor,
                request.CodError ?? "",
                request.Respuesta ?? "",
                request.CodRespHsm ?? "",
                request.Pin ?? "",
                ct);

            return Ok(result);
        }
    }
}
