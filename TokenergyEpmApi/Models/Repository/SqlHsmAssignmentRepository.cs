using Microsoft.Data.SqlClient;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using TokenergyEpmApi.Services.Abstractions;
using TokenergyEpmApi.Services.Infrastructure;

namespace TokenergyEpmApi.Models.Repository
{
    public sealed class SqlHsmAssignmentRepository : IHsmAssignmentRepository
    {
        // 𒄬 Cadena de conexión (inyectada desde IConfiguration)
        private readonly string _connectionString;
        private readonly RedisHsmService _redisService;
        private readonly ILogger<SqlHsmAssignmentRepository> _logger;






        // 𒄬 Constructor: inicializa la cadena de conexión y servicio Redis
        public SqlHsmAssignmentRepository(
            IConfiguration configuration,
            RedisHsmService redisService,
            ILogger<SqlHsmAssignmentRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("No se encontró la cadena de conexión");
            _redisService = redisService;
            _logger = logger;
        }






        // 𒄬 Obtiene el estado de todos los HSM desde la base de datos y los guarda en Redis
        public IReadOnlyList<BoxStatusDto> GetStatuses()
        {
            var result = new List<BoxStatusDto>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT 
                    IdHsm, SerialHsm, VerSts, Tipo, Estado, Url, Port, TimeOut,
                    CicloTransacciones, TranCiclo, TranMaximas, TranDisponibles, TranPendientes
                FROM dbo.Hsm
                ORDER BY IdHsm", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                result.Add(new BoxStatusDto
                {
                    IdHsm = reader.GetInt32(0),
                    SerialHsm = reader.GetString(1),
                    VerSts = reader.GetString(2),
                    Tipo = reader.GetString(3)[0],
                    Estado = reader.GetString(4)[0],
                    Host = reader.IsDBNull(5) ? "" : reader.GetString(5).Trim(),
                    Port = reader.IsDBNull(6) || string.IsNullOrWhiteSpace(reader.GetString(6))
                                ? 0
                                : int.Parse(reader.GetString(6).Trim()),
                    TimeOut = reader.GetInt32(7),
                    CicloTransacciones = reader.GetInt32(8),
                    TranCiclo = reader.GetInt32(9),
                    TranMaximas = reader.GetInt32(10),
                    TranDisponibles = reader.GetInt32(11),
                    TranPendientes = reader.GetInt32(12)
                });
            }

            // Guardar todas las cajas en Redis
            _ = Task.Run(async () => await _redisService.SaveBoxesAsync(result));

