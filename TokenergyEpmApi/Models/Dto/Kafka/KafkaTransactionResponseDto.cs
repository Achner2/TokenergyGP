namespace TokenergyEpmApi.Models.Dto.Kafka
{
    public class KafkaTransactionResponseDto
    {
        public string TransactionId { get; set; } = "";
        public string Serial { get; set; } = "";
        public string Host { get; set; } = "";
        public int Port { get; set; }
        public string Success { get; set; }
        public string Response { get; set; } = "";
        public string? Error { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public long GlobalCounter { get; set; }
        public int HsmCounter { get; set; }
        public string SerialHsm { get; set; } = string.Empty;
    }
}
