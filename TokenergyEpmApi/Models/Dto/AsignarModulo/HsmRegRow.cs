namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public class HsmRegRow
    {
        public int IdHsmReg { get; init; }
        public int IdHsm { get; init; }
        public int IdSgc { get; init; }
        public int Reg { get; init; } = 1;
        public int Krn { get; init; } = 1;
        public string Bdt { get; init; } = "1993";
        public int Estado { get; init; } = 0;
    }
}
