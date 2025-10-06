namespace TokenergyEpmApi.Models.Entities
{
    public sealed class TidInfo
    {
        public string Serial { get; init; } = "";
        public int IdTids { get; init; }
        public int Tid { get; init; }
        public string AnoBase { get; init; } = "";
        public DateTime FechaTid { get; init; }
        public int Adicion { get; init; }
        public int SoportaTidRO { get; init; }
        public int? IdServicio { get; init; }  
        public string? CodServicio { get; init; }
        public string? Descripcion { get; init; }
    }
}
