using System.Collections.Concurrent;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Services.Domain
{
    public class TransactionCounterService : ITransactionCounterService
    {
        // 𒄬 Contador global
        private long _globalCounter = 0;





        // 𒄬 Diccionario concurrente para contadores por cada HSM
        private readonly ConcurrentDictionary<string, long> _hsmCounters = new();





        // 𒄬 Incrementa el contador global de transacciones
        public long IncrementGlobal()
        {
            return Interlocked.Increment(ref _globalCounter);
        }





        // 𒄬 Incrementa el contador de un HSM específico
        public long IncrementHsm(string serialHsm)
        {
            return _hsmCounters.AddOrUpdate(
                serialHsm,
                _ => 1,
                (_, current) => current + 1
            );
        }
    }
}
