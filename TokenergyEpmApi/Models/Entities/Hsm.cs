using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TokenergyEpmApi.Models.Entities
{
    [Table("Hsm")]
    public class Hsm
    {
        [Key]
        public int IdHsm { get; set; }

        [Required, MaxLength(50)]
        public string SerialHsm { get; set; } = string.Empty;
        public int TranMaximas { get; set; } = 1000;   
        public int TranPendientes { get; set; } = 0; 
        public int TranDisponibles { get; set; } = 0; 
        public int TranCiclo { get; set; } = 0; 
        public int CicloTransacciones { get; set; } = 0; 
        public int Estado { get; set; } = 0; 
        public string? Descripcion { get; set; }
        public DateTime FechaCrea { get; set; } = DateTime.UtcNow;
        public DateTime FechaModifica { get; set; } = DateTime.UtcNow;
        public int TipoComunica { get; set; }
    }
}
