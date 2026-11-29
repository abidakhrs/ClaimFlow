using System.Text.Json;
using ClaimFlow.Api.Messaging;

namespace ClaimFlow.Api.Messaging;

public class KafkaOptions
{
    public const string SectionName = "Kafka";

    public bool Enabled { get; set; }
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string ClientId { get; set; } = "claimflow-api";
    public string ClaimEventsTopic { get; set; } = "claimflow.claim-events";
}

public interface IEventPublisher
{
    Task PublishAsync(string eventType, object payload, CancellationToken cancellationToken = default);
}

public class NullEventPublisher : IEventPublisher
{
    private readonly ILogger<NullEventPublisher> _logger;

    public NullEventPublisher(ILogger<NullEventPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(string eventType, object payload, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Kafka disabled. Skipped publishing {EventType}.", eventType);
        return Task.CompletedTask;
    }
}

public class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly Confluent.Kafka.IProducer<string, string> _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(Microsoft.Extensions.Options.IOptions<KafkaOptions> options, ILogger<KafkaEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
        _producer = new Confluent.Kafka.ProducerBuilder<string, string>(new Confluent.Kafka.ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            ClientId = _options.ClientId
        }).Build();
    }

    public async Task PublishAsync(string eventType, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = JsonSerializer.Serialize(new
            {
                eventType,
                occurredAt = DateTime.UtcNow,
                data = payload
            });

            await _producer.ProduceAsync(
                _options.ClaimEventsTopic,
                new Confluent.Kafka.Message<string, string> { Key = eventType, Value = message },
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Messaging is best-effort: business operations must not fail because Kafka is unavailable.
            _logger.LogWarning(ex, "Failed to publish {EventType} to Kafka.", eventType);
        }
    }

    public void Dispose() => _producer.Dispose();
}
