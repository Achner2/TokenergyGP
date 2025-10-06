using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Models.Dto.Rsp;
using TokenergyEpmApi.Services.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using System;
using System.Threading;
using System.Threading.Tasks;
using TokenergyEpmApi.Utils;
using System.Text;
using TokenergyEpmApi.Models.Entities;
using TokenergyEpmApi.Services.Infrastructure;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using TokenergyEpmApi.Models.Dto.Kafka;

namespace TokenergyEpmApi.Services.Domain
{
    public sealed class TokenService : ITokenService
    {
        private readonly ILogger<TokenService> _logger;
        private readonly ICommsService _commsService;
        private readonly string _connectionString;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IHsmRepository _hsmRepository;
        private readonly RedisHsmService _redisHsmService;
        private string communicationType;
        private readonly KafkaProducerService _kafkaProducerService;






        // 𒄬 Constructor del servicio de tokens
        public TokenService(ILogger<TokenService> logger, ICommsService commsService, string connectionString,
            ILoggerFactory loggerFactory, IHsmRepository hsmRepository, RedisHsmService redisHsmService, KafkaProducerService kafkaProducerService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _commsService = commsService ?? throw new ArgumentNullException(nameof(commsService));
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
            _hsmRepository = hsmRepository ?? throw new ArgumentNullException(nameof(hsmRepository));
            _redisHsmService = redisHsmService ?? throw new ArgumentNullException(nameof(redisHsmService));
            _kafkaProducerService = kafkaProducerService ?? throw new ArgumentNullException(nameof(_kafkaProducerService));
        }









