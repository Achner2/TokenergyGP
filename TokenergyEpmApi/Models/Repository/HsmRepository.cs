namespace TokenergyEpmApi.Models.Repository
{
    using global::TokenergyEpmApi.Models.Entities;
    using global::TokenergyEpmApi.Services.Abstractions;
    using Microsoft.Data.SqlClient;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Data;
    using System.Threading;
    using System.Threading.Tasks;

    namespace TokenergyEpmApi.Repositories
    {
        public class HsmRepository : IHsmRepository
        {
            private readonly string _connectionString;
            private readonly ILogger<HsmRepository> _logger;

            public HsmRepository(string connectionString, ILogger<HsmRepository> logger)
            {
                _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
                _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            }

            public async Task<Hsm> GetByIdAsync(int idHsm, CancellationToken ct)
            {
                try
                {
                    using var connection = new SqlConnection(_connectionString);
                    await connection.OpenAsync(ct);
                    using var command = new SqlCommand(
                        @"SELECT TOP (1) [IdHsm], [SerialHsm], [TipoComunica]
                    FROM [Tokenergy_gp].[dbo].[Hsm]
                    WHERE IdHsm = @IdHsm", connection);
                    command.Parameters.AddWithValue("@IdHsm", idHsm);
                    using var reader = await command.ExecuteReaderAsync(ct);
                    if (await reader.ReadAsync(ct))
                    {
                        return new Hsm
                        {
                            IdHsm = reader.GetInt32("IdHsm"), // Asumimos que IdHsm es INT
                            SerialHsm = reader.IsDBNull("SerialHsm") ? string.Empty : reader.GetString("SerialHsm"),
                            TipoComunica = Convert.ToInt32(reader["TipoComunica"]) // Conversión segura
                        };
                    }
                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al obtener HSM por Id {IdHsm}: {Message}", idHsm, ex.Message);
                    throw;
                }
            }




            public Task LogHsmTransactionAsync(HsmRegOper operation, CancellationToken ct)
            {
                throw new NotImplementedException();
            }

            public Task<Hsm?> ReserveNextHsmForTransactionAsync(CancellationToken ct)
            {
                throw new NotImplementedException();
            }

            public Task UpdateHsmTransactionCountersAsync(int idHsm, CancellationToken ct)
            {
                throw new NotImplementedException();
            }
        }
    }
}
