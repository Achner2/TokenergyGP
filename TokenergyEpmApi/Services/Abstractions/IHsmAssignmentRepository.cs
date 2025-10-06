using TokenergyEpmApi.Models.Dto.AsignarModulo;

namespace TokenergyEpmApi.Services.Abstractions
{
    public interface IHsmAssignmentRepository
    {

        // 𒄬 Métodos síncronos existentes
        IReadOnlyList<BoxStatusDto> GetStatuses();
        bool SetEstado(int idHsm, char estado);








        // 𒄬 Métodos asíncronos
        Task<IReadOnlyList<BoxStatusDto>> GetStatusesAsync();
        Task<bool> SetEstadoAsync(int idHsm, char estado);








        // 𒄬 Métodos para trabajar con Redis
        Task<BoxStatusDto?> GetBoxAsync(string serialHsm);
        Task<List<BoxStatusDto>> GetAllBoxesFromRedisAsync();
    }
}
