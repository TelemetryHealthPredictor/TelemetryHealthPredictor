namespace TelemetryHealthPredictor.Algorithm.Delegates.Helpers
{
    public static class TimestampUtils
    {
        private static readonly ulong MaxTimestampMs = (ulong)DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

        public static bool IsValid(ulong timestampMs)
        {
            return timestampMs <= MaxTimestampMs;
        }

        public static DateTime ToUtc(ulong timestampMs)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds((long)timestampMs).UtcDateTime;
        }
    }
}
