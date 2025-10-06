namespace TokenergyEpmApi.Models.Entities
{
    public class HsmRegOper
    {
        public int Id { get; set; }
        public int HsmId { get; set; }
        public string TransactionId { get; set; } = string.Empty;
        public DateTime FechaSolicitud { get; set; }
        public DateTime? FechaRespuesta { get; set; }
        public string Estado { get; set; } = "PENDING";
        public string Payload { get; set; } = string.Empty;
    }
}
