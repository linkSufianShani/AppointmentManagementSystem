// AppointmentManagementSystem.API/BackgroundTaskService.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.API
{
    public class BackgroundTaskService : BackgroundService
    {
        private readonly ILogger<BackgroundTaskService> _logger;
        private readonly IServiceProvider _serviceProvider;

        public BackgroundTaskService(ILogger<BackgroundTaskService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Background Task Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();

                        // Release expired slots every minute
                        await appointmentService.ReleaseExpiredSlotsAsync();

                        // You can add more background tasks here:
                        // - Send appointment reminders
                        // - Generate daily reports
                        // - Clean up old data
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in background task.");
                }

                // Wait for 1 minute before next execution
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }

            _logger.LogInformation("Background Task Service is stopping.");
        }
    }
}