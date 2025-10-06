namespace TokenergyEpmApi.Models.Dto.Kafka
{
    public sealed class KafkaTransactionDto
    {
        public string TransactionId { get; set; } = Guid.NewGuid().ToString();
        public int IdHsm { get; set; }
        public string SerialHsm { get; set; } = "";
        public string Host { get; set; } = "";
        public int Port { get; set; }
        public string Estado { get; set; } = "PENDING"; // PENDING, SENT, FAILED
        public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
        public string Response {  get; set; }
        public string Payload { get; set; } = "";
        public long GlobalCounter { get; set; }
        public long HsmCounter { get; set; }


    }
}
