using AlgoLib.Data.Result_Objects;

namespace TelemetryHealthPredictor.Algorithm.Delegates.Abstractions
{
    public interface IResultFileWriter
    {
        public void StartFlight(ulong firstTimestampMs);

        public void Write(MahalanobisResult mahalanobis, CusumResult cusum, ScoreLosses losses, AlgorithmResult result);
    }
}
