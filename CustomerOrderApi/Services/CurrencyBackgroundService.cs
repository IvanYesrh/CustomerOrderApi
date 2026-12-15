using Microsoft.Extensions.Caching.Memory;

namespace CustomerOrderApi.Services
{
    public class CurrencyBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CurrencyBackgroundService> _logger;

        public CurrencyBackgroundService(
            IServiceProvider serviceProvider,
            IMemoryCache cache,
            ILogger<CurrencyBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _cache = cache;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var currencyService = scope.ServiceProvider.GetRequiredService<CurrencyService>();

                    var rates = await currencyService.GetRatesAsync("USD");
                    _cache.Set("LatestRates", rates, TimeSpan.FromMinutes(10));

                    _logger.LogInformation("Курсы валют обновлены: {time}", DateTimeOffset.Now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при обновлении курсов валют");
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }
}
