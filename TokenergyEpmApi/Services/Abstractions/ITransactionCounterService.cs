namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para el manejo de contadores de transacciones
    public interface ITransactionCounterService
    {




        // 𒄬 Incrementa el contador global de transacciones y retorna el valor actualizado
        long IncrementGlobal();




        // 𒄬 Incrementa el contador de transacciones de un HSM específico por su serial
        long IncrementHsm(string serialHsm);
    }
}
