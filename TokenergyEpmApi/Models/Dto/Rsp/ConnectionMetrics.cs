using Confluent.Kafka;
using TokenergyEpmApi.Utils.Enum;

namespace TokenergyEpmApi.Models.Dto.Rsp
{

    //❂Metricas de conexion utiles para el usuario
    public class ConnectionMetrics
    {
        //❂Informacion de la conexion
        public string ResolvedRemoteIp { get; set; }
        public string LocalEndpoint { get; set; }
        public int LocalPort { get; set; }


        //❂Metricas de tiempo
        public TimeSpan ConnectionTime { get; set; }
        public TimeSpan DataTransferTime { get; set; }
        public TimeSpan TotalOperationTime { get; set; }
        public DateTimeOffset ConnectionEstablished { get; set; }
        public DateTimeOffset FirstByteReceived { get; set; }
        public DateTimeOffset LastByteReceived { get; set; }


        //❂Metricas de transferencia de datos
        public int BytesSent { get; set; }
        public int BytesReceived { get; set; }
        public double TransferRate { get; set; }
        public int ReadCycles { get; set; }


        //❂ Estado de la conexion
        public ConnectionEndType EndType { get; set; }
        public TimeSpan ActualQuietWindow { get; set; }
        public bool DataAvailableAtEnd { get; set; }


        //❂Deteccion de Protocolo(Opcional)
        public string DetectedProtocol { get; set; }
        public string ResponsePattern { get; set; }
        public string ResponseChecksum { get; set; }


    }
}
