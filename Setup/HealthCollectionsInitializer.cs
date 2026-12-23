using MongoLib.Init;

namespace TelemetryHealthPredictor.Setup
{
    public sealed class HealthCollectionsInitializer : IHostedService
    {
        private readonly MongoDbInitializer _initializer;
        private readonly ILogger<HealthCollectionsInitializer> _logger;

        public HealthCollectionsInitializer(MongoDbInitializer initializer, ILogger<HealthCollectionsInitializer> logger)
        {
            _initializer = initializer;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken ct)
        {
            try
            {
                await _initializer.EnsureHealthCreatedAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Can't create the health collections in MongoDB; results may not be saved.");
            }
        }

        public Task StopAsync(CancellationToken ct)
        {
            return Task.CompletedTask;
        }
    }
}
