namespace TokenergyEpmApi.Models.Dto
{
    public record RegistraRespuestaRequest(
         int IdTransaccionSp,
         string Medidor,
         string Class,
         string SubClass,
         string Valor,
         string? CodError,
         string? Respuesta,
         string? CodRespHsm,
         string? Pin
     );
}
