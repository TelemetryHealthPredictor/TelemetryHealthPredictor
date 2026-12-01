using AlgoLib.Algorithms.Abstractions;
using AlgoLib.Data.Result_Objects;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Data;

namespace TelemetryHealthPredictor.Algorithm.Handlers
{
    public class FusionHandler
    {
        private readonly IFusion _fusion;
        private readonly IResultFileWriter _resultFile;

        public FusionHandler(IFusion fusion, IResultFileWriter resultFile)
        {
            _fusion = fusion;
            _resultFile = resultFile;
        }

        public void Init(Baseline baseline)
        {
            _fusion.Init
            (
                baseline.CusumRawLadder,
                baseline.D2Ladder,
                baseline.AnchorScores,
                baseline.D2Weight,
                baseline.TDecay,
                baseline.StateThresholds
            );
        }

        public AlgorithmResult FusionDelegate(Tuple<MahalanobisResult, CusumResult> combinedResult)
        {
            AlgorithmResult result = _fusion.FusionDelegate(combinedResult);

            _resultFile.Write(combinedResult.Item1, combinedResult.Item2, _fusion.LastScoreLosses, result);

            return result;
        }
    }
}
