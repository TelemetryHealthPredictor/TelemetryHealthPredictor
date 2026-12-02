using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    /// <summary>
    /// Writes THP's per-frame results and state changes to a text file, one file per flight.
    /// </summary>
    public interface IResultFileWriter
    {
        /// <summary>
        /// Closes the previous flight's file and opens a new one named after the THP start time
        /// and this flight's first frame. Call it only after the previous flight has drained.
        /// </summary>
        public void StartFlight(ulong firstTimestampMs);

        /// <summary>
        /// Writes one frame: d², cusumRaw, each one's score loss and the health score,
        /// plus an ALERT or RECOVERY line if the state changed.
        /// </summary>
        public void Write(MahalanobisResult mahalanobis, CusumResult cusum, ScoreLosses losses, AlgorithmResult result);
    }
}
