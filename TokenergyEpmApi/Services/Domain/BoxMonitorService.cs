using TokenergyEpmApi.Services.Abstractions;
using System.Collections.Concurrent;
using Spectre.Console;
using TokenergyEpmApi.Services.Infrastructure; // Asegúrate de incluir este namespace
using TokenergyEpmApi.Models.Dto.AsignarModulo; // Para BoxStatusDto

namespace TokenergyEpmApi.Services.Domain
{
    public sealed class BoxMonitorService : BackgroundService
    {
        // 𒄬 Variable estática para controlar si el servicio ya está en ejecución
        private static bool _isRunning = false;
        // 𒄬 Objeto para sincronización y evitar instancias duplicadas
        private static readonly object _lock = new();
        // 𒄬 Logger para registrar eventos y errores
        private readonly ILogger<BoxMonitorService> _logger;
        // 𒄬 Repositorio para obtener los estados de las cajas HSM
        private readonly IHsmAssignmentRepository _repo;
        // 𒄬 Servicio Redis para guardar las cajas
        private readonly RedisHsmService _redisHsmService;
        // 𒄬 Cola concurrente para almacenar los errores recientes
        private readonly ConcurrentQueue<string> _recentErrors = new();
        // 𒄬 Constante para limitar la cantidad de errores mostrados
        private const int MAX_ERRORS_DISPLAY = 5;





        // 𒄬 Constructor que inyecta las dependencias
        public BoxMonitorService(ILogger<BoxMonitorService> logger, IHsmAssignmentRepository repo, RedisHsmService redisHsmService)
        {
            _logger = logger;
            _repo = repo;
            _redisHsmService = redisHsmService;
        }





        // 𒄬 Método que se ejecuta al iniciar el servicio
        public override Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("BoxMonitorService iniciando");
            return base.StartAsync(cancellationToken);
        }





        // 𒄬 Método principal que ejecuta el servicio en segundo plano
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // 𒄬 Bloquea para verificar si el servicio ya está corriendo
            lock (_lock)
            {
                if (_isRunning)
                {
                    _logger.LogWarning("BoxMonitorService ya está ejecutándose. Terminando instancia duplicada.");
                    return;
                }
                _isRunning = true;
            }

            try
            {
                Console.CursorVisible = false;

                await InitializeBoxesInRedis();

                //Activar para que se vea la tabla de cajas y sus propiedades
                // 𒄬 Inicia el bucle de monitoreo
                //await RunMonitorLoop(stoppingToken);
            }
            finally
            {
                Console.CursorVisible = true;
                lock (_lock)
                {
                    _isRunning = false;
                }
            }
        }





        // 𒄬 Método para inicializar y guardar las cajas en Redis al arrancar
        private async Task InitializeBoxesInRedis()
        {
            try
            {
                _logger.LogInformation("Inicializando cajas en Redis...");
                var boxes = _repo.GetStatuses();
                if (boxes == null || !boxes.Any())
                {
                    _logger.LogWarning("No se encontraron cajas para inicializar en Redis.");
                    return;
                }

                foreach (var box in boxes)
                {
                    if (string.IsNullOrWhiteSpace(box.SerialHsm))
                        box.SerialHsm = "1111";
                    if (string.IsNullOrWhiteSpace(box.Host))
                        box.Host = "1111";
                    if (box.Port <= 0)
                        box.Port = 1111;

                    await _redisHsmService.SaveBoxAsync(box);
                    _logger.LogInformation("Caja con Serial {Serial} guardada en Redis durante la inicialización", box.SerialHsm);
                }
                _logger.LogInformation("Inicialización de cajas en Redis completada. Total: {Count} cajas", boxes.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al inicializar cajas en Redis");
                AddError($"Error al inicializar: {ex.Message}");
            }
        }





        // 𒄬 Bucle principal que actualiza la interfaz de monitoreo cada 5 segundos
        private async Task RunMonitorLoop(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // 𒄬 Limpia la consola y muestra la tabla actualizada
                    AnsiConsole.Clear();
                    AnsiConsole.Write(BuildLayout());
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error mostrando el monitor de cajas");
                    AddError($"Error en monitor: {ex.Message}");
                }
                // 𒄬 Espera 10 segundos antes de la próxima actualización
                await Task.Delay(10000, stoppingToken);
            }
        }





        // 𒄬 Construye el diseño visual de la tabla con los estados de las cajas HSM
        private Layout BuildLayout()
        {
            var boxes = _repo.GetStatuses();
            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey)
                .Title("[bold yellow]Monitor de Cajas HSM[/]")
                .AddColumn("[yellow]IdHsm[/]")
                .AddColumn("[yellow]Serial[/]")
                .AddColumn("[yellow]Estado[/]")
                .AddColumn("[yellow]Disponibles[/]")
                .AddColumn("[yellow]Pendientes[/]")
                .AddColumn("[yellow]Ciclo[/]")
                .AddColumn("[yellow]TranCiclo[/]");

            foreach (var box in boxes)
            {
                string estadoStr = box.Estado == '0' ? "[green]Disponible[/]" : "[red]En uso[/]"; // Ajuste a char
                table.AddRow(
                    box.IdHsm.ToString(),
                    box.SerialHsm,
                    estadoStr,
                    box.TranDisponibles.ToString(),
                    box.TranPendientes.ToString(),
                    box.CicloTransacciones.ToString(),
                    box.TranCiclo.ToString()
                );
            }

            var layout = new Layout("Root")
                .SplitRows(
                    new Layout("TablaCajas")
                );
            layout["TablaCajas"].Update(table);
            return layout;
        }





        // 𒄬 Agrega un error a la cola de errores recientes
        private void AddError(string error)
        {
            _recentErrors.Enqueue($"[{DateTime.Now:HH:mm:ss}] {error}");
            while (_recentErrors.Count > 20)
            {
                _recentErrors.TryDequeue(out _);
            }
        }





        // 𒄬 Método público para reportar errores desde fuera del servicio
        public void ReportError(string error)
        {
            AddError(error);
        }
    }
}
