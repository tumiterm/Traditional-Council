using ForekBase.Application.Common.Interfaces.Licensing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ForekBase.Infrastructure.Security
{
    public class ProductKeyHousekeepingHostedService : BackgroundService
    {
        private readonly ILogger<ProductKeyHousekeepingHostedService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public ProductKeyHousekeepingHostedService(ILogger<ProductKeyHousekeepingHostedService> logger, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<IProductKeyService>();
                    await svc.ExpireIfNeededAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error running product key housekeeping.");
                }

                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
            }
        }
    }
}