namespace TelemetryHealthPredictor.Data.Messages
{
    public class ResultMessages
    {
        public required long FlightId { get; init; }

        public required ulong TimestampMs { get; init; }

        public required HealthUpdateMessage Update { get; init; }

        public required HealthAlertMessage? Alert { get; init; }
    }
}
