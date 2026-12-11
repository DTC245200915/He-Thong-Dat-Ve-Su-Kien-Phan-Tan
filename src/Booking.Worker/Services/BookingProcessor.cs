using Booking.Worker.Messaging;
using Npgsql;

namespace Booking.Worker.Services;

public sealed class BookingProcessor(
    IConfiguration configuration,
    ILogger<BookingProcessor> logger)
{
    public async Task ProcessAsync(
        BookingMessage message,
        CancellationToken cancellationToken)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Missing database connection string");

        // Kết nối PostgreSQL
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync(cancellationToken);

        // Bắt đầu transaction
        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        int eventId;
        int userId;
        int quantity;
        string status;

        // Đọc và khóa yêu cầu đặt vé
        const string selectSql = """
            SELECT "EventId", "UserId", "Quantity", "Status"
            FROM "Bookings"
            WHERE "Id" = @bookingId
            FOR UPDATE
            """;

        await using (var command =
            new NpgsqlCommand(selectSql, connection, transaction))
        {
            command.Parameters.AddWithValue(
                "bookingId", message.BookingId);

            await using var reader =
                await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                logger.LogWarning(
                    "Booking {BookingId} not found",
                    message.BookingId);

                return;
            }

            eventId = reader.GetInt32(0);
            userId = reader.GetInt32(1);
            quantity = reader.GetInt32(2);
            status = reader.GetString(3);
        }

        // Kiểm tra tính nhất quán của thông điệp
        if (eventId != message.EventId ||
            userId != message.UserId ||
            quantity != message.Quantity)
        {
            logger.LogWarning(
                "Invalid message for booking {BookingId}",
                message.BookingId);

            return;
        }

        // Không xử lý lại booking đã hoàn thành
        if (status != "Pending")
        {
            logger.LogInformation(
                "Booking {BookingId} already processed",
                message.BookingId);

            return;
        }

        int affectedRows = 0;

        // Kiểm tra và trừ vé nếu đủ số lượng
        if (quantity > 0)
        {
            const string updateEventSql = """
                UPDATE "Events"
                SET "AvailableTickets" =
                    "AvailableTickets" - @quantity
                WHERE "Id" = @eventId
                AND "AvailableTickets" >= @quantity
                """;

            await using var command =
                new NpgsqlCommand(
                    updateEventSql,
                    connection,
                    transaction);

            command.Parameters.AddWithValue(
                "quantity", quantity);

            command.Parameters.AddWithValue(
                "eventId", eventId);

            affectedRows =
                await command.ExecuteNonQueryAsync(
                    cancellationToken);
        }

        // Xác định trạng thái đặt vé
        string newStatus = affectedRows == 1
            ? "Confirmed"
            : "Rejected";

        // Cập nhật trạng thái booking
        const string updateBookingSql = """
            UPDATE "Bookings"
            SET "Status" = @status
            WHERE "Id" = @bookingId
            """;

        await using (var command =
            new NpgsqlCommand(
                updateBookingSql,
                connection,
                transaction))
        {
            command.Parameters.AddWithValue(
                "status", newStatus);

            command.Parameters.AddWithValue(
                "bookingId", message.BookingId);

            await command.ExecuteNonQueryAsync(
                cancellationToken);
        }

        // Lưu toàn bộ thay đổi
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Booking {BookingId} processed: {Status}, Quantity: {Quantity}",
            message.BookingId,
            newStatus,
            quantity);
    }
}