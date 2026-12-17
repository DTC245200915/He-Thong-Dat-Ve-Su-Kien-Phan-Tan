using Microsoft.EntityFrameworkCore;
using Ticket.Api.Data;
using Ticket.Api.DTOs;
using Ticket.Api.Models;
using Ticket.Api.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký OpenAPI
builder.Services.AddOpenApi();

// Đăng ký dịch vụ gửi thông điệp RabbitMQ
builder.Services.AddSingleton<RabbitMqPublisher>();

// Tuần 6: Đăng ký dịch vụ tự động phục hồi Booking Pending
builder.Services.AddHostedService<BookingRecoveryService>();

// Kết nối PostgreSQL
builder.Services.AddDbContext<TicketDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Khởi tạo và cập nhật cơ sở dữ liệu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<TicketDbContext>();

    // Tự động áp dụng các Migration chưa được thực hiện
    await db.Database.MigrateAsync();

    app.Logger.LogInformation(
        "Database migration completed successfully.");

    // Khởi tạo dữ liệu mẫu trong môi trường Development
    if (app.Environment.IsDevelopment())
    {
        SeedData.Initialize(db);

        app.Logger.LogInformation(
            "Seed data initialized successfully.");
    }
}

// Cấu hình OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Kiểm tra trạng thái API
app.MapGet("/", () => Results.Ok(new
{
    message = "Ticket API is running",
    status = "OK"
}));

// Kiểm tra kết nối database
app.MapGet("/db-check", async (TicketDbContext db) =>
{
    return Results.Ok(new
    {
        database = "PostgreSQL",
        connected = await db.Database.CanConnectAsync()
    });
});

// Lấy danh sách sự kiện
app.MapGet("/events", async (TicketDbContext db) =>
{
    var events = await db.Events.ToListAsync();

    return Results.Ok(events);
});

// Lấy chi tiết sự kiện theo ID
app.MapGet("/events/{id:int}", async (int id, TicketDbContext db) =>
{
    var item = await db.Events.FindAsync(id);

    if (item == null)
    {
        return Results.NotFound(new
        {
            message = "Event not found"
        });
    }

    return Results.Ok(item);
});

// API đặt vé sự kiện
app.MapPost("/bookings", async (
    CreateBookingRequest request,
    TicketDbContext db,
    RabbitMqPublisher publisher,
    ILogger<Program> logger) =>
{
    // Kiểm tra số lượng vé
    if (request.Quantity <= 0)
    {
        return Results.BadRequest(new
        {
            message = "Quantity must be greater than 0"
        });
    }

    // Kiểm tra sự kiện
    var eventItem = await db.Events.FindAsync(request.EventId);

    if (eventItem == null)
    {
        return Results.NotFound(new
        {
            message = "Event not found"
        });
    }

    // Kiểm tra người dùng
    var user = await db.Users.FindAsync(request.UserId);

    if (user == null)
    {
        return Results.NotFound(new
        {
            message = "User not found"
        });
    }

    // Tạo yêu cầu đặt vé
    var booking = new Booking
    {
        EventId = request.EventId,
        UserId = request.UserId,
        Quantity = request.Quantity,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow
    };

    // Lưu yêu cầu đặt vé vào PostgreSQL
    db.Bookings.Add(booking);
    await db.SaveChangesAsync();

    // Tạo thông điệp gửi đến RabbitMQ
    var message = new BookingMessage(
        booking.Id,
        booking.EventId,
        booking.UserId,
        booking.Quantity
    );

    // Gửi thông điệp vào hàng đợi RabbitMQ
    try
    {
        await publisher.PublishAsync(message);

        logger.LogInformation(
            "Booking {BookingId} sent to RabbitMQ",
            booking.Id);
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "Failed to publish booking {BookingId}",
            booking.Id);

        return Results.Json(new
        {
            bookingId = booking.Id,
            status = booking.Status,
            message = "Booking saved but message delivery could not be confirmed"
        }, statusCode: 503);
    }

    // Trả về kết quả tiếp nhận yêu cầu đặt vé
    return Results.Created($"/bookings/{booking.Id}", new
    {
        booking.Id,
        booking.EventId,
        booking.UserId,
        booking.Quantity,
        booking.Status,
        booking.CreatedAt
    });
});

// Tra cứu trạng thái đặt vé
app.MapGet("/bookings/{id:int}", async (
    int id, TicketDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);

    if (booking == null)
    {
        return Results.NotFound(new
        {
            message = "Booking not found"
        });
    }

    return Results.Ok(new
    {
        booking.Id,
        booking.EventId,
        booking.UserId,
        booking.Quantity,
        booking.Status,
        booking.CreatedAt
    });
});

// Lấy danh sách đặt vé theo người dùng
app.MapGet("/users/{userId:int}/bookings", async (
    int userId, TicketDbContext db) =>
{
    var user = await db.Users.FindAsync(userId);

    if (user == null)
    {
        return Results.NotFound(new
        {
            message = "User not found"
        });
    }

    var bookings = await db.Bookings
        .Where(b => b.UserId == userId)
        .OrderByDescending(b => b.CreatedAt)
        .Select(b => new
        {
            b.Id,
            b.EventId,
            EventName = b.Event.Name,
            b.UserId,
            b.Quantity,
            b.Status,
            b.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(bookings);
});

app.Run();