using System.Globalization;
using System.Text;
using AlgoLib.Data.Result_Objects;
using Microsoft.Extensions.Options;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Config.Settings;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Implementations
{
    public sealed class ResultFileWriter : IResultFileWriter, IDisposable
    {
        private const string LineTimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
        private const string FileTimeFormat = "yyyyMMdd_HHmmss";
        private const string ValueFormat = "F3";
        private const string EmptyList = "none";

        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        private readonly string _folder;
        private readonly string _runStart;
        private readonly ILogger<ResultFileWriter> _logger;

        // StartFlight and Write run on different threads (Kafka consumer and Fusion block)
        private readonly object _lock = new();

        private StreamWriter? _writer;
        private string? _path;

        public ResultFileWriter(IOptions<ResultFileSettings> settings, ILogger<ResultFileWriter> logger)
        {
            if (string.IsNullOrWhiteSpace(settings.Value.Folder))
                throw new InvalidOperationException($"{nameof(ResultFileSettings)}:{nameof(ResultFileSettings.Folder)} is not set.");

            _folder = settings.Value.Folder;
            _runStart = DateTime.UtcNow.ToString(FileTimeFormat, Culture);
            _logger = logger;
        }

        public void StartFlight(ulong firstTimestampMs)
        {
            lock (_lock)
            {
                CloseFile();

                string flightStart = ToUtc(firstTimestampMs).ToString(FileTimeFormat, Culture);
                _path = Path.Combine(_folder, $"thp_{_runStart}_flight_{flightStart}.log");

                try
                {
                    Directory.CreateDirectory(_folder);

                    // Append, so a second flight starting in the same second never overwrites the first
                    _writer = new StreamWriter(_path, append: true, Encoding.UTF8) { AutoFlush = true };

                    _logger.LogInformation("Writing results to {Path}.", _path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    ReportFailure(ex);
                }
            }
        }

        public void Write(MahalanobisResult mahalanobis, CusumResult cusum, ScoreLosses losses, AlgorithmResult result)
        {
            lock (_lock)
            {
                // No file: before the first flight, or after a failed write in this flight
                if (_writer is null)
                    return;

                try
                {
                    _writer.Write(FormatFrame(mahalanobis, cusum, losses, result));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    ReportFailure(ex);
                }
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                CloseFile();
            }
        }

        private static string FormatFrame(MahalanobisResult mahalanobis, CusumResult cusum, ScoreLosses losses, AlgorithmResult result)
        {
            string time = ToUtc(result.TimestampMs).ToString(LineTimeFormat, Culture);
            StringBuilder lines = new();

            lines.AppendLine(Culture, $"Mahalanobis d2 at {time}: {mahalanobis.DistanceSquared.ToString(ValueFormat, Culture)}");
            lines.AppendLine(Culture, $"CusumRaw at {time}: {cusum.CusumRaw.ToString(ValueFormat, Culture)}");
            lines.AppendLine(Culture, $"D2 contribution at {time}: {losses.D2.ToString(ValueFormat, Culture)}");
            lines.AppendLine(Culture, $"CusumRaw contribution at {time}: {losses.CusumRaw.ToString(ValueFormat, Culture)}");
            lines.AppendLine(Culture, $"Health Score at {time}: {result.HealthScore}");

            if (result.StateChange is StateChange change)
            {
                string label = change.NewState > change.OldState ? "ALERT" : "RECOVERY";

                lines.AppendLine(Culture,
                    $"{label} at {time}: {change.OldState} -> {change.NewState}" +
                    $" | slow drift: {FormatNames(change.SlowDriftParameters)}" +
                    $" | suspicious: {FormatNames(change.SuspiciousParameters)}");
            }

            return lines.ToString();
        }

        private static string FormatNames(string[]? names)
        {
            return names is { Length: > 0 } ? string.Join(", ", names) : EmptyList;
        }

        private static DateTime ToUtc(ulong timestampMs)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds((long)timestampMs).UtcDateTime;
        }

        /// <summary>
        /// Logs the error once and stops writing this flight's file, so a full disk doesn't stop scoring.
        /// The next flight tries again with a new file.
        /// </summary>
        private void ReportFailure(Exception ex)
        {
            _logger.LogError(ex, "Can't write to the result file {Path}; skipping results until the next flight.", _path);
            CloseFile();
        }

        private void CloseFile()
        {
            try
            {
                _writer?.Dispose();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Can't close the result file {Path}.", _path);
            }

            _writer = null;
        }
    }
}
