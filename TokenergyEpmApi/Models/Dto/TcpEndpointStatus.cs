namespace TokenergyEpmApi.Models.Dto
{
    public sealed record TcpEndpointStatus
    (
        string Host, int Port, bool Enabled, bool IsConnected,
        string? LastError, DateTimeOffset? LastConnectedAt
    );
}
