namespace TokenergyEpmApi.Models.Entities
{
    public sealed class RegistraSolicitudResult
    {
        public string CodError { get; init; } = "00000";
        public string Error { get; init; } = "OK";
        public int IdTransaccion { get; init; }    // El SP devuelve idTransaccion o idTransaccionSP; usa el correcto
        public int IdHsm { get; init; }
        public int IdHsmReg { get; init; }
    }
}
