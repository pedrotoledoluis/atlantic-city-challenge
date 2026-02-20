using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using MailKit.Net.Smtp;
using MimeKit;
using Dapper;
using Microsoft.Data.SqlClient;

namespace NotificationService.Consumers;

public class NotificationConsumer : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<NotificationConsumer> _logger;

    public NotificationConsumer(IConfiguration configuration, ILogger<NotificationConsumer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Retry connecting to RabbitMQ on startup (it may not be ready yet)
        IConnection? connection = null;
        var factory = new ConnectionFactory()
        {
            HostName = _configuration["RabbitMQ:HostName"]!,
            UserName = _configuration["RabbitMQ:UserName"]!,
            Password = _configuration["RabbitMQ:Password"]!,
            DispatchConsumersAsync = true
        };

        for (int attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                connection = factory.CreateConnection();
                _logger.LogInformation("Connected to RabbitMQ on attempt {Attempt}", attempt);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("RabbitMQ not ready (attempt {Attempt}/10): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        if (connection == null)
        {
            _logger.LogError("Could not connect to RabbitMQ after 10 attempts. NotificationService stopping.");
            return;
        }

        using var channel = connection.CreateModel();

        channel.QueueDeclare(queue: _configuration["RabbitMQ:QueueName"],
                             durable: true,
                             exclusive: false,
                             autoDelete: false,
                             arguments: null);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var notification = JsonSerializer.Deserialize<NotificationMessage>(message);

            if (notification != null)
            {
                _logger.LogInformation("Sending notification to {Usuario} for Carga {IdCarga}. Success: {Exito}", notification.Usuario, notification.IdCarga, notification.Exito);

                try
                {
                    // 1. Send Email with MailKit
                    await SendEmailAsync(notification.Usuario, notification.IdCarga, notification.Exito);
                    _logger.LogInformation("Email sent successfully to {Usuario}", notification.Usuario);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send email to {Usuario}: {Message}", notification.Usuario, ex.Message);
                }

                // 2. Update DB to "Notificado" only if it was successful (preserve 'Rechazado' state for UI)
                await UpdateStatusAsync(notification.IdCarga, notification.Exito);
            }

            channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        channel.BasicConsume(queue: _configuration["RabbitMQ:QueueName"],
                             autoAck: false,
                             consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }

        connection.Dispose();
    }

    private async Task SendEmailAsync(string email, int idCarga, bool success)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(
            _configuration["SmtpSettings:SenderName"],
            _configuration["SmtpSettings:SenderEmail"]
        ));
        message.To.Add(new MailboxAddress("", email));
        message.Subject = success ? "✅ Carga de Datos Finalizada - Atlantic City" : "❌ Carga de Datos Rechazada - Atlantic City";

        message.Body = new TextPart("plain")
        {
            Text = success 
                ? $"Hola,\n\nTu carga de datos con ID #{idCarga} ha finalizado correctamente.\n\nYa puedes revisar los resultados en el sistema.\n\n— Atlantic City Challenge"
                : $"Hola,\n\nTu carga de datos con ID #{idCarga} ha sido rechazada debido a errores de validación.\n\nPor favor, revisa los detalles en el historial de cargas del sistema para corregir el archivo.\n\n— Atlantic City"
        };

        using var client = new SmtpClient();
        var server = _configuration["SmtpSettings:Server"]!;
        var port = int.Parse(_configuration["SmtpSettings:Port"] ?? "587");
        var useSsl = bool.Parse(_configuration["SmtpSettings:UseSsl"] ?? "false");

        _logger.LogInformation("Connecting to SMTP server {Server}:{Port} UseSsl={UseSsl}", server, port, useSsl);

        // Port 587 = STARTTLS, port 465 = SSL/TLS, other = None
        var socketOptions = port == 465
            ? MailKit.Security.SecureSocketOptions.SslOnConnect
            : (useSsl ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.None);

        await client.ConnectAsync(server, port, socketOptions);

        // Authenticate if credentials are provided
        var username = _configuration["SmtpSettings:Username"];
        var password = _configuration["SmtpSettings:Password"];
        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            _logger.LogInformation("Authenticating as {Username}", username);
            await client.AuthenticateAsync(username, password);
        }

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }

    private async Task UpdateStatusAsync(int idCarga, bool success)
    {
        if (!success) return; // Keep it as 'Rechazado'
        
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        using var db = new SqlConnection(connectionString);
        await db.OpenAsync();
        await db.ExecuteAsync("UPDATE CargaArchivo SET Estado = 'Notificado' WHERE Id = @Id", new { Id = idCarga });
    }
}

public record NotificationMessage(int IdCarga, string Usuario, DateTime FechaFin, bool Exito);
