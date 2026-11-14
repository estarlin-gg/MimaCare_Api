using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Interface;

namespace MimaCare.Presentation.Workers
{
    /// <summary>
    /// Revisa cada cierto tiempo si hay citas a las que les toca recordatorio
    /// según los días de anticipación de su clínica.
    /// </summary>
    public class AppointmentReminderWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly WhatsAppOptions _options;
        private readonly ILogger<AppointmentReminderWorker> _logger;

        public AppointmentReminderWorker(
            IServiceScopeFactory scopeFactory,
            IOptions<WhatsAppOptions> options,
            ILogger<AppointmentReminderWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.WorkerEnabled)
            {
                _logger.LogInformation(
                    "Recordatorios automáticos desactivados (WhatsApp:WorkerEnabled=false).");
                return;
            }

            var interval = TimeSpan.FromMinutes(Math.Max(1, _options.WorkerIntervalMinutes));

            _logger.LogInformation(
                "Worker de recordatorios activo cada {Minutes} min (canal: {Mode}).",
                interval.TotalMinutes,
                _options.Mode);

            // Espera inicial para no competir con migraciones/seeders al arrancar.
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var service = scope.ServiceProvider
                        .GetRequiredService<IAppointmentReminderService>();

                    var sent = await service.SendDueRemindersAsync(stoppingToken);

                    if (sent > 0)
                    {
                        _logger.LogInformation(
                            "Recordatorios de cita enviados: {Sent}.",
                            sent);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error ejecutando el envío de recordatorios.");
                }

                try
                {
                    await Task.Delay(interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
