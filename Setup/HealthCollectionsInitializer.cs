using MongoLib.Init;

namespace TelemetryHealthPredictor.Setup
{
    /// <summary>
    /// Makes sure the health_updates and health_alerts collections and their indexes exist at startup.
    /// If MongoDB can't be reached, it logs the error and THP still starts: scoring doesn't depend on the database.
    /// </summary>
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
