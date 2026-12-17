using Microsoft.EntityFrameworkCore;
using Ticket.Api.Data;

namespace Ticket.Api.Messaging;

public sealed class BookingRecoveryService(
    IServiceScopeFactory scopeFactory,
    RabbitMqPublisher publisher,
    ILogger<BookingRecoveryService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Booking Recovery Service started");

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(30));

        try
        {
            while (await timer.WaitForNextTickAsync(
                stoppingToken))
            {
                try
                {
                    await RecoverPendingBookingsAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Booking recovery failed");
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Service is stopping
        }
    }

    private async Task RecoverPendingBookingsAsync(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<TicketDbContext>();

        var cutoff = DateTime.UtcNow.AddSeconds(-30);

        // Find old pending bookings
        var bookings = await db.Bookings
            .AsNoTracking()
            .Where(b =>
                b.Status == "Pending" &&
                b.CreatedAt <= cutoff)
            .OrderBy(b => b.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var booking in bookings)
        {
            var message = new BookingMessage(
                booking.Id,
                booking.EventId,
                booking.UserId,
                booking.Quantity);

            try
            {
                await publisher.PublishAsync(
                    message,
                    cancellationToken);

                logger.LogInformation(
                    "Recovered pending booking {BookingId}",
                    booking.Id);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Cannot recover booking {BookingId}. Will retry later",
                    booking.Id);

                break;
            }
        }
    }
}