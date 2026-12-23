namespace TelemetryHealthPredictor.Config.Settings
{
    public class HealthUpdateBatchSettings
    {
        public int UpdateBatchSize { get; set; }

        public int FlushIntervalSeconds { get; set; }
    }
}
