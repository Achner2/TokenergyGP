using TokenergyEpmApi.Utils.Enum;

namespace TokenergyEpmApi.Models.Entities
{
    public class MonitoringContext
    {
        public string TransactionId { get; set; }
        public string SessionId { get; set; }
        public string CorrelationId { get; set; }
        public string ServiceName { get; set; }
        public string OperationType { get; set; }
        public string Environment { get; set; }
        public string ApplicationVersion { get; set; }
        public int RetryAttempt { get; set; }
        public string RetryReason { get; set; }
        public string DeviceType { get; set; }
        public string DeviceModel { get; set; }
        public string DeviceLocation { get; set; }
        public string DeviceSerial { get; set; }
        public string FirmwareVersion { get; set; }
        public string NetworkSegment { get; set; }
        public string Country { get; set; }
        public string Region { get; set; }
        public string City { get; set; }
        public BusinessImpact BusinessImpact { get; set; }
        public decimal TransactionValue { get; set; }
        public string CustomerAffected { get; set; }
        public string[] Tags { get; set; }
    }
}
