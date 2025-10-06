namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public sealed class AssignModuleResult
    {
        public string ERROR { get; set; } = "OK";
        public string SerialHsm { get; set; } = "";
        public int idHsm { get; set; } = -1;
        public int idHsmReg { get; set; } = -1;
        public int Reg { get; set; } = -1;
        public int Krn { get; set; } = -1;
        public string VerSts { get; set; } = "";
        public string Parametros { get; set; } = "";

        // 🔹 NUEVAS propiedades
        public string Host { get; set; } = "";
        public int Port { get; set; } = 0;

        public int CicloTransacciones { get; set; }
        public int TranCiclo { get; set; }
        public int TranMaximas { get; set; } = 36;
        public int TranDisponibles { get; set; } = 36;
        public int TranPendientes { get; set; }
    }

}
