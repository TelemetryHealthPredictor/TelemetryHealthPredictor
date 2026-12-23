using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Data.Messages
{
    public class HealthUpdateMessage
    {
        public required int HealthScore { get; init; }

        public required HealthState State { get; init; }
    }
}
