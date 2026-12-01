using RabbitMQ.Client;

namespace MasterProgulov.Messaging.Abstractions;

public interface IRabbitMqConnectionProvider : IDisposable
{
    IConnection GetConnection();
}
