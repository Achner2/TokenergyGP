namespace TokenergyEpmApi.Models.Entities
{
    public sealed class TokenAccessInfo
    {
        public string Error { get; init; } = "00000";
        public string MsgError { get; init; } = "OK";
        public string Funcionario { get; init; } = "";
        public string Nit { get; init; } = "";
        public string Proyecto { get; init; } = "";
    }
}
