using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using ProcessingService.Logic;

namespace ProcessingService.Consumers;

public class CargaMasivaConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CargaMasivaConsumer> _logger;

    public CargaMasivaConsumer(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<CargaMasivaConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory() 
        { 
            HostName = _configuration["RabbitMQ:HostName"]!,
            UserName = _configuration["RabbitMQ:UserName"]!,
            Password = _configuration["RabbitMQ:Password"]!,
            DispatchConsumersAsync = true
        };

        IConnection? connection = null;
        IModel? channel = null;

        while (!stoppingToken.IsCancellationRequested && connection == null)
        {
            try
            {
                connection = factory.CreateConnection();
                channel = connection.CreateModel();
                _logger.LogInformation("Connected to RabbitMQ successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"RabbitMQ not ready. Retrying in 5s... {ex.Message}");
                await Task.Delay(5000, stoppingToken);
            }
        }

        if (channel == null || connection == null) return;

        channel.QueueDeclare(queue: _configuration["RabbitMQ:InputQueue"],
                             durable: true,
                             exclusive: false,
                             autoDelete: false,
                             arguments: null);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var request = JsonSerializer.Deserialize<CargaRequest>(message);

            if (request != null)
            {
                using var scope = _serviceProvider.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ExcelProcessor>();
                
                _logger.LogInformation($"Processing Carga {request.IdCarga} for user {request.Usuario}");
                
                bool success = await processor.ProcessExcelAsync(request.IdCarga, request.RutaArchivo, request.Usuario);
                
                if (success)
                {
                    _logger.LogInformation($"Carga {request.IdCarga} processed successfully. Publishing notification.");
                }
                else
                {
                    _logger.LogWarning($"Carga {request.IdCarga} failed or was rejected. Publishing failure notification.");
                }
                
                PublishNotification(channel, request.IdCarga, request.Usuario, success);
            }

            channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        channel.BasicConsume(queue: _configuration["RabbitMQ:InputQueue"],
                             autoAck: false,
                             consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private void PublishNotification(IModel channel, int idCarga, string usuario, bool success)
    {
        // Ensure the queue exists before publishing, in case NotificationService hasn't started yet
        channel.QueueDeclare(queue: _configuration["RabbitMQ:OutputQueue"], durable: true, exclusive: false, autoDelete: false, arguments: null);
        
        var notification = new { IdCarga = idCarga, Usuario = usuario, FechaFin = DateTime.UtcNow, Exito = success };
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(notification));
        
        channel.BasicPublish(exchange: "",
                             routingKey: _configuration["RabbitMQ:OutputQueue"],
                             basicProperties: null,
                             body: body);
    }
}

public record CargaRequest(int IdCarga, string RutaArchivo, string Usuario);
