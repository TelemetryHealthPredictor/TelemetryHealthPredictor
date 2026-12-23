using KafkaLib;
using ParameterDataLib;
using TelemetryHealthPredictor.Algorithm;
using TelemetryHealthPredictor.Algorithm.Delegates.Helpers;
using ThpUtils.Naming;

namespace TelemetryHealthPredictor.Kafka
{
    public sealed class LiveFrameHandler : IKafkaMessageHandler<TelemetryFrame>
    {
        private readonly IPipeline _pipeline;
        private readonly HashSet<string> _monitoredParameters;
        private readonly ILogger<LiveFrameHandler> _logger;

        public LiveFrameHandler(IPipeline pipeline, NamingData namingData, ILogger<LiveFrameHandler> logger)
        {
            _pipeline = pipeline;
            _monitoredParameters = [.. namingData.ParameterNames];
            _logger = logger;
        }

        public async Task HandleAsync(TelemetryFrame message, Action markWritten, CancellationToken ct)
        {
            if (message.Batch is null || message.Batch.Length == 0)
                return;

            if (FindProblem(message.Batch) is string problem)
            {
                _logger.LogWarning("Skipping a frame of flight {FlightId}: {Problem}", message.FlightId, problem);
                return;
            }

            await _pipeline.ProcessFrame(message);
        }

        public async Task StopAsync(CancellationToken ct)
        {
            _pipeline.Complete();
            await _pipeline.Completion();
        }

        private string? FindProblem(ParameterData[] readings)
        {
            HashSet<string> monitoredNamesInFrame = [];

            foreach (ParameterData? reading in readings)
            {
                if (reading is null)
                    return "it contains a null reading.";

                if (!TimestampUtils.IsValid(reading.TimestampMS))
                    return $"the timestamp {reading.TimestampMS} of '{reading.Name}' is out of range.";

                if (_monitoredParameters.Contains(reading.Name) && !monitoredNamesInFrame.Add(reading.Name))
                    return $"'{reading.Name}' appears more than once.";
            }

            return null;
        }
    }
}
