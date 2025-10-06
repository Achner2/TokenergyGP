using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Models.Entities;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para acceso a datos y operaciones de negocio
    public interface IDataRepository
    {




        // 𒄬 Verifica la conectividad con la base de datos
        Task<bool> PingAsync(CancellationToken ct);




        // 𒄬 Obtiene la configuración de un cliente por su ID
        Task<ClientConfig?> GetClientConfigAsync(string? clientId, CancellationToken ct);




        // 𒄬 Verifica si un medidor existe por su serial
        Task<bool> MeterExistsAsync(string meterSerial, CancellationToken ct);




        // 𒄬 Solicita información TID para un medidor
        Task<TidInfo> TidSolicitaAsync(string serial, CancellationToken ct);




        // 𒄬 Consulta información TID para un medidor, retorna null si no existe
        Task<TidInfo?> TidConsultaAsync(string serial, CancellationToken ct);




        // 𒄬 Consulta información de un token específico
        Task<TokenAccessInfo?> ConsultaInfoTokenAsync(string token, CancellationToken ct);




        // 𒄬 Verifica si un medidor existe por su PAN
        Task<bool> MeterPanExistsAsync(string meterPan, CancellationToken ct);




        // 𒄬 Registra una solicitud completa de operación sobre HSM
        Task<RegistraSolicitudResult> RegistraSolicitudAsync(
            int idHsm,
            int idHsmReg,
            int idTransaccionSP,
            string nitEmpresa,
            string proyecto,
            string funcionario,
            string medidor,
            string meterPan,
            string @class,
            string subClass,
            string valor,
            string tid,
            string descripcion,
            string? solicitud,
            string? estandar,
            string? sgc,
            string anoBase,
            string ti,
            int ktc,
            int krn,
            int ken,
            string? estandarNew,
            string? sgcNew,
            string anoBaseNew,
            string? tiNew,
            int? ktcNew,
            int? krnNew,
            int? kenNew,
            string? codRespHsm,
            string? respuesta,
            string? pin,
            DateTime? fechaSolicitud,
            DateTime? fechaRespuesta,
            int incrementar,
            CancellationToken ct
        );




        // 𒄬 Ejecuta operación de TokEnergyGP y retorna resultado
        Task<TokEnergyGpResult> TokEnergyGpAsync(
            string nitEmpresa,
            string proyecto,
            string funcionario,
            string medidor,
            string @class,
            string subClass,
            string valor,
            string description,
            string codToken,
            CancellationToken ct
        );




        // 𒄬 Registra la respuesta de una operación en HSM
        Task<RegistraRespuestaResult> RegistraRespuestaAsync(
            int idTransaccionSp,
            string medidor,
            string @class,
            string subClass,
            string valor,
            string codError,
            string respuesta,
            string codRespHsm,
            string pin,
            CancellationToken ct
        );
    }
}
