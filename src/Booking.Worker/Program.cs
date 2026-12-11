using Booking.Worker;
using Booking.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

// Đăng ký dịch vụ xử lý đặt vé
builder.Services.AddSingleton<BookingProcessor>();

// Đăng ký Background Worker
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();