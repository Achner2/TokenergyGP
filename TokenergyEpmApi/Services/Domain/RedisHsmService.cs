using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Json;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using TokenergyEpmApi.Utils;

namespace TokenergyEpmApi.Services.Infrastructure
{
    public sealed class RedisHsmService
    {
        private readonly ILogger<RedisHsmService> _logger;
        private readonly IDatabase _database;
        private const string GlobalCounterKey = "tokenergy:counter:global";
        private const string HsmKeyPrefix = "tokenergy:hsm:";



        // 𒄬 Constructor: inicializa el servicio con conexión a Redis y contador global
        public RedisHsmService(ILogger<RedisHsmService> logger, IConnectionMultiplexer redis)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _database = redis?.GetDatabase() ?? throw new ArgumentNullException(nameof(redis));
            _logger.LogDebug("RedisHsmService inicializado con conexión a {Endpoint}", redis.GetEndPoints().FirstOrDefault());
            InitializeGlobalCounter().GetAwaiter().GetResult(); // Inicializar contador al arrancar
        }







        // 𒄬 Inicializa el contador global en Redis si no existe
        private async Task InitializeGlobalCounter()
        {
            try
            {
                var currentValue = await _database.StringGetAsync(GlobalCounterKey);
                if (!currentValue.HasValue)
                {
                    await _database.StringSetAsync(GlobalCounterKey, 0);
                    _logger.LogInformation("Contador global {Key} inicializado a 0", GlobalCounterKey);
                }
                else
                {
                    _logger.LogDebug("Contador global {Key} ya existe con valor {Value}", GlobalCounterKey, (long)currentValue);
                }
            }
            catch (RedisConnectionException ex)
            {
                _logger.LogError(ex, "Error de conexión a Redis al inicializar el contador global");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al inicializar el contador global");
                throw;
            }
        }







        // 𒄬 Incrementa el contador global en Redis
        public async Task<long> IncrementGlobalAsync()
        {
            try
            {
                var newValue = await _database.StringIncrementAsync(GlobalCounterKey);
                _logger.LogDebug("Contador global incrementado: {Count}", newValue);
                return newValue;
            }
            catch (RedisConnectionException ex)
            {
                _logger.LogError(ex, "Error de conexión a Redis al incrementar el contador global");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al incrementar el contador global");
                throw;
            }
        }







        // 𒄬 Obtiene el valor actual del contador global
        public async Task<long> GetGlobalCountAsync()
        {
            try
            {
                var value = await _database.StringGetAsync(GlobalCounterKey);
                return value.HasValue ? (long)value : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el contador global");
                throw;
            }
        }







        // 𒄬 Resetea el contador global eliminando la clave en Redis
        public async Task ResetGlobalAsync()
        {
            try
            {
                await _database.KeyDeleteAsync(GlobalCounterKey);
                _logger.LogInformation("Contador global reseteado");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al resetear el contador global");
                throw;
            }
        }







