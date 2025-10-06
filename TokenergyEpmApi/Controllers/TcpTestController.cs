using Microsoft.AspNetCore.Mvc;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Models.Dto.Rsp;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Controllers
{
    /*
    [ApiController]
    [Route("api/tcp")]
    public class TcpTestController : ControllerBase
    {
        private readonly ICommsService _comms;

        public TcpTestController(ICommsService comms)
        {
            _comms = comms;
        }

        [HttpPost("send")]
        public async Task<ActionResult<TcpSendResultDto>> Send([FromBody] SendDto dto, CancellationToken ct)
        {
            // Decodificar payload Base64
            string payload = string.IsNullOrWhiteSpace(dto.PayloadBase64)
                ? ""
                : Encoding.UTF8.GetString(Convert.FromBase64String(dto.PayloadBase64));

            // Enviar la transacción a la primera caja disponible
            var tcpResult = await _comms.SendTransactionAndPublishAsync(payload, ct);

            // Construir DTO de respuesta (sin nombres de parámetros)
            var outDto = new TcpSendResultDto(
                tcpResult.Success,
                tcpResult.Error,
                tcpResult.Remote,
                tcpResult.Port,
                tcpResult.At,
                Convert.ToBase64String(tcpResult.Response),
                BitConverter.ToString(tcpResult.Response).Replace("-", "")
            );

            return Ok(outDto);
        }

    }
    */
}
