using TokenergyEpmApi.Models.Dto;

public class GenerateTokenResponse
{
    public int Code { get; set; }
    public string Message { get; set; }
    public DateTime FechaProceso { get; set; }
    public string Token { get; set; }
    public byte[] MensajeOutIp { get; set; }

}
