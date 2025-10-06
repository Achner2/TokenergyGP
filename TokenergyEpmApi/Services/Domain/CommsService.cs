using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Services.Abstractions;
using TokenergyEpmApi.Services.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using System.Collections.Generic;

namespace TokenergyEpmApi.Services.Domain
{
    public sealed class CommsService : ICommsService
    {
        private readonly ILogger<CommsService> _logger;
        private readonly RedisHsmService _redisHsmService;
        private readonly string _connectionString;
        private const int MAX_RETRY_ATTEMPTS = 3;

        public CommsService(
            ILogger<CommsService> logger,
            RedisHsmService redisHsmService,
            string connectionString)
        {
            _logger = logger;
            _redisHsmService = redisHsmService;
            _connectionString = connectionString;
        }



        // 𒄬 Selecciona el mejor HSM disponible y retorna información necesaria
        public async Task<(BoxStatusDto? hsm, string sReg, string verSts)?> SelectBestHsmAsync(
            string estandar = "STS",
            string sgc = "",
            string anoBase = "",
            char tipo = 'V',
            CancellationToken ct = default)
        {
            var allBoxes = (await _redisHsmService.GetAllBoxesAsync())
                .Where(b => b.Estado == '1' && b.FailureCount < 3)
                .GroupBy(b => b.SerialHsm)
                .Select(g => g.First())
                .ToList();

            if (!allBoxes.Any())
            {
                _logger.LogWarning("No hay HSMs activas en Redis.");
                return null;
            }

            var candidateBoxes = allBoxes
                .Where(b => tipo == 'A' || b.Tipo == tipo || b.Tipo == 'A')
                .ToList();

            BoxStatusDto? selectedBox = candidateBoxes
                .Where(b => b.TranDisponibles > 0 && b.HealthScore > 0.7)
                .Select(b => new
                {
                    Hsm = b,
                    Score = CalculateSimpleScore(b),
                })
                .OrderByDescending(x => x.Score)
                .FirstOrDefault()?.Hsm;

            if (selectedBox == null)
            {
                selectedBox = candidateBoxes
                    .Where(b => b.TranPendientes > 0)
                    .OrderBy(b => b.CicloTransacciones)
                    .ThenBy(b => b.TranCiclo)
                    .FirstOrDefault();

                if (selectedBox == null)
                {
                    selectedBox = candidateBoxes
                        .OrderBy(b => b.CicloTransacciones)
                        .ThenBy(b => b.TranCiclo)
                        .FirstOrDefault();

                    if (selectedBox != null)
                    {
                        _logger.LogWarning("Todas las HSMs tienen TranDisponibles=0. Se selecciona la menos cargada: {Serial}", selectedBox.SerialHsm);
                    }
                }
            }

            if (selectedBox != null)
            {
                _logger.LogInformation("HSM seleccionado: {Serial} (Ciclo: {Ciclo}, TranCiclo: {TranCiclo}, Disponibles: {Disponibles})",
                    selectedBox.SerialHsm, selectedBox.CicloTransacciones, selectedBox.TranCiclo, selectedBox.TranDisponibles);

                string sReg = await GetRegForSgcAsync(sgc, ct);
                if (string.IsNullOrEmpty(sReg))
                {
                    _logger.LogWarning("No se pudo obtener Reg para Sgc: {Sgc}. Usando valor por defecto: 1", sgc);
                    sReg = "1";
                }

                string verSts = await GetVerStsFromHsmAsync(selectedBox.SerialHsm, ct);
                if (string.IsNullOrEmpty(verSts))
                {
                    _logger.LogWarning("No se pudo obtener VerSts para SerialHsm: {Serial}. Usando valor por defecto: STS6", selectedBox.SerialHsm);
                    verSts = "STS6";
                }

                return (selectedBox, sReg, verSts);
            }

            return null;
        }







        // 𒄬 Obtiene el Reg asociado al SGC desde la base de datos
        private async Task<string> GetRegForSgcAsync(string sgc, CancellationToken ct)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                using var command = new SqlCommand(
                    @"SELECT TOP 1 R.Reg
                      FROM [HsmReg] R
                      INNER JOIN [Sgc] S ON R.idSgc = S.idSgc
                      INNER JOIN [Hsm] H ON R.idHsm = H.IdHsm
                      LEFT JOIN [HsmRegOper] RO ON R.idHsmReg = RO.IdHsmReg
                      WHERE S.Sgc = @Sgc
                      AND H.Estado = 0
                      AND (R.Estado = 0 OR R.Estado IS NULL)
                      AND (RO.Estado IS NULL OR RO.Estado IN (0, 2))
                      ORDER BY H.CicloTransacciones, H.TranCiclo, RO.FechaRespuesta",
                    connection);

