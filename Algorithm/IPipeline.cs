using ParameterDataLib;

namespace TelemetryHealthPredictor.Algorithm
{
    public interface IPipeline
    {
        public Task Completion();

        /// <summary>
        /// Sends one frame into the pipeline. If the frame's flight ID differs from the current one, first waits for
        /// the previous flight's frames to finish, then resets the algorithms and rebuilds the blocks.
        /// </summary>
        public Task BeginAlgorithm(TelemetryFrame frame);

        public void Complete();

        public void Fault(Exception ex);
    }
}
