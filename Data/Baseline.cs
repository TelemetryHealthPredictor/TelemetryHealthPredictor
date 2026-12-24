using AlgoLib.Data;
using MathNet.Numerics.LinearAlgebra;

namespace TelemetryHealthPredictor.Data
{
    public class Baseline
    {
        public required Vector<double> QcVector { get; init; }
        public required Matrix<double> R0Matrix { get; init; }
        public required double ForgettingFactor { get; init; }

        public required Matrix<double> CovarianceMatrix { get; init; }
        public required double MDOutliersStepSize { get; init; }
        public required double DistanceSquaredThreshold { get; init; }

        public required double[] CusumSlacks { get; init; }
        public required double[] CusumThresholds { get; init; }

        public required double[] D2Ladder { get; init; }
        public required double[] CusumRawLadder { get; init; }

        public required double[] AnchorScores { get; init; }

        public required double D2Weight { get; init; }
        public required double TDecay { get; init; }
        public required HealthStateThresholds StateThresholds { get; init; }
    }
}
