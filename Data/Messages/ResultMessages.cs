namespace TelemetryHealthPredictor.Data.Messages
{
    /// <summary>
    /// Everything built from one result: the messages for the client, plus the flight ID and timestamp
    /// needed to store them. Goes to the ResultSender and the MongoWriter.
    /// </summary>
    public class ResultMessages
    {
        /// <summary>The flight the result belongs to (the frame's flight ID).</summary>
        public required long FlightId { get; init; }

        /// <summary>Timestamp of the frame the result was computed from (ms).</summary>
        public required ulong TimestampMs { get; init; }

        public required HealthUpdateMessage Update { get; init; }

        /// <summary>Null if the state didn't change in this frame.</summary>
        public required HealthAlertMessage? Alert { get; init; }
    }
}
