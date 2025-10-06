namespace TokenergyEpmApi.Models.Dto.Kafka
{
    public class KafkaOptions
    {
        public string BootstrapServers { get; set; } = "";
        public string TopicTransactions { get; set; } = "";
        public string TopicTransactionResponse { get; set; } = "";
        public string TopicTransactionCount { get; set; } = "";
        public string GroupId { get; set; } = "";
    }
}
