namespace TokenergyEpmApi.Models.Dto.AsignarModulo
{
    public class HsmRegOperRow
    {
        public int IdHsmRegOper { get; init; }
        public int IdHsmReg { get; init; }
        public int? Estado { get; set; }
        public DateTime? FechaRespuesta { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public DateTime FechaTimeout { get; set; }

    }
}
