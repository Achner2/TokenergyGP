using System.Net.Sockets;
using TokenergyEpmApi.Models.Dto;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para manejar un pool persistente de conexiones TCP
    public interface IPersistentTcpPool
    {




        // 𒄬 Evento que notifica cambios o incidencias en las conexiones
        public event Action<ConnectionEvent> OnEvent;





        // 𒄬 Ejecuta una acción con un NetworkStream de la conexión especificada
        Task WithStreamAsync(
            string host, int port, int? timeoutMs,
            Func<NetworkStream, CancellationToken, Task> work,
            CancellationToken ct = default);





        // 𒄬 Lista el estado de todos los endpoints TCP del pool
        IReadOnlyCollection<TcpEndpointStatus> List();
    }
}
