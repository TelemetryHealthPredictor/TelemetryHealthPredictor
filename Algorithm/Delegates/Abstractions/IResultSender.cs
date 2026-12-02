using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    public interface IResultSender
    {
        /// <summary>Sends the health update, and the alert if there is one, to the clients.</summary>
        public Task ResultSenderDelegate(ResultMessages messages);
    }
}
