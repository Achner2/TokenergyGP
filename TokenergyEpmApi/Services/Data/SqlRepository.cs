using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Data;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Models.Entities;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Services.Data
{
    public sealed class SqlRepository : IDataRepository
    {
        private readonly string _cs;

        public SqlRepository(IOptions<DbOptions> db) => _cs = db.Value.ConnectionString;

        //primera version del codigo donde teniamos en cuenta los procedimientos almacenados

        #region Métodos de Configuración y Ping

        // 𒄬 Verifica conectividad con la base de datos
        public async Task<bool> PingAsync(CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);
            await using var cmd = new SqlCommand("SELECT 1", cn);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) == 1;
        }



        // 𒄬 Obtiene la configuración específica del cliente desde la BD
        public async Task<ClientConfig?> GetClientConfigAsync(string? clientId, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_App_GetClientConfig", cn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ClientId", (object?)clientId ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;

            return new ClientConfig
            {
                ClientId = r["ClientId"]?.ToString() ?? "DEFAULT",
                Sgc = r["SGC"]?.ToString() ?? "",
                BaseYear = Convert.ToInt32(r["BaseYear"]),
                StsVersion = Convert.ToInt32(r["StsVersion"])
            };
        }



        #endregion

        #region Métodos de Medidores

        // 𒄬 Valida si existe un medidor por su serial en la BD
        public async Task<bool> MeterExistsAsync(string meterSerial, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_Medidor_Existe", cn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@SerialMedidor", meterSerial);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return false;

            return Convert.ToInt32(reader["Resultado"]) > 0;
        }



        // 𒄬 Verifica existencia de MeterPan en transacciones
        public async Task<bool> MeterPanExistsAsync(string meterPan, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            const string sql = "SELECT 1 FROM dbo.Transacciones WITH (NOLOCK) WHERE MeterPan = @p";
            await using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@p", meterPan);

            return await cmd.ExecuteScalarAsync(ct) is not null;
        }



        #endregion

        #region Métodos de TID

        // 𒄬 Solicita un nuevo TID para el medidor especificado
        public async Task<TidInfo> TidSolicitaAsync(string serial, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_TID_Solicita", cn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@Serial", serial);
            cmd.Parameters.AddWithValue("@Tid", 0);
            cmd.Parameters.AddWithValue("@Estandar", "STS6");

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new InvalidOperationException("sp_TID_Solicita no devolvió filas.");

            var error = r["ERROR"]?.ToString() ?? "OK";
            if (!string.Equals(error, "OK", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"sp_TID_Solicita ERROR: {error}");

            return new TidInfo
            {
                Serial = r["Serial"]?.ToString() ?? serial,
                IdTids = Convert.ToInt32(r["idTids"]),
                Tid = Convert.ToInt32(r["Tid"]),
                AnoBase = r["AnoBase"]?.ToString() ?? "",
                FechaTid = Convert.ToDateTime(r["FechaTid"]),
                Adicion = Convert.ToInt32(r["Adicion"]),
                SoportaTidRO = Convert.ToInt32(r["SoportaTidRO"]),
                IdServicio = null,
                CodServicio = null,
                Descripcion = null
            };
        }



        // 𒄬 Consulta información de TID existente por serial del medidor
        public async Task<TidInfo?> TidConsultaAsync(string serial, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_TID_Consulta", cn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@Serial", serial);
            cmd.Parameters.AddWithValue("@Tid", 0);
            cmd.Parameters.AddWithValue("@CodServicio", "0");

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;

            var error = r["ERROR"]?.ToString() ?? "OK";
            if (!string.Equals(error, "OK", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"sp_TID_Consulta ERROR: {error}");

            return new TidInfo
            {
                Serial = r["Serial"]?.ToString() ?? serial,
                IdTids = Convert.ToInt32(r["idTid"]),
                Tid = Convert.ToInt32(r["Tid"]),
                AnoBase = r["AnoBase"]?.ToString() ?? "",
                FechaTid = Convert.ToDateTime(r["FechaTid"]),
                Adicion = Convert.ToInt32(r["Adicion"]),
                SoportaTidRO = 0,
                IdServicio = Convert.ToInt32(r["idServicio"]),
                CodServicio = r["CodServicio"]?.ToString(),
                Descripcion = r["Descripción"]?.ToString()
            };
        }



        #endregion

        #region Métodos de Token

        // 𒄬 Obtiene información de acceso asociada al token
        public async Task<TokenAccessInfo?> ConsultaInfoTokenAsync(string token, CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_ConsultaInfoToken", cn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@Token", token);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;

            return new TokenAccessInfo
            {
                Error = r["Error"]?.ToString() ?? "55999",
                MsgError = r["msgError"]?.ToString() ?? "",
                Funcionario = r["Funcionario"]?.ToString() ?? "",
                Nit = r["Nit"]?.ToString() ?? "",
                Proyecto = r["Proyecto"]?.ToString() ?? ""
            };
        }



        // 𒄬 Genera PIN para token de energía utilizando parámetros de transacción
        public async Task<TokEnergyGpResult> TokEnergyGpAsync(
            string nitEmpresa,
            string proyecto,
            string funcionario,
            string medidor,
            string @class,
            string subClass,
            string valor,
            string description,
            string codToken,
            CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_TokEnergy_gp", cn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@NitEmpresa", nitEmpresa);
            cmd.Parameters.AddWithValue("@Proyecto", proyecto);
            cmd.Parameters.AddWithValue("@Funcionario", funcionario);
            cmd.Parameters.AddWithValue("@Medidor", medidor);
            cmd.Parameters.AddWithValue("@Class", @class);
            cmd.Parameters.AddWithValue("@SubClass", subClass);
            cmd.Parameters.AddWithValue("@Valor", valor);
            cmd.Parameters.AddWithValue("@Description", description);
            cmd.Parameters.AddWithValue("@CodToken", (object?)codToken ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new InvalidOperationException("sp_TokEnergy_gp no devolvió filas.");

            return new TokEnergyGpResult
            {
                Pin = r["Pin"]?.ToString() ?? "-50098"
            };
        }



        #endregion

        #region Métodos de Registro de Transacciones

        // 𒄬 Registra solicitud completa de transacción con todos los parámetros HSM
        public async Task<RegistraSolicitudResult> RegistraSolicitudAsync(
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
            CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_RegistraSolicitud", cn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@idHsm", idHsm);
            cmd.Parameters.AddWithValue("@idHsmReg", idHsmReg);
            cmd.Parameters.AddWithValue("@idTransaccionSP", idTransaccionSP);
            cmd.Parameters.AddWithValue("@NitEmpresa", (object?)nitEmpresa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Proyecto", (object?)proyecto ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Funcionario", funcionario);
            cmd.Parameters.AddWithValue("@Medidor", medidor);
            cmd.Parameters.AddWithValue("@MeterPan", (object?)meterPan ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Class", @class);
            cmd.Parameters.AddWithValue("@SubClass", subClass);
            cmd.Parameters.AddWithValue("@Valor", valor);
            cmd.Parameters.AddWithValue("@Tid", tid);
            cmd.Parameters.AddWithValue("@Descripcion", descripcion);
            cmd.Parameters.AddWithValue("@Solicitud", (object?)solicitud ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Estandar", (object?)estandar ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SGC", (object?)sgc ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ano_Base", (object?)anoBase ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ti", ti);
            cmd.Parameters.AddWithValue("@Ktc", ktc);
            cmd.Parameters.AddWithValue("@Krn", krn);
            cmd.Parameters.AddWithValue("@Ken", ken);
            cmd.Parameters.AddWithValue("@Estandar_New", (object?)estandarNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SGC_New", (object?)sgcNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ano_Base_New", (object?)anoBaseNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ti_New", (object?)tiNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ktc_New", (object?)ktcNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Krn_New", (object?)krnNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ken_New", (object?)kenNew ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CodRespHsm", (object?)codRespHsm ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Respuesta", (object?)respuesta ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Pin", (object?)pin ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FechaSolicitud", (object?)fechaSolicitud ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FechaRespuesta", (object?)fechaRespuesta ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Incrementar", incrementar);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new InvalidOperationException("sp_RegistraSolicitud no devolvió filas.");

            return new RegistraSolicitudResult
            {
                CodError = r["CodError"]?.ToString() ?? "55999",
                Error = r["Error"]?.ToString() ?? "ERROR",
                IdTransaccion = Convert.ToInt32(r["idTransaccion"]),
                IdHsm = Convert.ToInt32(r["idHsm"]),
                IdHsmReg = Convert.ToInt32(r["idHsmReg"])
            };
        }



        // 𒄬 Actualiza transacción con la respuesta del HSM y resultado final
        public async Task<RegistraRespuestaResult> RegistraRespuestaAsync(
            int idTransaccionSp,
            string medidor,
            string @class,
            string subClass,
            string valor,
            string codError,
            string respuesta,
            string codRespHsm,
            string pin,
            CancellationToken ct)
        {
            await using var cn = new SqlConnection(_cs);
            await cn.OpenAsync(ct);

            await using var cmd = new SqlCommand("dbo.sp_RegistraRespuesta", cn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@idTransaccionSp", idTransaccionSp);
            cmd.Parameters.AddWithValue("@Medidor", medidor);
            cmd.Parameters.AddWithValue("@Class", @class);
            cmd.Parameters.AddWithValue("@SubClass", subClass);
            cmd.Parameters.AddWithValue("@Valor", valor);
            cmd.Parameters.AddWithValue("@CodError", (object?)codError ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Respuesta", (object?)respuesta ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CodRespHsm", (object?)codRespHsm ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Pin", (object?)pin ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new InvalidOperationException("sp_RegistraRespuesta no devolvió filas.");

            return new RegistraRespuestaResult
            {
                Error = r["ERROR"]?.ToString() ?? "ERROR"
            };
        }



        #endregion
    }
}
