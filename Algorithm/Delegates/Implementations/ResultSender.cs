using Microsoft.AspNetCore.SignalR;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Data.Messages;
using TelemetryHealthPredictor.Setup.Connection;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Implementations
{
    public class ResultSender : IResultSender
    {
        private const string UpdateEvent = "UAVHealthDataUpdate";
        private const string AlertEvent = "UAVHealthDataAlert";

        private readonly IHubContext<UAVHealthDataHub> _hubContext;

        public ResultSender(IHubContext<UAVHealthDataHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task ResultSenderDelegate(ResultMessages messages)
        {
            await _hubContext.Clients.All.SendAsync(UpdateEvent, messages.Update);

            if (messages.Alert is not null)
            {
                await _hubContext.Clients.All.SendAsync(AlertEvent, messages.Alert);
            }
        }
    }
}
