using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    public interface IMongoWriter
    {
        public Task WriteUpdatesDelegate(ResultMessages[] batch);

        public Task WriteAlertDelegate(ResultMessages messages);
    }
}
