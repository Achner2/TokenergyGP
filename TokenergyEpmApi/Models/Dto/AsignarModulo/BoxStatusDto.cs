namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public sealed class BoxStatusDto
    {
        public int IdHsm { get; set; }
        public string SerialHsm { get; set; } = "";
        public string Host { get; set; } = "";
        public int Port { get; set; }
        public char Estado { get; set; } = '0';
        public char Tipo { get; set; } = 'A';
        public string VerSts { get; set; } = "";

        public int TimeOut { get; set; }
        public int CicloTransacciones { get; set; }
        public int TranCiclo { get; set; }
        public int TranMaximas { get; set; }
        public int TranDisponibles { get; set; }
        public int TranPendientes { get; set; }

        public string Parametros =>
            $"1|{Host}|{Port}|||||";

        public double AverageResponseTime { get; set; } = 0;
        public DateTime LastUsed {  get; set; } = DateTime.MinValue;
        public int FailureCount { get; set; } = 0;
        public double HealthScore { get; set; } = 1.0;

    }
}
