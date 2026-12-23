using System.Text.Json.Serialization;
using AlgoLib.Algorithms.Abstractions;
using AlgoLib.Algorithms.Implementations;
using KafkaLib;
using MongoLib;
using ParameterDataLib;
using TelemetryHealthPredictor.Algorithm;
using TelemetryHealthPredictor.Algorithm.Delegates.Abstractions;
using TelemetryHealthPredictor.Algorithm.Delegates.Implementations;
using TelemetryHealthPredictor.Algorithm.Handlers;
using TelemetryHealthPredictor.Config.Builders;
using TelemetryHealthPredictor.Config.Settings;
using TelemetryHealthPredictor.Kafka;
using ThpUtils.Naming;

namespace TelemetryHealthPredictor.Setup.BuilderExtensions
{
    public static class WebApplicationBuilderExtensions
    {
        private const string LiveConsumerSection = "LiveConsumer";

        public static WebApplicationBuilder RegisterServices(this WebApplicationBuilder builder)
        {
            builder.Services.AddSignalR()
                .AddJsonProtocol(options =>
                    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            builder.Services.AddNaming(builder.Configuration);

            builder.Services.Configure<BaselineSettings>
                (builder.Configuration.GetSection(nameof(BaselineSettings)));
            builder.Services.AddSingleton(BaselineBuilder.Build);

            builder.Services.AddSingleton<IKalmanFilter, KalmanFilter>();
            builder.Services.AddSingleton<IMahalanobis, Mahalanobis>();
            builder.Services.AddSingleton<ICusum, Cusum>();
            builder.Services.AddSingleton<IFusion, Fusion>();

            builder.Services.AddSingleton<KalmanHandler>();
            builder.Services.AddSingleton<MahalanobisHandler>();
            builder.Services.AddSingleton<CusumHandler>();
            builder.Services.AddSingleton<FusionHandler>();

            builder.Services.AddSingleton<IResultSender, ResultSender>();

            builder.Services.AddMongoLib(builder.Configuration);
            builder.Services.AddSingleton<IMongoWriter, MongoWriter>();

            builder.Services.Configure<ResultFileSettings>
                (builder.Configuration.GetSection(nameof(ResultFileSettings)));
            builder.Services.AddSingleton<IResultFileWriter, ResultFileWriter>();

            builder.Services.AddOptions<HealthUpdateBatchSettings>()
                .Bind(builder.Configuration.GetSection(nameof(HealthUpdateBatchSettings)))
                .Validate(settings => settings.UpdateBatchSize > 0,
                    $"{nameof(HealthUpdateBatchSettings)}:{nameof(HealthUpdateBatchSettings.UpdateBatchSize)} must be positive.")
                .Validate(settings => settings.FlushIntervalSeconds > 0,
                    $"{nameof(HealthUpdateBatchSettings)}:{nameof(HealthUpdateBatchSettings.FlushIntervalSeconds)} must be positive.")
                .ValidateOnStart();

            builder.Services.AddSingleton<IPipeline, Pipeline>();

            builder.Services.AddHostedService<HealthCollectionsInitializer>();
            builder.Services.AddKafkaConsumer<TelemetryFrame, LiveFrameHandler>(GetLiveConsumerSettings(builder.Configuration));

            return builder;
        }

        private static KafkaConsumerSettings GetLiveConsumerSettings(IConfiguration configuration)
        {
            return configuration.GetSection(LiveConsumerSection).Get<KafkaConsumerSettings>() ?? new KafkaConsumerSettings();
        }
    }
}
