namespace TokenergyEpmApi.Utils
{
    public class PayloadMetrics
    {
        public int SizeBytes { get; set; }
        public string ContentType { get; set; } // "text", "binary", "json", "xml"
        public string Encoding { get; set; }
        public string Checksum { get; set; }
        public bool IsEncrypted { get; set; }
        public bool IsCompressed { get; set; }
        public string[] DetectedProtocols { get; set; } = Array.Empty<string>();
    }
}
