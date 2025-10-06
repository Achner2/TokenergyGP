namespace TokenergyEpmApi.Models.Entities
{
    public sealed class ClientConfig
    {
        public string ClientId { get; init; } = "DEFAULT";
        public string Sgc { get; init; } = "";
        public int BaseYear { get; init; }
        public int StsVersion { get; init; } // 4 o 6
    }
}
