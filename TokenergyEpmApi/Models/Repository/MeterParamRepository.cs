using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Services.Infrastructure
{
    public sealed class MeterParamRepository : IMeterParamRepository
    {
        private readonly IConfiguration _config;




        // 𒄬 Constructor que recibe la configuración de la aplicación
        public MeterParamRepository(IConfiguration config)
        {
            _config = config;
        }




        // 𒄬 Obtiene los parámetros de un medidor por su serial, nit y proyecto
        public async Task<MeterParamsDto?> GetBySerialAsync(string serial, string nit, string proyecto)
        {
            // 𒄬 Recupera la cadena de conexión desde la configuración
            var connectionString = _config["Db:ConnectionString"];




            // 𒄬 Inicializa la conexión a la base de datos y la abre
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();




            // 𒄬 Consulta SQL para obtener los parámetros del medidor
            const string sql = @"
            SELECT 
                m.Serial,
                m.KRN,
                m.KEN,
                m.SGC,
                m.EA,
                m.TCT,
                m.TI,
                m.DKGA
            FROM Medidores AS m
            WHERE m.Serial = @Serial";




            // 𒄬 Prepara el comando SQL y agrega los parámetros necesarios
            await using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@Serial", serial);
            cmd.Parameters.AddWithValue("@Nit", nit);
            cmd.Parameters.AddWithValue("@Proyecto", proyecto);




            // 𒄬 Ejecuta la consulta y lee el resultado
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync()) return null;




            // 𒄬 Mapea los datos obtenidos a un objeto DTO
            return new MeterParamsDto
            {
                Serial = reader["Serial"]?.ToString(),
                KRN = reader["KRN"]?.ToString(),
                KEN = reader["KEN"]?.ToString(),
                SGC = reader["SGC"]?.ToString(),
                EA = reader["EA"]?.ToString(),
                TCT = reader["TCT"]?.ToString(),
                TI = reader["TI"]?.ToString(),
                DKGA = reader["DKGA"]?.ToString()
            };
        }
    }
}
