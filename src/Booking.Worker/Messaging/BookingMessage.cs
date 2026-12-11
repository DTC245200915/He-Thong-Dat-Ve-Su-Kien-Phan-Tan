namespace Booking.Worker.Messaging;

public sealed record BookingMessage(
    int BookingId,
    int EventId,
    int UserId,
    int Quantity
);