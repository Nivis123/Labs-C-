using System.Text.Json;
using System.Text.Json.Serialization;
using MasterProgulov.Contracts.Events;
using MasterProgulov.Messaging.Abstractions;
using MasterProgulov.Messaging.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MasterProgulov.Messaging.Services;

public sealed class RabbitMqHistoryEventPublisher : IHistoryEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqHistoryEventPublisher> _logger;
    private readonly object _channelLock = new();
    private IModel? _channel;
    private bool _disposed;

    public RabbitMqHistoryEventPublisher(
        IRabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqHistoryEventPublisher> logger)
    {
        _connectionProvider = connectionProvider;
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishAsync(SubjectAskedEvent message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(_disposed, this);

        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);

        lock (_channelLock)
        {
            var channel = EnsureChannel();
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";

            channel.BasicPublish(
                exchange: string.Empty,
                routingKey: _options.QueueName,
                basicProperties: properties,
                body: body);
        }

        _logger.LogDebug(
            "Опубликовано в очередь {Queue}: session={SessionId}, day={Day}, subject={Subject}, asked={WasAsked}",
            _options.QueueName,
            message.SessionId,
            message.DayNumber,
            message.Subject,
            message.WasAsked);

        return Task.CompletedTask;
    }

    private IModel EnsureChannel()
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        _channel?.Dispose();
        var connection = _connectionProvider.GetConnection();
        _channel = connection.CreateModel();
        _channel.QueueDeclare(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        return _channel;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_channelLock)
        {
            _disposed = true;
            _channel?.Dispose();
            _channel = null;
        }
    }
}
