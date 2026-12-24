using ParameterDataLib;

namespace TelemetryHealthPredictor.Algorithm
{
    public interface IPipeline
    {
        public Task Completion();

        public Task ProcessFrame(TelemetryFrame frame);

        public void Complete();

        public void Fault(Exception ex);
    }
}
