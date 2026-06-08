using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MediatR;
using HTruyen.Application.Features;

namespace HTruyen.Api.Services
{
    public class CacheWarmingService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<CacheWarmingService> _logger;

        public CacheWarmingService(IServiceProvider serviceProvider, ILogger<CacheWarmingService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            // Run cache warming in a background thread to not block application startup
            _ = Task.Run(async () =>
            {
                try
                {
                    _logger.LogInformation("Starting cache warming...");
                    using var scope = _serviceProvider.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                    // Warm up latest comics (page 1)
                    _logger.LogInformation("Warming up latest comics cache...");
                    await mediator.Send(new GetLatestComicsQuery(1));

                    // Warm up completed comics (page 1)
                    _logger.LogInformation("Warming up completed comics cache...");
                    await mediator.Send(new GetCompletedComicsQuery(1));

                    // Warm up categories
                    _logger.LogInformation("Warming up categories cache...");
                    await mediator.Send(new GetCategoriesQuery());

                    // Warm up list types
                    var listTypes = new[] { "sap-ra-mat", "dang-phat-hanh", "hoan-thanh" };
                    foreach (var listType in listTypes)
                    {
                        _logger.LogInformation($"Warming up {listType} comics cache...");
                        await mediator.Send(new GetComicsByListTypeQuery(listType, 1));
                    }

                    _logger.LogInformation("Cache warming completed successfully.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while warming up the cache.");
                }
            }, cancellationToken);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
