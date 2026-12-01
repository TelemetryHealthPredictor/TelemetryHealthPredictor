using Microsoft.AspNetCore.SignalR;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using AlgoLib.Data.Result_Objects;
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

        public async Task ResultSenderDelegate(AlgorithmResult result)
        {
            await SendUpdateAsync(result);

            if (result.StateChange is not null)
            {
                await SendAlertAsync(result.StateChange);
            }
        }

        private Task SendUpdateAsync(AlgorithmResult result)
        {
            HealthUpdateMessage message = new()
            {
                HealthScore = result.HealthScore,
                State = result.State
            };

            return _hubContext.Clients.All.SendAsync(UpdateEvent, message);
        }

        private Task SendAlertAsync(StateChange change)
        {
            HealthAlertMessage message = new()
            {
                NewState = change.NewState,
                OldState = change.OldState,
                SlowDriftParameters = change.SlowDriftParameters,
                SuspiciousParameters = change.SuspiciousParameters
            };

            return _hubContext.Clients.All.SendAsync(AlertEvent, message);
        }
    }
}