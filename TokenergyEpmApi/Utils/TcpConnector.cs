using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Utils.Enum;
using System.Threading;
using System.Threading.Tasks;
using System;
using TokenergyEpmApi.Models.Dto;

namespace TokenergyEpmApi.Utils
{
    // 𒄬 Conector TCP que gestiona la conexión persistente y eventos
    internal sealed class TcpConnector
    {
        private readonly ILogger<TcpConnector> _log;
        private readonly CommsOptions _opts;
        private readonly SemaphoreSlim _mux = new(1, 1);

        private CancellationTokenSource? _loopCts;
        private Task? _loopTask;
        private TcpClient? _client;
        private NetworkStream? _stream;
        private int _attempt = 0;

        public string Host { get; private set; }
        public int Port { get; private set; }
        public bool Enabled { get; private set; } = true;
        public bool IsConnected => _client?.Connected == true;

        public string? LastError { get; private set; }
        public DateTimeOffset? LastConnectedAt { get; private set; }





        // 𒄬 Evento para monitoreo en tiempo real de la conexión
        public event Action<ConnectionEvent>? OnEvent;





        // 𒄬 Constructor que inicializa el conector TCP
        public TcpConnector(ILogger<TcpConnector> log, CommsOptions opts, string host, int port, bool enabled)
        {
            _log = log;
            _opts = opts;
            Host = host;
            Port = port;
            Enabled = enabled;
        }





        // 𒄬 Habilita o deshabilita el conector
        public void SetEnabled(bool enabled) => Enabled = enabled;





        // 𒄬 Inicia el ciclo de reconexión automática
        public void Start()
        {
            Stop();
            _loopCts = new CancellationTokenSource();
            _loopTask = Task.Run(() => RunLoopAsync(_loopCts.Token));
        }





        // 𒄬 Detiene el ciclo y cierra la conexión
        public void Stop()
        {
            try { _loopCts?.Cancel(); } catch { }
            try { _loopTask?.Wait(250); } catch { }
            _loopCts?.Dispose(); _loopCts = null; _loopTask = null;
            Close();
        }





        // 𒄬 Ejecuta un trabajo usando el stream TCP con exclusión mutua
        public async Task WithStreamAsync(int? timeoutMs, Func<NetworkStream, CancellationToken, Task> work, CancellationToken ct)
        {
            await EnsureConnectedAsync(ct);

            await _mux.WaitAsync(ct);
            try
            {
                if (_stream is null) throw new IOException("Stream no disponible");

                var ms = timeoutMs ?? _opts.DefaultTimeOutMs;
                _client!.SendTimeout = ms;
                _client!.ReceiveTimeout = ms;

                await work(_stream, ct);
            }
            catch (IOException ex)
            {
                LastError = ex.Message;
                Close(); // Forzar reconexión en próximo uso
                throw;
            }
            finally
            {
                _mux.Release();
            }
        }





        // 𒄬 Bucle principal de conexión con backoff exponencial
        private async Task RunLoopAsync(CancellationToken ct)
        {
            var backoff = _opts.BackoffStartMs;
            int maxAttempts = 3;

            while (!ct.IsCancellationRequested)
            {
                if (!Enabled)
                {
                    await Task.Delay(500, ct);
                    continue;
                }

                try
                {
                    if (_attempt >= maxAttempts)
                    {
                        _log.LogError("Máximo de reintentos alcanzado para {Host}:{Port}", Host, Port);
                        return;
                    }

                    await EnsureConnectedAsync(ct);
                    backoff = _opts.BackoffStartMs;
                    await Task.Delay(1000, ct);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    _log.LogWarning(ex, "Conexión caída {Host}:{Port}. Reintentando...", Host, Port);
                    Close();
                    OnEvent?.Invoke(new ConnectionEvent(
                        Host, Port, ConnectionEventType.ConnectFailed, DateTimeOffset.Now,
                        _attempt, backoff, null, null, null, null, ex.Message));

                    await Task.Delay(backoff, ct);
                    backoff = Math.Min(backoff * 2, _opts.BackoffMaxMs);

                    _attempt++;
                }
            }
        }






        // 𒄬 Asegura que exista una conexión activa al host/puerto configurados
        private async Task EnsureConnectedAsync(CancellationToken ct)
        {
            if (IsConnected && _stream != null) return;

            Close(); // emitirá Disconnected si estaba abierto

            _attempt++;
            OnEvent?.Invoke(new ConnectionEvent(
                Host, Port, ConnectionEventType.Connecting, DateTimeOffset.Now,
                _attempt, null, null, null, null, null, null));

            var client = new TcpClient { NoDelay = true };
            var sw = System.Diagnostics.Stopwatch.StartNew();

#if NET8_0_OR_GREATER
            await client.ConnectAsync(Host, Port, ct);
#else
            await client.ConnectAsync(Host, Port);
#endif
            sw.Stop();

            _client = client;
            _stream = _client.GetStream();
            try { _client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true); } catch { }
            LastConnectedAt = DateTimeOffset.Now;
            LastError = null;

            // Endpoints locales/remotos
            string? remoteIp = (_client.Client.RemoteEndPoint as System.Net.IPEndPoint)?.Address.ToString();
            var localEp = _client.Client.LocalEndPoint as System.Net.IPEndPoint;
            string? localIp = localEp?.Address.ToString();
            int? localPort = localEp?.Port;

            _log.LogInformation("Conectado {Host}:{Port} en {Ms}ms (remoteIp={Remote} local={Local}:{LPort})",
                Host, Port, sw.ElapsedMilliseconds, remoteIp, localIp, localPort);

            OnEvent?.Invoke(new ConnectionEvent(
                Host, Port, ConnectionEventType.Connected, DateTimeOffset.Now,
                _attempt, null, (int)sw.ElapsedMilliseconds, remoteIp, localIp, localPort, null));
        }





        // 𒄬 Cierra el stream y el cliente TCP liberando recursos
        private void Close()
        {
            if (_client != null || _stream != null)
            {
                OnEvent?.Invoke(new ConnectionEvent(
                    Host, Port, ConnectionEventType.Disconnected, DateTimeOffset.Now,
                    _attempt, null, null, null, null, null, null));
            }

            try { _stream?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            try { _stream?.Dispose(); } catch { }
            try { _client?.Dispose(); } catch { }
            _stream = null;
            _client = null;
        }
    }
}
