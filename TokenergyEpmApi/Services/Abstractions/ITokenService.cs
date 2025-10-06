using TokenergyEpmApi.Models.Dto.Rsp;
using TokenergyEpmApi.Models.Dto;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para la gestión de generación de tokens
    public interface ITokenService
    {




        // 𒄬 Genera un token según los parámetros de la solicitud
        Task<GenerateTokenResponse> GenerateAsync(GenerateTokenRequest req, CancellationToken ct);
    }
}
