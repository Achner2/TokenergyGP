using TokenergyEpmApi.Models.Dto;
using System.Threading;
using System.Threading.Tasks;
using TokenergyEpmApi.Models.Dto.AsignarModulo;

namespace TokenergyEpmApi.Services.Abstractions
{
    public interface ICommsService
    {


        // 𒄬 Selecciona el mejor HSM disponible según los criterios de conexión y estado
        Task<(BoxStatusDto? hsm, string sReg, string verSts)?> SelectBestHsmAsync(
            string estandar = "STS",
            string sgc = "",
            string anoBase = "",
            char tipo = 'V',
            CancellationToken ct = default);








        // 𒄬 Procesa una transacción con un HSM específico
        Task<long> ProcessHsmTransactionAsync(BoxStatusDto hsm);








        // 𒄬 Envía un mensaje al HSM por comunicación IP o serial
        Task<string> SendToHsmAsync(
           string host,
           int port,
           object message,
           bool isIpMessage,
           CancellationToken ct);
    }

}
