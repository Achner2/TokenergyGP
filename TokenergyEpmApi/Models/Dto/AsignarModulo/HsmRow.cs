namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public class HsmRow
    {
        public int IdHsm { get; set; }
        public string SerialHsm { get; set; } = "";
        public string VerSts { get; set; } = "";
        public char Tipo { get; set; } = 'A';
        public int Estado { get; set; } = 0;
        public string TipoComunica { get; set; } = "";
        public string Url { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 5000;
        public string Com { get; init; } = "";
        public string speed { get; init; } = "";
        public string Bits { get; init; } = "";
        public string Parity { get; init; } = "";
        public string StopBits { get; init; } = "";
        public int TimeOut { get; set; } = 1;
        public int CicloTransacciones { get; set; }
        public int TranCiclo { get; set; }
        public int TranDisponibles { get; set; } = 36;
        public int TranMaximas { get; set; } = 36;
        public int TranPendientes { get; set; }

    }
}