                command.Parameters.AddWithValue("@Sgc", sgc ?? "600268");
                var result = await command.ExecuteScalarAsync(ct);
                return result?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar Reg para Sgc: {Message}", ex.Message);
                return string.Empty;
            }
        }







        // 𒄬 Obtiene el VerSts del HSM desde la base de datos
        private async Task<string> GetVerStsFromHsmAsync(string serialHsm, CancellationToken ct)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                using var command = new SqlCommand(
                    @"SELECT TOP 1 VerSts
                      FROM [dbo].[Hsm]
                      WHERE SerialHsm = @SerialHsm
                      AND Estado = 0",
                    connection);

                command.Parameters.AddWithValue("@SerialHsm", serialHsm);
                var result = await command.ExecuteScalarAsync(ct);
                return result?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar VerSts para SerialHsm: {SerialHsm} - {Message}", serialHsm, ex.Message);
                return string.Empty;
            }
        }







        // 𒄬 Actualiza contadores del HSM después de procesar transacción
        public async Task<long> ProcessHsmTransactionAsync(BoxStatusDto hsm)
        {
            if (hsm == null) throw new ArgumentNullException(nameof(hsm));

            var globalCount = await _redisHsmService.IncrementGlobalAsync();

            var newTranDisponibles = Math.Max(0, hsm.TranDisponibles - 1);
            var newTranPendientes = hsm.TranPendientes + 1;
            var newTranCiclo = hsm.TranCiclo + 1;
            var newCicloTransacciones = hsm.CicloTransacciones;

            if (newTranCiclo > hsm.TranMaximas)
            {
                newTranCiclo = 1;
                newCicloTransacciones++;
            }

            await _redisHsmService.UpdateBoxCountersAsync(
                hsm.SerialHsm,
                newTranCiclo,
                newTranDisponibles,
                newTranPendientes,
                newCicloTransacciones
            );

            _logger.LogDebug("Contadores procesados - HSM: {Serial}, Global: {Global}, Ciclo: {Ciclo}, Disponibles: {Disponibles}",
                hsm.SerialHsm, globalCount, newTranCiclo, newTranDisponibles);

            return globalCount;
        }







        // 𒄬 Calcula score simple para selección de HSM
        private double CalculateSimpleScore(BoxStatusDto hsm)
        {
            var capacityRatio = (double)hsm.TranDisponibles / Math.Max(hsm.TranMaximas, 1);
            var loadRatio = 1.0 - ((double)hsm.TranDisponibles / Math.Max(hsm.TranMaximas, 1));
            var cycleScore = 1.0 / Math.Max(hsm.CicloTransacciones, 1);
            var healthScore = hsm.HealthScore;
            return (capacityRatio * 0.4) + (loadRatio * 0.3) + (cycleScore * 0.2) + (healthScore * 0.1);
        }







        // 𒄬 Envía un mensaje al HSM con reintentos automáticos en caso de fallo
        public async Task<string> SendToHsmAsync(
            string host,
            int port,
            object message,
            bool isIpMessage,
            CancellationToken ct)
        {
            string lastError = string.Empty;
            List<string> failedHsms = new List<string>();

            for (int attempt = 1; attempt <= MAX_RETRY_ATTEMPTS; attempt++)
            {
                try
                {
                    _logger.LogInformation("Intento {Attempt}/{MaxAttempts} de envío a HSM {Host}:{Port}",
                        attempt, MAX_RETRY_ATTEMPTS, host, port);

                    string response = await SendToHsmInternalAsync(host, port, message, isIpMessage, ct);

                    if (response != "HSM_NO_RESPONSE")
                    {
                        _logger.LogInformation("Comunicación exitosa con HSM {Host}:{Port} en intento {Attempt}",
                            host, port, attempt);
                        return response;
                    }

                    lastError = "HSM no envió respuesta";
                    _logger.LogWarning("HSM {Host}:{Port} no respondió en intento {Attempt}", host, port, attempt);
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    _logger.LogError(ex, "Error en intento {Attempt}/{MaxAttempts} con HSM {Host}:{Port} - {Message}",
                        attempt, MAX_RETRY_ATTEMPTS, host, port, ex.Message);

                    await _redisHsmService.IncrementFailureCountAsync($"{host}:{port}");
                }

                if (attempt < MAX_RETRY_ATTEMPTS)
                {
                    failedHsms.Add($"{host}:{port}");

                    var alternativeHsm = await SelectAlternativeHsmAsync(failedHsms, ct);
                    if (alternativeHsm.HasValue)
                    {
                        host = alternativeHsm.Value.hsm.Host;
                        port = alternativeHsm.Value.hsm.Port;
                        _logger.LogInformation("Reintentando con HSM alternativo: {Host}:{Port}", host, port);
                    }
                    else
                    {
                        _logger.LogWarning("No hay HSMs alternativos disponibles. Esperando {Delay}ms antes del reintento {Attempt}",
                            1000 * attempt, attempt + 1);
                        await Task.Delay(1000 * attempt, ct);
                    }
                }
            }

            throw new Exception($"Error de comunicación después de {MAX_RETRY_ATTEMPTS} intentos. Último error: {lastError}");
        }







        // 𒄬 Realiza el envío real al HSM sin reintentos
        private async Task<string> SendToHsmInternalAsync(
            string host,
            int port,
            object message,
            bool isIpMessage,
            CancellationToken ct)
        {
            using var client = new System.Net.Sockets.TcpClient();

            try
            {
                var connectTask = client.ConnectAsync(host, port);
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(10), ct);

                if (await Task.WhenAny(connectTask, timeoutTask) == timeoutTask)
                {
                    throw new TimeoutException($"Timeout al conectar con HSM en {host}:{port}");
                }

                await connectTask;
                _logger.LogInformation("Conectado al HSM en {Host}:{Port}", host, port);

                using var stream = client.GetStream();
                stream.ReadTimeout = 30000;
                stream.WriteTimeout = 30000;

                byte[] dataToSend;

                if (isIpMessage)
                {
                    dataToSend = (byte[])message;
                    _logger.LogDebug("Enviando {Bytes} bytes (mensaje IP)", dataToSend.Length);
                }
                else
                {
                    string messageStr = message.ToString();
                    dataToSend = System.Text.Encoding.ASCII.GetBytes(messageStr);
                    _logger.LogDebug("Enviando mensaje ASCII: {Message} ({Bytes} bytes)",
                        messageStr, dataToSend.Length);
                }

                await stream.WriteAsync(dataToSend, 0, dataToSend.Length, ct);
                await stream.FlushAsync(ct);
                _logger.LogInformation("Mensaje enviado exitosamente ({Bytes} bytes)", dataToSend.Length);

                byte[] buffer = new byte[4096];
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct);

                if (bytesRead == 0)
                {
                    _logger.LogWarning("HSM cerró la conexión sin enviar respuesta");
                    return "HSM_NO_RESPONSE";
                }

                string response;
                if (isIpMessage)
                {
                    response = BitConverter.ToString(buffer, 0, bytesRead).Replace("-", "");
                    _logger.LogInformation("Respuesta IP recibida: {Response} ({Bytes} bytes)",
                        response, bytesRead);
                }
                else
                {
                    response = System.Text.Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    _logger.LogInformation("Respuesta ASCII recibida: {Response}", response);
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en comunicación con HSM {Host}:{Port} - {Message}",
                    host, port, ex.Message);
                throw;
            }
            finally
            {
                if (client.Connected)
                {
                    client.Close();
                }
            }
        }







        // 𒄬 Selecciona un HSM alternativo excluyendo los que han fallado
        private async Task<(BoxStatusDto hsm, string sReg, string verSts)?> SelectAlternativeHsmAsync(
            List<string> excludedHsms,
            CancellationToken ct)
        {
            var allBoxes = (await _redisHsmService.GetAllBoxesAsync())
                .Where(b => b.Estado == '1' && b.FailureCount < 3)
                .Where(b => !excludedHsms.Contains($"{b.Host}:{b.Port}"))
                .GroupBy(b => b.SerialHsm)
                .Select(g => g.First())
                .ToList();

            if (!allBoxes.Any())
            {
                _logger.LogWarning("No hay HSMs alternativas disponibles");
                return null;
            }

            var selectedBox = allBoxes
                .Where(b => b.TranDisponibles > 0 && b.HealthScore > 0.7)
                .Select(b => new
                {
                    Hsm = b,
                    Score = CalculateSimpleScore(b),
                })
                .OrderByDescending(x => x.Score)
                .FirstOrDefault()?.Hsm;

            if (selectedBox == null)
            {
                selectedBox = allBoxes
                    .OrderBy(b => b.CicloTransacciones)
                    .ThenBy(b => b.TranCiclo)
                    .FirstOrDefault();
            }

            if (selectedBox != null)
            {
                _logger.LogInformation("HSM alternativo seleccionado: {Serial} ({Host}:{Port})",
                    selectedBox.SerialHsm, selectedBox.Host, selectedBox.Port);

                string sReg = await GetRegForSgcAsync("", ct);
                string verSts = await GetVerStsFromHsmAsync(selectedBox.SerialHsm, ct);

                if (string.IsNullOrEmpty(sReg)) sReg = "1";
                if (string.IsNullOrEmpty(verSts)) verSts = "STS6";

                return (selectedBox, sReg, verSts);
            }

            return null;
        }
    }
}