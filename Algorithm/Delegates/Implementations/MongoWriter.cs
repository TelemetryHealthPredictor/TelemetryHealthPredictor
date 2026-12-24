using MongoLib;
using MongoLib.Documents;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Algorithm.Delegates.Helpers;
using TelemetryHealthPredictor.Data.Messages;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Implementations
{
    public class MongoWriter : IMongoWriter
    {
        private readonly IHealthWriter _healthWriter;
        private readonly ILogger<MongoWriter> _logger;

        public MongoWriter(IHealthWriter healthWriter, ILogger<MongoWriter> logger)
        {
            _healthWriter = healthWriter;
            _logger = logger;
        }

        public async Task WriteUpdatesDelegate(ResultMessages[] batch)
        {
            if (batch.Length == 0)
                return;

            HealthUpdateEntry[] updates = batch
                .Select(messages => new HealthUpdateEntry
                {
                    Timestamp = TimestampUtils.ToUtc(messages.TimestampMs),
                    HealthScore = messages.Update.HealthScore,
                    State = messages.Update.State.ToString()
                })
                .ToArray();

            long flightId = batch[0].FlightId;

            try
            {
                await _healthWriter.WriteHealthUpdatesAsync(flightId, updates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Can't save {Count} health updates of flight {FlightId}; skipping them.", updates.Length, flightId);
            }
        }

        public async Task WriteAlertDelegate(ResultMessages messages)
        {
            if (messages.Alert is not HealthAlertMessage alert)
                return;

            HealthAlertDocument document = new()
            {
                FlightId = messages.FlightId,
                Timestamp = TimestampUtils.ToUtc(messages.TimestampMs),
                NewState = alert.NewState.ToString(),
                OldState = alert.OldState.ToString(),
                SlowDriftParameters = alert.SlowDriftParameters,
                SuspiciousParameters = alert.SuspiciousParameters
            };

            try
            {
                await _healthWriter.WriteAlertAsync(document);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Can't save the {OldState} -> {NewState} alert of flight {FlightId}; skipping it.",
                    document.OldState, document.NewState, document.FlightId);
            }
        }
    }
}
