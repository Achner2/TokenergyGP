namespace TokenergyEpmApi.Models.Dto.Transaccion
{
    public class HsmRegData
    {
        public int IdHsmReg { get; set; }
        public int Reg { get; set; }
        public int Krn { get; set; }
        public string Bdt { get; set; } = string.Empty;
        public int Ktc { get; set; }
        public int Ken { get; set; }
        public string Ea { get; set; } = string.Empty;
        public string Tct { get; set; } = string.Empty;
    }
}
