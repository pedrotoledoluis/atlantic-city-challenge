using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace ControlService.Services;

public interface IMessagePublisher
{
    void Publish<T>(T message, string queueName);
}

public class RabbitMQPublisher : IMessagePublisher
{
    private readonly string _hostName;
    private readonly string _userName;
    private readonly string _password;

    public RabbitMQPublisher(IConfiguration configuration)
    {
        _hostName = configuration["RabbitMQ:HostName"]!;
        _userName = configuration["RabbitMQ:UserName"]!;
        _password = configuration["RabbitMQ:Password"]!;
    }

    public void Publish<T>(T message, string queueName)
    {
        var factory = new ConnectionFactory() 
        { 
            HostName = _hostName,
            UserName = _userName,
            Password = _password
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(queue: queueName,
                             durable: true,
                             exclusive: false,
                             autoDelete: false,
                             arguments: null);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        channel.BasicPublish(exchange: "",
                             routingKey: queueName,
                             basicProperties: null,
                             body: body);
    }
}