            return result;
        }







        // 𒄬 Versión asíncrona que guarda directamente en Redis
        public async Task<IReadOnlyList<BoxStatusDto>> GetStatusesAsync()
        {
            var result = new List<BoxStatusDto>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT 
                    IdHsm, SerialHsm, VerSts, Tipo, Estado, Url, Port, TimeOut,
                    CicloTransacciones, TranCiclo, TranMaximas, TranDisponibles, TranPendientes
                FROM dbo.Hsm
                ORDER BY IdHsm", conn);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(new BoxStatusDto
                {
                    IdHsm = reader.GetInt32(0),
                    SerialHsm = reader.GetString(1),
                    VerSts = reader.GetString(2),
                    Tipo = reader.GetString(3)[0],
                    Estado = reader.GetString(4)[0],
                    Host = reader.IsDBNull(5) ? "" : reader.GetString(5).Trim(),
                    Port = reader.IsDBNull(6) || string.IsNullOrWhiteSpace(reader.GetString(6))
                                ? 0
                                : int.Parse(reader.GetString(6).Trim()),
                    TimeOut = reader.GetInt32(7),
                    CicloTransacciones = reader.GetInt32(8),
                    TranCiclo = reader.GetInt32(9),
                    TranMaximas = reader.GetInt32(10),
                    TranDisponibles = reader.GetInt32(11),
                    TranPendientes = reader.GetInt32(12)
                });
            }


            // Guardar todas las cajas en Redis
            await _redisService.SaveBoxesAsync(result);

            return result;
        }







        // 𒄬 Cambia el estado de un HSM por su Id y sincroniza con Redis
        public bool SetEstado(int idHsm, char estado)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                UPDATE dbo.Hsm
                SET Estado = @Estado
                WHERE IdHsm = @IdHsm;", conn);

            cmd.Parameters.AddWithValue("@Estado", estado);
            cmd.Parameters.AddWithValue("@IdHsm", idHsm);

            conn.Open();
            var rows = cmd.ExecuteNonQuery();

            // Si se actualizó correctamente, sincronizar con Redis
            if (rows > 0)
            {
                _ = Task.Run(async () => await SyncSingleBoxToRedis(idHsm));
            }

            return rows > 0;
        }







        // 𒄬 Versión asíncrona del SetEstado
        public async Task<bool> SetEstadoAsync(int idHsm, char estado)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                UPDATE dbo.Hsm
                SET Estado = @Estado
                WHERE IdHsm = @IdHsm;", conn);

            cmd.Parameters.AddWithValue("@Estado", estado);
            cmd.Parameters.AddWithValue("@IdHsm", idHsm);

            await conn.OpenAsync();
            var rows = await cmd.ExecuteNonQueryAsync();

            // Si se actualizó correctamente, sincronizar con Redis
            if (rows > 0)
            {
                await SyncSingleBoxToRedis(idHsm);
            }

            return rows > 0;
        }








        // 𒄬 Obtiene una caja desde Redis o BD
        public async Task<BoxStatusDto?> GetBoxAsync(string serialHsm)
        {
            // Primero intentar desde Redis
            var box = await _redisService.GetBoxAsync(serialHsm);
            if (box != null)
            {
                return box;
            }

            // Si no está en Redis, buscar en BD y guardar en Redis
            box = await GetSingleBoxFromDatabase(serialHsm);
            if (box != null)
            {
                await _redisService.SaveBoxAsync(box);
            }

            return box;
        }








        // 𒄬 Obtiene todas las cajas desde Redis
        public async Task<List<BoxStatusDto>> GetAllBoxesFromRedisAsync()
        {
            return await _redisService.GetAllBoxesAsync();
        }








        // 𒄬 Sincroniza una caja específica con Redis después de actualización en BD
        private async Task SyncSingleBoxToRedis(int idHsm)
        {
            try
            {
                using var conn = new SqlConnection(_connectionString);
                using var cmd = new SqlCommand(@"
                    SELECT 
                        IdHsm, SerialHsm, VerSts, Tipo, Estado, Url, Port, TimeOut,
                        CicloTransacciones, TranCiclo, TranMaximas, TranDisponibles, TranPendientes
                    FROM dbo.Hsm
                    WHERE IdHsm = @IdHsm", conn);

                cmd.Parameters.AddWithValue("@IdHsm", idHsm);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var box = new BoxStatusDto
                    {
                        IdHsm = reader.GetInt32(0),
                        SerialHsm = reader.GetString(1),
                        VerSts = reader.GetString(2),
                        Tipo = reader.GetString(3)[0],
                        Estado = reader.GetString(4)[0],
                        Host = reader.IsDBNull(5) ? "" : reader.GetString(5).Trim(),
                        Port = reader.IsDBNull(6) || string.IsNullOrWhiteSpace(reader.GetString(6))
                                    ? 0
                                    : int.Parse(reader.GetString(6).Trim()),
                        TimeOut = reader.GetInt32(7),
                        CicloTransacciones = reader.GetInt32(8),
                        TranCiclo = reader.GetInt32(9),
                        TranMaximas = reader.GetInt32(10),
                        TranDisponibles = reader.GetInt32(11),
                        TranPendientes = reader.GetInt32(12)
                    };

                    await _redisService.SaveBoxAsync(box);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al sincronizar caja {IdHsm} con Redis", idHsm);
            }
        }









        // 𒄬 Obtiene una caja específica de la BD por serial
        private async Task<BoxStatusDto?> GetSingleBoxFromDatabase(string serialHsm)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT 
                    IdHsm, SerialHsm, VerSts, Tipo, Estado, Url, Port, TimeOut,
                    CicloTransacciones, TranCiclo, TranMaximas, TranDisponibles, TranPendientes
                FROM dbo.Hsm
                WHERE SerialHsm = @SerialHsm", conn);

            cmd.Parameters.AddWithValue("@SerialHsm", serialHsm);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new BoxStatusDto
                {
                    IdHsm = reader.GetInt32(0),
                    SerialHsm = reader.GetString(1),
                    VerSts = reader.GetString(2),
                    Tipo = reader.GetString(3)[0],
                    Estado = reader.GetString(4)[0],
                    Host = reader.IsDBNull(5) ? "" : reader.GetString(5).Trim(),
                    Port = reader.IsDBNull(6) || string.IsNullOrWhiteSpace(reader.GetString(6))
                                ? 0
                                : int.Parse(reader.GetString(6).Trim()),
                    TimeOut = reader.GetInt32(7),
                    CicloTransacciones = reader.GetInt32(8),
                    TranCiclo = reader.GetInt32(9),
                    TranMaximas = reader.GetInt32(10),
                    TranDisponibles = reader.GetInt32(11),
                    TranPendientes = reader.GetInt32(12)
                };
            }

            return null;
        }







    }
}