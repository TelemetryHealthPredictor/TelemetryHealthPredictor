using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Data.Messages
{
    /// <summary>Sent once each time the state changes, whether it gets worse or better.</summary>
    public class HealthAlertMessage
    {
        public required HealthState NewState { get; init; }

        public required HealthState OldState { get; init; }

        /// <summary>CUSUM anomalies. Null if the state improved.</summary>
        public required string[]? SlowDriftParameters { get; init; }

        /// <summary>Mahalanobis anomalies. Null if the state improved.</summary>
        public required string[]? SuspiciousParameters { get; init; }
    }
}