        // 𒄬 Genera un token de forma asíncrona para un medidor específico
        public async Task<GenerateTokenResponse> GenerateAsync(GenerateTokenRequest req, CancellationToken ct)
        {
            _logger.LogInformation("Recibido medidor: {Serial}", req.Serial);
            try
            {
                // Obtener SGC
                string sgc = await ObtenerSgcDesdeBaseAsync(req.Serial, ct);
                if (string.IsNullOrEmpty(sgc))
                {
                    _logger.LogError("No se pudo determinar el SGC para Serial: {Serial}", req.Serial);
                    return new GenerateTokenResponse { Code = -1, Message = "No se pudo determinar el SGC", FechaProceso = DateTime.Now };
                }






                // Seleccionar HSM
                var hsmResult = await _commsService.SelectBestHsmAsync(sgc: sgc, ct: ct);
                if (hsmResult == null)
                {
                    _logger.LogError("No se pudo seleccionar un HSM para SGC: {Sgc}", sgc);
                    return new GenerateTokenResponse { Code = -1, Message = "ERROR HSM NO DISPONIBLE", FechaProceso = DateTime.Now };
                }
                var (hsm, sReg, verSts) = hsmResult.Value;





                // Generar MeterPan y otros parámetros
                string sEA = verSts.Contains("STS") ? "7" : "11";
                string meterPan = GenerarMeterPan(req.Serial, out string error);
                if (!error.StartsWith("OK"))
                {
                    _logger.LogError("Error al generar MeterPan: {Error}", error);
                    Console.WriteLine($"\nERROR: {error}\n");
                    return new GenerateTokenResponse { Code = -1, Message = error, FechaProceso = DateTime.Now };
                }





                int sTransferAmount = (req.SubClase == 2) ? (int)(Convert.ToDouble(req.Valor) * 0.1) : (int)req.Valor;
                var (sTI, sTCT) = await ObtenerTIyTCTDesdeBaseAsync(req.Serial, ct);
                if (string.IsNullOrEmpty(sTI) || string.IsNullOrEmpty(sTCT))
                {
                    _logger.LogWarning("No se pudo determinar sTI o sTCT para Serial: {Serial}, usando '1' como predeterminado", req.Serial);
                    sTI = string.IsNullOrEmpty(sTI) ? "1" : sTI.TrimStart('0');
                    sTCT = string.IsNullOrEmpty(sTCT) ? "1" : sTCT.TrimStart('0');
                }
                else
                {
                    sTI = sTI.TrimStart('0');
                    sTCT = sTCT.TrimStart('0');
                }




                long sTid = CalculateSTid();
                var sts6Logger = _loggerFactory.CreateLogger<STS6>();
                var sts6 = new STS6(sts6Logger);
                Hsm hsmDetails = await _hsmRepository.GetByIdAsync(hsm.IdHsm, ct);
                if (hsmDetails == null)
                {
                    _logger.LogError("No se encontraron detalles del HSM con IdHsm: {IdHsm}", hsm.IdHsm);
                    return new GenerateTokenResponse { Code = -1, Message = "HSM no encontrado", FechaProceso = DateTime.Now };
                }




                // Generar mensaje STS6
                string sMensajeOut;
                string sErrorSTS6;
                string sMeterPanSTS6;
                byte bResp;
                byte[] bMenResp = null;

                switch (req.Clase)
                {
                    case 0:
                        bResp = sts6.TKE_Clase0(
                            sSubClase: req.SubClase.ToString(), sReg: sReg, sSerial: req.Serial, sTI: sTI, sEA: sEA,
                            sTCT: sTCT, sTransferAmount: sTransferAmount.ToString(), sTid: sTid.ToString(),
                            sMeterPan: out sMeterPanSTS6, sMensajeOut: out sMensajeOut, sError: out sErrorSTS6);
                        break;
                    case 2:
                        bResp = sts6.TKE_Clase2a(
                            sSubClase: req.SubClase.ToString(), sReg: sReg, sSerial: req.Serial, sTI: sTI, sEA: sEA,
                            sTCT: sTCT, sTransferAmount: sTransferAmount.ToString(), sTid: sTid.ToString(),
                            sMeterPan: out sMeterPanSTS6, sMensajeOut: out sMensajeOut, sError: out sErrorSTS6);
                        break;
                    default:
                        bResp = sts6.TKE_Clase(
                            sClase: req.Clase.ToString(), sSubClase: req.SubClase.ToString(), sReg: sReg, sSerial: req.Serial,
                            sTI: sTI, sEA: sEA, sTCT: sTCT, sTransferAmount: sTransferAmount.ToString(), sTid: sTid.ToString(),
                            sMeterPan: out sMeterPanSTS6, sMensajeOut: out sMensajeOut, sError: out sErrorSTS6);
                        break;
                }

                bool isIpMessage = hsmDetails.TipoComunica == 1;
                communicationType = isIpMessage ? "IP" : "COMMS";
                if (isIpMessage)
                {
                    bMenResp = sts6.MensajeIP(sMensajeOut);
                }
                else
                {
                    bMenResp = Encoding.ASCII.GetBytes(sMensajeOut);
                }

                Console.WriteLine($"\n______________________________________________________");
                Console.WriteLine(" MENSAJE OUT GENERADO POR STS6");
                Console.WriteLine($" sMensajeOut: {sMensajeOut}");
                Console.WriteLine("______________________________________________________\n");

                if (isIpMessage)
                {
                    string mensajeOutIpString = BitConverter.ToString(bMenResp).Replace("-", "");
                    Console.WriteLine($"\n______________________________________________________");
                    Console.WriteLine(" MENSAJE IP");
                    Console.WriteLine($" MensajeOutIp: {mensajeOutIpString}");
                    Console.WriteLine($" Tamaño: {bMenResp.Length} bytes");
                    Console.WriteLine("______________________________________________________\n");
                }

                if (bResp != 0 || !sErrorSTS6.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogError("Error en STS6: {Error}", sErrorSTS6);
                    Console.WriteLine($"\n*** ERROR STS6: {sErrorSTS6} ***\n");
                    return new GenerateTokenResponse { Code = bResp, Message = sErrorSTS6, FechaProceso = DateTime.Now };
                }

                string infoGenerada = $"sClase: {req.Clase} | sSubClase: {req.SubClase} | sSerial: {req.Serial} | sMeterPan: {meterPan} | " +
                                      $"Valor Recarga: {req.Valor} | SGC: {sgc} | sReg: {sReg} | sEA: {sEA} | sTransferAmount: {sTransferAmount} | " +
                                      $"sTid: {sTid} | sError: {sErrorSTS6} | sTI: {sTI} | sTCT: {sTCT} | sMensajeOut: {sMensajeOut} | HSM: {hsm.SerialHsm} | Host: {hsm.Host}:{hsm.Port}";

                // 𒄬 Publicar solicitud en Kafka
                var transactionDto = new KafkaTransactionDto
                {
                    TransactionId = Guid.NewGuid().ToString(),
                    IdHsm = hsm.IdHsm,
                    SerialHsm = hsm.SerialHsm,
                    Host = hsm.Host,
                    Port = hsm.Port,
                    Estado = "PENDING",
                    Timestamp = DateTimeOffset.Now,
                    Payload = isIpMessage ? BitConverter.ToString(bMenResp).Replace("-", "") : sMensajeOut,
                    GlobalCounter = 0, // Se actualizará en KafkaProducerService
                    HsmCounter = hsm.TranCiclo
                };

                bool publishedRequest = await _kafkaProducerService.PublishTransactionRequestAsync(transactionDto);
                if (!publishedRequest)
                {
                    _logger.LogError("No se pudo publicar la solicitud en Kafka para TransactionId: {TransactionId}", transactionDto.TransactionId);
                    return new GenerateTokenResponse { Code = -1, Message = "Error al publicar solicitud en Kafka", FechaProceso = DateTime.Now };
                }

                // Enviar mensaje al HSM
                string responseFromHsm;
                try
                {
                    Console.WriteLine($"\n______________________________________________________");
                    Console.WriteLine(" MENSAJE ENVIANDO AL HSM");
                    Console.WriteLine($" HSM: {hsm.SerialHsm}");
                    Console.WriteLine($" Host: {hsm.Host}:{hsm.Port}");
                    Console.WriteLine($" Tipo Comunicación: {communicationType}");
                    if (isIpMessage)
                    {
                        string mensajeHex = BitConverter.ToString(bMenResp).Replace("-", "");
                        Console.WriteLine($" Mensaje: {mensajeHex}");
                        Console.WriteLine($" Tamaño: {bMenResp.Length} bytes");
                        Console.WriteLine("______________________________________________________\n");
                        _logger.LogInformation("Enviando MensajeOutIp al HSM {Serial} en {Host}:{Port}", hsm.SerialHsm, hsm.Host, hsm.Port);
                        responseFromHsm = await _commsService.SendToHsmAsync(
                            host: hsm.Host, port: hsm.Port, message: bMenResp, isIpMessage: true, ct: ct);
                    }
                    else
                    {
                        Console.WriteLine($" Mensaje: {sMensajeOut}");
                        Console.WriteLine($" Tamaño: {sMensajeOut.Length} caracteres");
                        Console.WriteLine("______________________________________________________\n");
                        _logger.LogInformation("Enviando sMensajeOut al HSM {Serial} en {Host}:{Port}", hsm.SerialHsm, hsm.Host, hsm.Port);
                        responseFromHsm = await _commsService.SendToHsmAsync(
                            host: hsm.Host, port: hsm.Port, message: sMensajeOut, isIpMessage: false, ct: ct);
                    }

                    _logger.LogInformation("Respuesta del HSM: {Response}", responseFromHsm);
                    Console.WriteLine($"\n______________________________________________________");
                    Console.WriteLine(" RESPUESTA DEL HSM");
                    Console.WriteLine($" {responseFromHsm}");
                    Console.WriteLine("______________________________________________________\n");

                    // 𒄬 Publicar respuesta en Kafka
                    var responseDto = new KafkaTransactionResponseDto
                    {
                        TransactionId = transactionDto.TransactionId,
                        Serial = req.Serial,
                        SerialHsm = hsm.SerialHsm,
                        Host = hsm.Host,
                        Port = hsm.Port,
                        Success = string.IsNullOrEmpty(responseFromHsm) ? "FALSE" : "TRUE",
                        Response = responseFromHsm,
                        Error = string.IsNullOrEmpty(responseFromHsm) ? "No response from HSM" : null,
                        Timestamp = DateTimeOffset.Now,
                        GlobalCounter = transactionDto.GlobalCounter, // Usar el contador asignado en la solicitud
                        HsmCounter = hsm.TranCiclo + 1
                    };

                    bool publishedResponse = await _kafkaProducerService.PublishTransactionResponseAsync(responseDto);
                    if (!publishedResponse)
                    {
                        _logger.LogError("No se pudo publicar la respuesta en Kafka para TransactionId: {TransactionId}", responseDto.TransactionId);
                        // No fallar aquí, continuar con el flujo
                    }

                    // Actualizar contadores en Redis
                    var box = await _redisHsmService.GetBoxAsync(hsm.SerialHsm) ?? new BoxStatusDto
                    {
                        SerialHsm = hsm.SerialHsm,
                        TranCiclo = hsm.TranCiclo,
                        TranDisponibles = hsm.TranDisponibles,
                        TranPendientes = hsm.TranPendientes,
                        CicloTransacciones = hsm.CicloTransacciones
                    };

                    await _redisHsmService.UpdateBoxCountersAsync(
                        serialHsm: hsm.SerialHsm,
                        tranCiclo: box.TranCiclo + 1,
                        tranDisponibles: Math.Max(0, box.TranDisponibles - 1),
                        tranPendientes: box.TranPendientes + 1,
                        cicloTransacciones: box.CicloTransacciones);

                    _logger.LogInformation("Contadores actualizados para HSM {Serial} después de transacción", hsm.SerialHsm);

                    // 𒄬 Publicar contadores en Kafka
                    long globalCount = await _redisHsmService.IncrementGlobalAsync();
                    var countDto = new KafkaCountDto
                    {
                        TransactionId = transactionDto.TransactionId,
                        Serial = req.Serial,
                        SerialHsm = hsm.SerialHsm,
                        GlobalCount = globalCount,
                        HsmCount = box.TranCiclo + 1,
                        Timestamp = DateTimeOffset.Now
                    };

                    bool publishedCount = await _kafkaProducerService.PublishCountAsync(countDto);
                    if (!publishedCount)
                    {
                        _logger.LogError("No se pudo publicar el contador en Kafka para TransactionId: {TransactionId}", countDto.TransactionId);
                        // No fallar aquí, continuar con el flujo
                    }

                    _logger.LogInformation("Contador global incrementado a: {Count} para transacción exitosa con HSM {Serial}", globalCount, hsm.SerialHsm);
                    infoGenerada += $" | RespuestaHSM: {responseFromHsm} | ContadorGlobal: {globalCount}";

                    return new GenerateTokenResponse
                    {
                        Code = 0,
                        Message = infoGenerada,
                        FechaProceso = DateTime.Now,
                        Token = sMensajeOut,
                        MensajeOutIp = isIpMessage ? bMenResp : null
                    };
                }
                catch (Exception exHsm)
                {
                    _logger.LogError(exHsm, "Error al enviar mensaje al HSM: {Message}", exHsm.Message);
                    Console.WriteLine($"\n______________________________________________________");
                    Console.WriteLine(" ERROR AL COMUNICARSE CON HSM");
                    Console.WriteLine($" {exHsm.Message}");
                    Console.WriteLine("______________________________________________________\n");

                    // 𒄬 Publicar respuesta de error en Kafka
                    var errorResponseDto = new KafkaTransactionResponseDto
                    {
                        TransactionId = transactionDto.TransactionId,
                        Serial = req.Serial,
                        SerialHsm = hsm.SerialHsm,
                        Host = hsm.Host,
                        Port = hsm.Port,
                        Success = "FALSE",
                        Response = null,
                        Error = exHsm.Message,
                        Timestamp = DateTimeOffset.Now,
                        GlobalCounter = transactionDto.GlobalCounter,
                        HsmCounter = hsm.TranCiclo
                    };

                    await _kafkaProducerService.PublishTransactionResponseAsync(errorResponseDto);

                    return new GenerateTokenResponse
                    {
                        Code = -1,
                        Message = $"Error de comunicación con HSM: {exHsm.Message}",
                        FechaProceso = DateTime.Now
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado: {Message}", ex.Message);
                Console.WriteLine($"\nEXCEPCION: {ex.Message}\n");
                return new GenerateTokenResponse { Code = -1, Message = $"Error interno: {ex.Message}", FechaProceso = DateTime.Now };
            }
        }







        // 𒄬 Genera el MeterPan a partir del serial del medidor
        private string GenerarMeterPan(string serial, out string error)
        {
            error = "OK";
            string meterPan = string.Empty;
            serial = serial?.Replace(" ", "") ?? string.Empty;
            _logger.LogInformation("Procesando serial: '{Serial}' (Longitud: {Len})", serial, serial.Length);

            try
            {
                switch (serial.Length)
                {
                    case 11:
                        if (!ValidarLuhn(serial))
                        {
                            error = "ERROR: LUHN digit error - Serial de 11 digitos invalido";
                            _logger.LogError("{Error}", error);
                            return string.Empty;
                        }
                        meterPan = "600727" + serial;
                        char luhnDigit = CalcularDigitoLuhn(meterPan);
                        meterPan += luhnDigit;
                        _logger.LogInformation("MeterPan generado (11->18): {MeterPan}", meterPan);
                        break;

                    case 13:
                        if (!ValidarLuhn(serial))
                        {
                            error = "ERROR: LUHN digit error - Serial de 13 digitos invalido";
                            _logger.LogError("{Error}", error);
                            return string.Empty;
                        }
                        meterPan = "0000" + serial;
                        luhnDigit = CalcularDigitoLuhn(meterPan);
                        meterPan += luhnDigit;
                        _logger.LogInformation("MeterPan generado (13->18): {MeterPan}", meterPan);
                        break;

                    case 18:
                        int startPos = serial.StartsWith("600727") ? 6 : (serial.StartsWith("0000") ? 4 : -1);
                        if (startPos == -1)
                        {
                            error = "ERROR: Serial de 18 digitos no comienza con '600727' ni '0000'";
                            _logger.LogError("{Error}", error);
                            return string.Empty;
                        }
                        int length = serial.StartsWith("600727") ? 11 : 13;
                        string extractedSerial = serial.Substring(startPos, length);
                        if (!ValidarLuhn(extractedSerial) || !ValidarLuhn(serial))
                        {
                            error = "ERROR: LUHN digit error - Serial o MeterPan invalido";
                            _logger.LogError("{Error} (Serial extraido: {Extracted})", error, extractedSerial);
                            return string.Empty;
                        }
                        meterPan = serial;
                        _logger.LogInformation("MeterPan validado (18 digitos): {MeterPan}", meterPan);
                        break;

                    default:
                        error = $"ERROR: Longitud de serial incorrecta ({serial.Length}). Debe ser 11, 13 o 18 digitos";
                        _logger.LogError("{Error}", error);
                        return string.Empty;
                }

                return meterPan;
            }
            catch (Exception ex)
            {
                error = $"ERROR: Excepcion al generar MeterPan - {ex.Message}";
                _logger.LogError(ex, "{Error}", error);
                return string.Empty;
            }
        }








        // 𒄬 Obtiene el SGC del medidor desde la base de datos
        private async Task<string> ObtenerSgcDesdeBaseAsync(string serial, CancellationToken ct)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                using var command = new SqlCommand("SELECT TOP 1 COALESCE(SGC_New, SGC) AS Sgc FROM [Tokenergy_gp].[dbo].[Medidores] WHERE Serial = @Serial", connection);
                command.Parameters.AddWithValue("@Serial", serial);
                var result = await command.ExecuteScalarAsync(ct);
                return result?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar SGC para Serial {Serial}: {Message}", serial, ex.Message);
                return string.Empty;
            }
        }







