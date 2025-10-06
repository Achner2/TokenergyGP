using TokenergyEpmApi.Utils;
using TokenergyEpmApi.Utils.Enum;

namespace TokenergyEpmApi.Models.Dto
{

    //❂Monitoreo de la data dashboard
    public class MonitoringData
    {
        public string TransactionId { get; set; }
        public string SessionId { get; set; }
        public string CorrelationId { get; set; }

        //❂Contexto de las reglas de negocio
        public string ServiceName { get; set; }
        public string OperationType { get; set; }
        public string Environment { get; set; }
        public string ApplicationVersion { get; set; }
        public int RetryAttempt { get; set; } = 0;
        public string RetryReason { get; set; }


        //❂ Categoia de performance
        public PerformanceCategory PerformanceRating { get; set; }
        public string PerformanceNotes { get; set; }


        //informacion del equipo
        public string DeviceType { get; set; }
        public string DeviceModel { get; set; }
        public string DeviceLocation { get; set; }
        public string DeviceSerial { get; set; }
        public string FirmwareVersion { get; set; }


        //❂ Topologia de la conexion
        public string NetworkSegment { get; set; } // "lan", "wan", "vpn"
        public string RouterHop { get; set; } // Si pasas por routers específicos
        public bool IsLocalNetwork { get; set; }
        public string ISP { get; set; }


        //❂ Contexto Geografico
        public string Country { get; set; }
        public string Region { get; set; }
        public string City { get; set; }
        public string TimeZone { get; set; }


        //❂ analiticas del payload
        public PayloadMetrics RequestPayload { get; set; } = new();
        public PayloadMetrics ResponsePayload { get; set; } = new();


        //❂ Categorizacion de Errores
        public ErrorCategory ErrorCategory { get; set; }
        public string ErrorSource { get; set; }
        public bool IsKnownIssue { get; set; }
        public string TroubleshootingNotes { get; set; }


        //❂ impacto monetario (si es necesario*)
        public BusinessImpact Impact { get; set; }
        public decimal TransactionValue { get; set; } 
        public string CustomerAffected { get; set; }


        //❂ flags de monitoreo
        public bool RequiresAlert { get; set; }
        public AlertSeverity AlertLevel { get; set; }
        public string[] Tags { get; set; } = Array.Empty<string>();
        public Dictionary<string, object> CustomMetrics { get; set; } = new();


    }
}
