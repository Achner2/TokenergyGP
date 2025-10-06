using TokenergyEpmApi.Utils.Enum;

namespace TokenergyEpmApi.Models.Dto
{
    public sealed record ConnectionEvent(
        string Host,
        int Port,
        ConnectionEventType Type,
        DateTimeOffset At,
        int Attempt,
        int? BackoffMs,
        int? ConnectionTimeMs,
        string? ResolvedRemoteIp,
        string? LocalIp,
        int? LocalPort,
        string? Error
    );
}
