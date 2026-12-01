using System.Text.Json;
using System.Text.Json.Serialization;
using MasterProgulov.Contracts.Events;
using MasterProgulov.HistoryService.Abstractions;
using MasterProgulov.HistoryService.Options;
using MasterProgulov.Messaging.Abstractions;
using MasterProgulov.Messaging.Options;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MasterProgulov.HistoryService.Services;

public sealed class RabbitMqHistoryConsumer : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private readonly IHistoryBarrierStore _store;
    private readonly RabbitMqOptions _rabbitOptions;
    private readonly HistoryServiceOptions _serviceOptions;
    private readonly ILogger<RabbitMqHistoryConsumer> _logger;
    private IModel? _channel;

    public RabbitMqHistoryConsumer(
        IRabbitMqConnectionProvider connectionProvider,
        IHistoryBarrierStore store,
        IOptions<RabbitMqOptions> rabbitOptions,
        IOptions<HistoryServiceOptions> serviceOptions,
        ILogger<RabbitMqHistoryConsumer> logger)
    {
        _connectionProvider = connectionProvider;
        _store = store;
        _rabbitOptions = rabbitOptions.Value;
        _serviceOptions = serviceOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_serviceOptions.EnableRabbitMqConsumer)
        {
            _logger.LogInformation("RabbitMQ consumer отключён конфигурацией (EnableRabbitMqConsumer=false).");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                StartConsuming(stoppingToken);
                break;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    ex,
                    "RabbitMQ пока недоступен ({Host}:{Port}). Повторная попытка через 2 секунды...",
                    _rabbitOptions.HostName,
                    _rabbitOptions.Port);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private void StartConsuming(CancellationToken stoppingToken)
    {
        var connection = _connectionProvider.GetConnection();
        _channel = connection.CreateModel();
        _channel.QueueDeclare(
            queue: _rabbitOptions.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 16, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                if (_serviceOptions.SimulatedConsumerDelayMs > 0)
                {
                    await Task.Delay(_serviceOptions.SimulatedConsumerDelayMs, stoppingToken);
                }

                var evt = JsonSerializer.Deserialize<SubjectAskedEvent>(ea.Body.Span, JsonOptions);
                if (evt is null)
                {
                    _logger.LogWarning("Получено пустое сообщение из очереди {Queue}.", _rabbitOptions.QueueName);
                    _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                _store.Record(evt.SessionId, evt.DayNumber, evt.Subject, evt.WasAsked);
                _channel.BasicAck(ea.DeliveryTag, multiple: false);

                _logger.LogDebug(
                    "Обработано событие из очереди: session={SessionId}, day={Day}, subject={Subject}, asked={WasAsked}",
                    evt.SessionId,
                    evt.DayNumber,
                    evt.Subject,
                    evt.WasAsked);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки сообщения из очереди {Queue}.", _rabbitOptions.QueueName);
                _channel?.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(
            queue: _rabbitOptions.QueueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("RabbitMQ consumer запущен и слушает очередь {Queue}.", _rabbitOptions.QueueName);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}
