using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Data.Messages
{
    /// <summary>Sent for every result.</summary>
    public class HealthUpdateMessage
    {
        public required int HealthScore { get; init; }

        public required HealthState State { get; init; }
    }
}
