using System.Threading.Tasks.Dataflow;
using AlgoLib.Data.Result_Objects;
using ParameterDataLib;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Algorithm.Handlers;
using TelemetryHealthPredictor.Data;

namespace TelemetryHealthPredictor.Algorithm
{
    public class Pipeline : IPipeline
    {
        private readonly Baseline _baseline;
        private readonly KalmanHandler _kalmanHandler;
        private readonly MahalanobisHandler _mahalanobisHandler;
        private readonly CusumHandler _cusumHandler;
        private readonly FusionHandler _fusionHandler;
        private readonly IResultSender _sender;
        private readonly IResultFileWriter _resultFile;
        private readonly ILogger<Pipeline> _logger;

        // ---- Blocks of the current flight, rebuilt by Init (null before the first flight) ----
        private TransformManyBlock<ParameterData[], KalmanFilterResult>? _kalmanBlock;
        private ActionBlock<AlgorithmResult>? _senderBlock;

        // ---- Flight tracking: the flight ID carried by the current flight's frames ----
        private long? _currentFlightId;

        public Pipeline
        (
            Baseline baseline,
            KalmanHandler kalmanHandler,
            MahalanobisHandler mahalanobisHandler,
            CusumHandler cusumHandler,
            FusionHandler fusionHandler,
            IResultSender sender,
            IResultFileWriter resultFile,
            ILogger<Pipeline> logger
        )
        {
            _resultFile = resultFile;
            _baseline = baseline;
            _kalmanHandler = kalmanHandler;
            _mahalanobisHandler = mahalanobisHandler;
            _cusumHandler = cusumHandler;
            _fusionHandler = fusionHandler;
            _sender = sender;
            _logger = logger;
        }

        public async Task BeginAlgorithm(TelemetryFrame frame)
        {
            ParameterData[] parameters = frame.Batch;

            if (parameters is null || parameters.Length == 0)
                return;

            if (IsNewFlight(frame.FlightId))
            {
                await DrainCurrentFlight();
                Init(parameters[0].TimestampMS);
            }

            _currentFlightId = frame.FlightId;

            await _kalmanBlock!.SendAsync(parameters);
        }

        public void Complete()
        {
            _kalmanBlock?.Complete();
        }

        public void Fault(Exception ex)
        {
            ((IDataflowBlock?)_kalmanBlock)?.Fault(ex);
        }

        public async Task Completion()
        {
            if (_senderBlock is not null)
                await _senderBlock.Completion;
        }

        /// <summary>
        /// New flight = the first frame ever, or a frame whose flight ID differs from the current flight's.
        /// </summary>
        private bool IsNewFlight(long flightId)
        {
            if (_currentFlightId is not long currentId)
            {
                _logger.LogInformation("New flight {FlightId}: first frame received.", flightId);
                return true;
            }

            if (flightId != currentId)
            {
                _logger.LogInformation("New flight {FlightId}: flight ID changed from {PreviousFlightId}.", flightId, currentId);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Lets every frame of the previous flight leave the pipeline before the algorithms are reset.
        /// Completed blocks can't be reused, so Init builds new ones afterwards.
        /// </summary>
        private async Task DrainCurrentFlight()
        {
            if (_kalmanBlock is null)
                return;

            Complete();
            await Completion();
        }

        /// <summary>
        /// Starts the flight's result file, resets every algorithm with the baseline values,
        /// then builds and links a fresh set of blocks. Runs after the previous flight has drained,
        /// so none of its frames end up in the new file.
        /// </summary>
        private void Init(ulong firstTimestampMs)
        {
            _resultFile.StartFlight(firstTimestampMs);

            _kalmanHandler.Init(_baseline);
            _mahalanobisHandler.Init(_baseline);
            _cusumHandler.Init(_baseline);
            _fusionHandler.Init(_baseline);

            BuildBlocks();
        }

        private void BuildBlocks()
        {
            ExecutionDataflowBlockOptions blockOptions = new()
            {
                MaxDegreeOfParallelism = 1
            };

            GroupingDataflowBlockOptions groupingOptions = new()
            {
                EnsureOrdered = true
            };

            TransformManyBlock<ParameterData[], KalmanFilterResult> kalmanBlock = new(_kalmanHandler.KalmanDelegate, blockOptions);
            BroadcastBlock<KalmanFilterResult> broadcastBlock = new(result => result);
            TransformBlock<KalmanFilterResult, MahalanobisResult> mahalanobisBlock = new(_mahalanobisHandler.MahalanobisDelegate, blockOptions);
            TransformBlock<KalmanFilterResult, CusumResult> cusumBlock = new(_cusumHandler.CusumDelegate, blockOptions);
            JoinBlock<MahalanobisResult, CusumResult> joinBlock = new(groupingOptions);
            TransformBlock<Tuple<MahalanobisResult, CusumResult>, AlgorithmResult> fusionBlock = new(_fusionHandler.FusionDelegate, blockOptions);
            ActionBlock<AlgorithmResult> senderBlock = new(_sender.ResultSenderDelegate, blockOptions);

            DataflowLinkOptions linkOptions = new()
            {
                PropagateCompletion = true
            };

            kalmanBlock.LinkTo(broadcastBlock, linkOptions);
            broadcastBlock.LinkTo(mahalanobisBlock, linkOptions);
            broadcastBlock.LinkTo(cusumBlock, linkOptions);
            mahalanobisBlock.LinkTo(joinBlock.Target1, linkOptions);
            cusumBlock.LinkTo(joinBlock.Target2, linkOptions);
            joinBlock.LinkTo(fusionBlock, linkOptions);
            fusionBlock.LinkTo(senderBlock, linkOptions);

            _kalmanBlock = kalmanBlock;
            _senderBlock = senderBlock;
        }
    }
}
