namespace TokenergyEpmApi.Models.Dto.Transaccion
{
    public class DatosMedidor
    {
        public string Medidor { get; set; } = string.Empty;
        public string MeterPan { get; set; } = string.Empty;
        public string Ti { get; set; } = string.Empty;
        public string EA { get; set; } = string.Empty;
        public string TCT { get; set; } = string.Empty;
        public string Estandar { get; set; } = string.Empty;
        public string Sgc { get; set; } = string.Empty;
        public string AnoBase { get; set; } = string.Empty;
        public string NitEmpresa { get; set; } = string.Empty;
        public int IdSgc { get; set; }
        public int Estado { get; set; }
        public string MeterPanVerSts { get; set; } = string.Empty;
    }
}
