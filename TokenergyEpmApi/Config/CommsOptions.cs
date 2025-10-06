namespace TokenergyEpmApi.Config
{


    //❂Opciones de comunicacion tcp
    public class CommsOptions
    {
        //❂ Timeout total para la conexion
        public int DefaultTimeOutMs { get; set; } = 8000;

        //❂ Ventana de silecio, para conciderar que ya no llegan mas bytes
        public int ReceiveUntilQuietMs { get; set; } = 200;

        //❂ Tamaño de bufer para lecturas de stream de red
        public int ReceiveBufferBytes { get; set; } = 4096;


        //Propiedades de la conexion
        public bool AutoConnect { get; set; } = true;
        public string DefaultHost { get; set; } = "127.0.0.1";
        public int DefaultPort { get; set; } = 5000;
        public int BackoffStartMs { get; set; } = 500;    
        public int BackoffMaxMs { get; set; } = 10000;  
        public int KeepAliveSeconds { get; set; } = 20;


        public List<CommsEndpoint> Endpoints { get; set; } = new();


        public sealed class CommsEndpoint
        {
            public string Host { get; set; } = "127.0.0.1";
            public int Port { get; set; } = 5000;
            public bool Enabled { get; set; } = true;
        }
    }
}