        // 𒄬 Obtiene los valores TI y TCT del medidor desde la base de datos
        private async Task<(string sTI, string sTCT)> ObtenerTIyTCTDesdeBaseAsync(string serial, CancellationToken ct)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                using var command = new SqlCommand("SELECT TOP 1 TI, TCT FROM [Tokenergy_gp].[dbo].[Medidores] WHERE Serial = @Serial", connection);
                command.Parameters.AddWithValue("@Serial", serial);
                using var reader = await command.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    string sTI = reader["TI"]?.ToString() ?? string.Empty;
                    string sTCT = reader["TCT"]?.ToString() ?? string.Empty;
                    return (sTI, sTCT);
                }
                return (string.Empty, string.Empty);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar TI y TCT para Serial {Serial}: {Message}", serial, ex.Message);
                return (string.Empty, string.Empty);
            }
        }







        // 𒄬 Calcula el identificador de transacción basado en minutos desde 2014
        private long CalculateSTid()
        {
            var baseDate = new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var currentDate = DateTime.UtcNow.ToUniversalTime().AddHours(-4);
            var timeSpan = currentDate - baseDate;
            return (long)timeSpan.TotalMinutes;
        }







        // 𒄬 Valida un número usando el algoritmo de Luhn
        private bool ValidarLuhn(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            int sum = 0;
            bool alternate = false;
            for (int i = value.Length - 1; i >= 0; i--)
            {
                if (!char.IsDigit(value[i]))
                    return false;
                int digit = value[i] - '0';
                if (alternate)
                {
                    digit *= 2;
                    if (digit > 9) digit -= 9;
                }
                sum += digit;
                alternate = !alternate;
            }
            bool isValid = (sum % 10) == 0;
            _logger.LogDebug("LUHN para '{Value}': {Result} (suma={Sum})", value, isValid ? "VALIDO" : "INVALIDO", sum);
            return isValid;
        }







        // 𒄬 Calcula el dígito de verificación Luhn para un valor base
        private char CalcularDigitoLuhn(string baseValue)
        {
            for (int digit = 0; digit <= 9; digit++)
            {
                string testValue = baseValue + digit;
                if (ValidarLuhn(testValue))
                {
                    _logger.LogDebug("Digito LUHN calculado: {Digit}", digit);
                    return (char)('0' + digit);
                }
            }
            _logger.LogWarning("No se pudo calcular digito LUHN");
            return '0';
        }
    }
}