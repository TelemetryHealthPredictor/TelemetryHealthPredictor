using System.Threading.Tasks.Dataflow;
using AlgoLib.Data.Result_Objects;
using ParameterDataLib;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Algorithm.Delegates.Implementations;
using TelemetryHealthPredictor.Algorithm.Handlers;
using TelemetryHealthPredictor.Data;
using TelemetryHealthPredictor.Data.Messages;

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
        private readonly IMongoWriter _mongoWriter;
        private readonly IResultFileWriter _resultFile;
        private readonly ILogger<Pipeline> _logger;

        // ---- Blocks of the current flight, rebuilt by Init (null before the first flight) ----
        private TransformManyBlock<ParameterData[], KalmanFilterResult>? _kalmanBlock;

        // Completes when every final block (sender, Mongo updates, Mongo alerts) has finished
        private Task? _finalBlocksCompletion;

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
            IMongoWriter mongoWriter,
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
            _mongoWriter = mongoWriter;
            _logger = logger;
        }

        public async Task ProcessFrame(TelemetryFrame frame)
        {
            ParameterData[] parameters = frame.Batch;

            if (parameters is null || parameters.Length == 0)
                return;

            if (IsNewFlight(frame.FlightId))
            {
                await DrainCurrentFlight();

                // Pass the new flight's ID: _currentFlightId still holds the previous flight's here
                Init(frame.FlightId, parameters[0].TimestampMS);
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
            if (_finalBlocksCompletion is not null)
                await _finalBlocksCompletion;
        }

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

        private async Task DrainCurrentFlight()
        {
            if (_kalmanBlock is null)
                return;

            Complete();
            await Completion();
        }

        private void Init(long flightId, ulong firstTimestampMs)
        {
            _resultFile.StartFlight(firstTimestampMs);

            _kalmanHandler.Init(_baseline);
            _mahalanobisHandler.Init(_baseline);
            _cusumHandler.Init(_baseline);
            _fusionHandler.Init(_baseline);

            BuildBlocks(flightId);
        }

        /// <param name="flightId">This flight's ID. The message block captures it, so every result of these blocks carries it.</param>
        private void BuildBlocks(long flightId)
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
            TransformBlock<AlgorithmResult, ResultMessages> messageBlock = new(result => ResultMessageBuilder.Build(result, flightId), blockOptions);

            // The targets after this broadcast must stay unbounded: a BroadcastBlock drops a message a full target refuses
            BroadcastBlock<ResultMessages> resultBroadcastBlock = new(messages => messages);
            ActionBlock<ResultMessages> senderBlock = new(_sender.ResultSenderDelegate, blockOptions);

            // Sends a full batch every UpdateBatchSize updates, and the remaining partial batch when it completes
            BatchBlock<ResultMessages> updateBatchBlock = new(IMongoWriter.UpdateBatchSize);
            ActionBlock<ResultMessages[]> mongoUpdatesBlock = new(_mongoWriter.WriteUpdatesDelegate, blockOptions);
            ActionBlock<ResultMessages> mongoAlertBlock = new(_mongoWriter.WriteAlertDelegate, blockOptions);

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
            fusionBlock.LinkTo(messageBlock, linkOptions);
            messageBlock.LinkTo(resultBroadcastBlock, linkOptions);
            resultBroadcastBlock.LinkTo(senderBlock, linkOptions);
            resultBroadcastBlock.LinkTo(updateBatchBlock, linkOptions);
            updateBatchBlock.LinkTo(mongoUpdatesBlock, linkOptions);
            resultBroadcastBlock.LinkTo(mongoAlertBlock, linkOptions, messages => messages.Alert is not null);

            _kalmanBlock = kalmanBlock;
            _finalBlocksCompletion = Task.WhenAll(senderBlock.Completion, mongoUpdatesBlock.Completion, mongoAlertBlock.Completion);
        }
    }
}
