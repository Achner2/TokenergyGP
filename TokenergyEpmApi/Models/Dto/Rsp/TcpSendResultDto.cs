namespace TokenergyEpmApi.Models.Dto.Rsp
{
    public record TcpSendResultDto(
      bool Success, string? Error, string Remote, int Port, DateTimeOffset At,
      string ResponseBase64, string ResponseHex);
}