        // 𒄬 Guarda la información de una caja en Redis
        public async Task SaveBoxAsync(BoxStatusDto box)
        {
            try
            {
                if (box == null)
                    throw new ArgumentException("Box no puede ser nulo");
                if (string.IsNullOrWhiteSpace(box.SerialHsm))
                    box.SerialHsm = "1111";
                if (string.IsNullOrWhiteSpace(box.Host))
                    box.Host = "1111";
                if (box.Port <= 0)
                    box.Port = 1111;

                var key = HsmKeyPrefix + box.SerialHsm;
                _logger.LogDebug("Intentando guardar caja con Serial: {Serial} en clave: {Key}", box.SerialHsm, key);

                var json = JsonSerializer.Serialize(box, AppJsonContext.Default.BoxStatusDto);
                _logger.LogDebug("JSON serializado para caja {Serial}: {Json}", box.SerialHsm, json);

                await _database.StringSetAsync(key, json);
                _logger.LogDebug("Caja {Serial} guardada exitosamente en Redis con clave {Key}", box.SerialHsm, key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar caja {Serial} en Redis", box?.SerialHsm);
                throw;
            }
        }







        // 𒄬 Obtiene una caja de Redis por su serial
        public async Task<BoxStatusDto?> GetBoxAsync(string serialHsm)
        {
            if (string.IsNullOrWhiteSpace(serialHsm)) return null;
            var key = HsmKeyPrefix + serialHsm;

            try
            {
                var value = await _database.StringGetAsync(key);
                return value.HasValue
                    ? JsonSerializer.Deserialize(value, AppJsonContext.Default.BoxStatusDto)
                    : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener caja {Serial} desde Redis", serialHsm);
                throw;
            }
        }







        // 𒄬 Obtiene todas las cajas guardadas en Redis
        public async Task<List<BoxStatusDto>> GetAllBoxesAsync()
        {
            try
            {
                var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
                var keys = server.Keys(pattern: HsmKeyPrefix + "*");
                var result = new List<BoxStatusDto>();

                foreach (var key in keys)
                {
                    var value = await _database.StringGetAsync(key);
                    if (value.HasValue)
                    {
                        var box = JsonSerializer.Deserialize(value, AppJsonContext.Default.BoxStatusDto);
                        if (box != null) result.Add(box);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener todas las cajas desde Redis");
                throw;
            }
        }







        // 𒄬 Elimina una caja de Redis por su serial
        public async Task DeleteBoxAsync(string serialHsm)
        {
            try
            {
                var key = HsmKeyPrefix + serialHsm;
                await _database.KeyDeleteAsync(key);
                _logger.LogInformation("Caja {Serial} eliminada de Redis", serialHsm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar caja {Serial} de Redis", serialHsm);
                throw;
            }
        }







        // 𒄬 Guarda múltiples cajas en Redis en paralelo
        public async Task SaveBoxesAsync(IEnumerable<BoxStatusDto> boxes)
        {
            try
            {
                if (boxes == null || !boxes.Any()) return;

                var tasks = boxes
                    .Where(box => box != null && !string.IsNullOrWhiteSpace(box.SerialHsm))
                    .Select(SaveBoxAsync);

                await Task.WhenAll(tasks);
                _logger.LogInformation("Guardadas {Count} cajas en Redis", boxes.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar múltiples cajas en Redis");
                throw;
            }
        }







        // 𒄬 Actualiza los contadores de transacciones de una caja
        public async Task UpdateBoxCountersAsync(string serialHsm, int tranCiclo, int tranDisponibles, int tranPendientes, int cicloTransacciones)
        {
            try
            {
                var box = await GetBoxAsync(serialHsm);
                if (box == null)
                {
                    _logger.LogWarning("No se pudo actualizar contadores de caja {Serial} - no existe en Redis", serialHsm);
                    return;
                }

                box.TranCiclo = tranCiclo;
                box.TranDisponibles = tranDisponibles;
                box.TranPendientes = tranPendientes;
                box.CicloTransacciones = cicloTransacciones;

                await SaveBoxAsync(box);

                _logger.LogDebug("Contadores actualizados para caja {Serial}: Ciclo={TranCiclo}, Disponibles={TranDisponibles}, Pendientes={TranPendientes}",
                    serialHsm, tranCiclo, tranDisponibles, tranPendientes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar contadores de caja {Serial} en Redis", serialHsm);
                throw;
            }
        }



        // 𒄬 Incrementa el contador de fallos de una caja HSM
        public async Task IncrementFailureCountAsync(string hostPort)
        {
            try
            {
                var allBoxes = await GetAllBoxesAsync();
                var box = allBoxes.FirstOrDefault(b => $"{b.Host}:{b.Port}" == hostPort);

                if (box == null)
                {
                    _logger.LogWarning("No se encontró caja con Host:Port {HostPort} para incrementar contador de fallos", hostPort);
                    return;
                }

                box.FailureCount++;
                await SaveBoxAsync(box);

                _logger.LogWarning("Contador de fallos incrementado para HSM {Serial} ({HostPort}): {Count} fallos",
                    box.SerialHsm, hostPort, box.FailureCount);

                if (box.FailureCount >= 3)
                {
                    _logger.LogError("HSM {Serial} ({HostPort}) alcanzó {Count} fallos - requiere atención",
                        box.SerialHsm, hostPort, box.FailureCount);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al incrementar contador de fallos para {HostPort}", hostPort);
                throw;
            }
        }







        // 𒄬 Actualiza el estado de una caja en Redis
        public async Task UpdateBoxStatusAsync(string serialHsm, char estado)
        {
            try
            {
                var box = await GetBoxAsync(serialHsm);
                if (box == null)
                {
                    _logger.LogWarning("No se pudo actualizar estado de caja {Serial} - no existe en Redis", serialHsm);
                    return;
                }

                box.Estado = estado;
                await SaveBoxAsync(box);

                _logger.LogDebug("Estado actualizado para caja {Serial}: {Estado}", serialHsm, estado);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar estado de caja {Serial} en Redis", serialHsm);
                throw;
            }
        }
    }
}
