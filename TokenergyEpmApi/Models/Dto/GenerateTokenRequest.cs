namespace TokenergyEpmApi.Models.Dto
{
    public class GenerateTokenRequest
    {
        // 🔹 Solo los campos que envía el cliente
        public string Nit { get; set; } = "";
        public string Proyecto { get; set; } = "";
        public string Funcionario { get; set; } = "";
        public string Serial { get; set; } = "";
        public int Clase { get; set; }
        public int SubClase { get; set; }
        public int Valor { get; set; }
        public string Descripcion { get; set; } = "";


    }
}