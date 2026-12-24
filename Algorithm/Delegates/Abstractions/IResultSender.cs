using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    public interface IResultSender
    {
        public Task ResultSenderDelegate(ResultMessages messages);
    }
}
