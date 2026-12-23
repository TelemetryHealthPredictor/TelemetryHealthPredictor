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
        private readonly ILogger<ResultSender> _logger;

        public ResultSender(IHubContext<UAVHealthDataHub> hubContext, ILogger<ResultSender> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task ResultSenderDelegate(ResultMessages messages)
        {
            await TrySend(UpdateEvent, messages.Update, messages.FlightId);

            if (messages.Alert is not null)
            {
                await TrySend(AlertEvent, messages.Alert, messages.FlightId);
            }
        }

        private async Task TrySend(string eventName, object message, long flightId)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync(eventName, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Can't send {EventName} of flight {FlightId} to the clients; skipping it.", eventName, flightId);
            }
        }
    }
}
