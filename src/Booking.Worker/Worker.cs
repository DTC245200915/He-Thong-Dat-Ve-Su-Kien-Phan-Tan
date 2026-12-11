using System.Text.Json;
using Booking.Worker.Messaging;
using Booking.Worker.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Booking.Worker;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    BookingProcessor processor) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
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
                    "Missing RabbitMQ password"),

            AutomaticRecoveryEnabled = true,

            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };

        var queueName = configuration["RabbitMQ:QueueName"]
            ?? "booking.requests";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Kết nối RabbitMQ
                await using var connection =
                    await factory.CreateConnectionAsync(
                        stoppingToken);

                await using var channel =
                    await connection.CreateChannelAsync(
                        cancellationToken: stoppingToken);

                // Khai báo hàng đợi
                await channel.QueueDeclareAsync(
                    queue: queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                // Nhận từng thông điệp
                await channel.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: 1,
                    global: false,
                    cancellationToken: stoppingToken);

                var consumer =
                    new AsyncEventingBasicConsumer(channel);

                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        // Chuyển JSON thành BookingMessage
                        var message =
                            JsonSerializer.Deserialize<BookingMessage>(
                                ea.Body.ToArray());

                        if (message == null ||
                            message.BookingId <= 0)
                        {
                            logger.LogWarning(
                                "Invalid booking message");

                            await channel.BasicRejectAsync(
                                ea.DeliveryTag,
                                requeue: false,
                                cancellationToken: stoppingToken);

                            return;
                        }

                        logger.LogInformation(
                            "Received booking {BookingId}",
                            message.BookingId);

                        // Xử lý nghiệp vụ đặt vé
                        await processor.ProcessAsync(
                            message,
                            stoppingToken);

                        // Xác nhận đã xử lý thông điệp
                        await channel.BasicAckAsync(
                            ea.DeliveryTag,
                            multiple: false,
                            cancellationToken: stoppingToken);
                    }
                    catch (JsonException ex)
                    {
                        logger.LogError(
                            ex, "Invalid JSON message");

                        await channel.BasicRejectAsync(
                            ea.DeliveryTag,
                            requeue: false,
                            cancellationToken: stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        // Không ACK khi Worker đang dừng
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(
                            ex, "Error processing booking");

                        await Task.Delay(
                            2000, stoppingToken);

                        if (channel.IsOpen)
                        {
                            await channel.BasicNackAsync(
                                ea.DeliveryTag,
                                multiple: false,
                                requeue: true,
                                cancellationToken: stoppingToken);
                        }
                    }
                };

                // Bắt đầu nhận thông điệp
                await channel.BasicConsumeAsync(
                    queue: queueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                logger.LogInformation(
                    "Booking Worker is listening on queue {QueueName}",
                    queueName);

                await Task.Delay(
                    Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "RabbitMQ connection failed. Retrying...");
            }

            if (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}