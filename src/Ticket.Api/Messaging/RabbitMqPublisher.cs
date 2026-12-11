using System.Text.Json;
using RabbitMQ.Client;

namespace Ticket.Api.Messaging;

public sealed class RabbitMqPublisher(
    IConfiguration configuration,
    ILogger<RabbitMqPublisher> logger)
{
    public async Task PublishAsync(
        BookingMessage message,
        CancellationToken cancellationToken = default)
    {
        // Đọc cấu hình RabbitMQ
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"]
                ?? "localhost",

            Port = configuration.GetValue<int>(
                "RabbitMQ:Port", 5672),

            UserName = configuration["RabbitMQ:UserName"]
                ?? throw new InvalidOperationException(
                    "Missing RabbitMQ username"),

            Password = configuration["RabbitMQ:Password"]
                ?? throw new InvalidOperationException(
                    "Missing RabbitMQ password")
        };

        var queueName = configuration["RabbitMQ:QueueName"]
            ?? "booking.requests";

        // Kết nối RabbitMQ
        await using var connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        // Tạo channel và bật Publisher Confirms
        await using var channel =
            await connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken);

        // Khai báo hàng đợi
        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Chuyển thông điệp thành JSON
        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        // Cấu hình thông điệp
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };

        // Gửi thông điệp vào RabbitMQ
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: queueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Published booking {BookingId} to queue {QueueName}",
            message.BookingId,
            queueName);
    }
}