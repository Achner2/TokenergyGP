using TokenergyEpmApi.Models.Entities;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para la gestión de HSMs y registro de transacciones
    public interface IHsmRepository
    {




        // 𒄬 Reserva el siguiente HSM disponible para una transacción
        Task<Hsm?> ReserveNextHsmForTransactionAsync(CancellationToken ct);




        // 𒄬 Actualiza los contadores de transacciones de un HSM específico
        Task UpdateHsmTransactionCountersAsync(int idHsm, CancellationToken ct);




        // 𒄬 Registra una operación de HSM en la base de datos
        Task LogHsmTransactionAsync(HsmRegOper operation, CancellationToken ct);


        Task<Hsm> GetByIdAsync(int idHsm, CancellationToken ct);

    }
}
