using System.Security.Cryptography.Pkcs;

namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public class AssignModuleRequest
    {
        public string Estandar { get; set; } = "STS6";
        public string Sgc { get; set; } = "600268";
        public string AnoBase { get; set; } = "1993";
        public char Tipo { get; set; } = 'V';
        public int SoportaTidRO { get; set; } = 1;
        public int Incrementar { get; set; } = 0;
    }
}
