namespace TokenergyEpmApi.Utils
{
    //𒄬 estructura de la respuesta Tcp
    public class TcpResult
    {
        public bool Success { get; init;}
        public byte[] Response { get; init;}
        public string? Error { get; init;}
        public string Remote { get; init; } = "";
        public int Port { get; init;}
        public System.DateTimeOffset At {  get; init; } = System.DateTimeOffset.UtcNow;
    }
}
