using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    /// <summary>
    /// Saves THP's results in MongoDB. A failed write is logged and skipped, so a database problem never stops scoring.
    /// </summary>
    public interface IMongoWriter
    {
        /// <summary>Number of health updates saved together in one batch document.</summary>
        public const int UpdateBatchSize = 1000;

        /// <summary>Saves the health updates of one batch (all from the same flight) as one document.</summary>
        public Task WriteUpdatesDelegate(ResultMessages[] batch);

        /// <summary>Saves the alert of these messages. Does nothing if they have no alert.</summary>
        public Task WriteAlertDelegate(ResultMessages messages);
    }
}
