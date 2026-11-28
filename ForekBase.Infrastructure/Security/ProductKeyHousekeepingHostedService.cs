using System;
using System.Threading;
using System.Threading.Tasks;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ForekBase.Infrastructure.Security
{
    public class ProductKeyHousekeepingHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ProductKeyHousekeepingHostedService> _logger;
        private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        public ProductKeyHousekeepingHostedService(
            IServiceScopeFactory scopeFactory,
            ILogger<ProductKeyHousekeepingHostedService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    // Licence housekeeping runs across every tenant on a timer, with no
                    // signed-in user, so tenant filtering is suppressed for it.
                    using var tenantScope = scope.ServiceProvider
                        .GetRequiredService<ITenantContext>().SuppressFilter();

                    var svc = scope.ServiceProvider.GetRequiredService<IProductKeyService>();
                    await svc.ExpireIfNeededAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error running product key housekeeping.");
                }

                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException) { }
            }
        }
    }
}