namespace TokenergyEpmApi.Models.Dto.Kafka
{
    public class KafkaCountDto
    {
        public string TransactionId { get; set; }      
        public string Serial { get; set; }          
        public string SerialHsm { get; set; }          
        public long GlobalCount { get; set; }         
        public long HsmCount { get; set; }       
        public DateTimeOffset Timestamp { get; set; }
    }
}
