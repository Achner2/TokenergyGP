using System.Text.Json.Serialization;
using TokenergyEpmApi.Controllers;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using TokenergyEpmApi.Models.Dto.Kafka;
using TokenergyEpmApi.Models.Dto.Rsp;
using TokenergyEpmApi.Models.Entities;

namespace TokenergyEpmApi.Utils
{
    // 𒄬 Configuración de generación de código fuente para JSON
    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]



    // 𒄬 DTOs relacionados con generación y respuesta de tokens
    [JsonSerializable(typeof(GenerateTokenRequest))]
    [JsonSerializable(typeof(GenerateTokenResponse))]
    [JsonSerializable(typeof(RegistraRespuestaRequest))]
    [JsonSerializable(typeof(RegistraRespuestaResult))]
    [JsonSerializable(typeof(RegistraSolicitudRequest))]
    [JsonSerializable(typeof(RegistraSolicitudResult))]



    // 𒄬 DTOs de control y validación
    [JsonSerializable(typeof(PingDto))]
    [JsonSerializable(typeof(MeterExistsDto))]
    [JsonSerializable(typeof(ErrorDto))]
    [JsonSerializable(typeof(Microsoft.AspNetCore.Mvc.ValidationProblemDetails))]



    // 𒄬 Configuración de cliente y acceso
    [JsonSerializable(typeof(ClientConfig))]
    [JsonSerializable(typeof(TidInfo))]
    [JsonSerializable(typeof(TokenAccessInfo))]
    [JsonSerializable(typeof(TokEnergyGpResult))]



    // 𒄬 Comunicación TCP y resultados
    [JsonSerializable(typeof(SendDto))]
    [JsonSerializable(typeof(TcpSendResultDto))]
    [JsonSerializable(typeof(TcpEndpointStatus))]
    [JsonSerializable(typeof(byte[]))]



    // 𒄬 Estado y configuración de cajas
    [JsonSerializable(typeof(BoxStatusDto))]
    [JsonSerializable(typeof(List<BoxStatusDto>))]
    [JsonSerializable(typeof(UpdateEndpointDto))]



    // 𒄬 Asignación de módulos
    [JsonSerializable(typeof(AssignModuleRequest))]
    [JsonSerializable(typeof(AssignModuleResult))]



    // 𒄬 Mensajería Kafka
    [JsonSerializable(typeof(KafkaTransactionDto))]
    [JsonSerializable(typeof(KafkaTransactionResponseDto))]
    [JsonSerializable(typeof(KafkaCountDto))]





    // 𒄬 Contexto JSON parcial de la aplicación
    internal partial class AppJsonContext : JsonSerializerContext { }
}
