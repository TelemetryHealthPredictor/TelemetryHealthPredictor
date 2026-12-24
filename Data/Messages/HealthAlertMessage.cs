using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Data.Messages
{
    public class HealthAlertMessage
    {
        public required HealthState NewState { get; init; }

        public required HealthState OldState { get; init; }

        public required string[]? SlowDriftParameters { get; init; }

        public required string[]? SuspiciousParameters { get; init; }
    }
}
