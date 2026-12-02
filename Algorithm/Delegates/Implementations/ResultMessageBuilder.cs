using AlgoLib.Data.Result_Objects;
using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Implementations
{
    /// <summary>Builds the client messages of one result, once, for both the ResultSender and the MongoWriter.</summary>
    public static class ResultMessageBuilder
    {
        public static ResultMessages Build(AlgorithmResult result, long flightId)
        {
            HealthUpdateMessage update = new()
            {
                HealthScore = result.HealthScore,
                State = result.State
            };

            HealthAlertMessage? alert = null;

            if (result.StateChange is StateChange change)
            {
                alert = new HealthAlertMessage
                {
                    NewState = change.NewState,
                    OldState = change.OldState,
                    SlowDriftParameters = change.SlowDriftParameters,
                    SuspiciousParameters = change.SuspiciousParameters
                };
            }

            return new ResultMessages
            {
                FlightId = flightId,
                TimestampMs = result.TimestampMs,
                Update = update,
                Alert = alert
            };
        }
    }
}
