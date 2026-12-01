namespace MasterProgulov.HistoryService.Options;

public sealed class HistoryServiceOptions
{
    public const string SectionName = "HistoryService";


    public int WaitTimeoutSeconds { get; set; } = 30;


    public int SimulatedConsumerDelayMs { get; set; } = 0;


    public bool EnableRabbitMqConsumer { get; set; } = true;
}
