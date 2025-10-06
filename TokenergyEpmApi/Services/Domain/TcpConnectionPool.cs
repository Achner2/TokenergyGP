using System.Collections.Concurrent;
using System.Net.Sockets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Models.Dto;
using TokenergyEpmApi.Services.Abstractions;
using TokenergyEpmApi.Utils;
using static TokenergyEpmApi.Config.CommsOptions;

namespace TokenergyEpmApi.Services.Infrastructure
{
    public sealed class TcpConnectionPool : BackgroundService, IPersistentTcpPool
    {
        private readonly ILogger<TcpConnectionPool> _log;
        private readonly ILoggerFactory _loggerFactory;
        private readonly CommsOptions _opts;
        private readonly ConcurrentDictionary<(string host, int port), TcpConnector> _map = new();

        public event Action<ConnectionEvent>? OnEvent;



        public TcpConnectionPool(
            ILogger<TcpConnectionPool> log,
            ILoggerFactory loggerFactory,
            IOptions<CommsOptions> opts)
        {
            _log = log;
            _loggerFactory = loggerFactory;
            _opts = opts.Value;
        }






        // 𒄬 Ejecuta el servicio en segundo plano y establece conexiones TCP según configuración
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_opts.AutoConnect)
            {
                var eps = _opts.Endpoints?.Where(e => e.Enabled).ToList() ?? new();
                if (eps.Count == 0)
                    eps.Add(new CommsEndpoint { Host = _opts.DefaultHost, Port = _opts.DefaultPort, Enabled = true });

                foreach (var ep in eps)
                {
                    var key = (ep.Host, ep.Port);
                    var connector = _map.GetOrAdd(key, k =>
                    {
                        var c = new TcpConnector(_loggerFactory.CreateLogger<TcpConnector>(), _opts, k.host, k.port, enabled: true);
                        Wire(c);
                        return c;
                    });
                    connector.SetEnabled(true);
                    connector.Start();
                    _log.LogInformation("AutoConnect -> {Host}:{Port}", ep.Host, ep.Port);
                }
            }

            return Task.CompletedTask;
        }






        // 𒄬 Obtiene un stream TCP para un host/puerto y ejecuta un trabajo sobre él
        public async Task WithStreamAsync(string host, int port, int? timeoutMs, Func<NetworkStream, CancellationToken, Task> work, CancellationToken ct)
        {
            var conn = _map.GetOrAdd((host, port), k =>
            {
                var c = new TcpConnector(_loggerFactory.CreateLogger<TcpConnector>(), _opts, k.host, k.port, enabled: true);
                Wire(c);
                c.Start();
                return c;
            });

            await conn.WithStreamAsync(timeoutMs, work, ct);
        }






        // 𒄬 Lista el estado de todas las conexiones TCP en el pool
        public IReadOnlyCollection<TcpEndpointStatus> List()
        {
            return _map.Select(kv => {
                var c = kv.Value;
                return new TcpEndpointStatus(c.Host, c.Port, c.Enabled, c.IsConnected, c.LastError, c.LastConnectedAt);
            }).ToArray();
        }






        // 𒄬 Asocia un conector TCP a los eventos y los reenvía al pool
        private void Wire(TcpConnector c)
        {
            c.OnEvent += e =>
            {
                // log compacto opcional desde el pool
                _log.LogInformation("[POOL {Type}] {Host}:{Port}", e.Type, e.Host, e.Port);
                OnEvent?.Invoke(e);
            };
        }






    }
}
