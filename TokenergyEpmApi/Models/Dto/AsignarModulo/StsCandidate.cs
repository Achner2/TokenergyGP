namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public class StsCandidate
    {
        public HsmRow Hsm { get; init; } = default!;
        public HsmRegRow Reg { get; init; } = default!;
        public HsmRegOperRow? Oper { get; init; }
    }
}
