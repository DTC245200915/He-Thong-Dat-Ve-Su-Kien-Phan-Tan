
# ĐỀ TÀI 03 - HỆ THỐNG ĐẶT VÉ SỰ KIỆN PHÂN TÁN

## 1. Giới thiệu đề tài

Đồ án cá nhân thuộc học phần Phát triển ứng dụng phân tán.

Hệ thống đặt vé sự kiện phân tán được xây dựng nhằm hỗ trợ người dùng tra cứu thông tin sự kiện, xem số lượng vé còn lại, gửi yêu cầu đặt vé và theo dõi trạng thái đặt vé.

Hệ thống được thiết kế theo kiến trúc phân tán, trong đó các thành phần được tổ chức thành những project riêng biệt, có nhiệm vụ và trách nhiệm cụ thể.

## 2. Mục tiêu đề tài

- Xây dựng hệ thống đặt vé sự kiện theo kiến trúc phân tán.
- Xây dựng REST API bằng ASP.NET Core Minimal API.
- Quản lý dữ liệu sự kiện, người dùng và yêu cầu đặt vé.
- Tách biệt các thành phần tiếp nhận và xử lý yêu cầu.
- Quản lý mã nguồn và theo dõi tiến độ phát triển bằng GitHub.

## 3. Công nghệ đã sử dụng

| Công nghệ | Mục đích sử dụng |
|-----------|-----------------|
| C# | Ngôn ngữ lập trình |
| .NET 10 | Nền tảng phát triển ứng dụng |
| ASP.NET Core Minimal API | Xây dựng REST API |
| Entity Framework Core | Truy vấn và quản lý dữ liệu |
| PostgreSQL | Lưu trữ dữ liệu |
| Npgsql | Kết nối EF Core với PostgreSQL |
| pgAdmin 4 | Quản lý cơ sở dữ liệu |
| Visual Studio Code | Phát triển mã nguồn |
| Postman | Kiểm thử API |
| Git và GitHub | Quản lý mã nguồn |

## 4. Cấu trúc dự án

```text
He-Thong-Dat-Ve-Su-Kien-Phan-Tan/
│
├── src/
│   ├── Ticket.Api/
│   │   ├── Data/
│   │   │   ├── TicketDbContext.cs
│   │   │   └── SeedData.cs
│   │   ├── DTOs/
│   │   │   └── CreateBookingRequest.cs
│   │   ├── Models/
│   │   │   ├── Event.cs
│   │   │   ├── User.cs
│   │   │   └── Booking.cs
│   │   ├── Migrations/
│   │   ├── Properties/
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── Ticket.Api.csproj
│   │
│   ├── Booking.Worker/
│   └── Ticket.Client/
│
├── TicketSystem.slnx
├── .gitignore
└── README.md
```

### 4.1. Ticket.Api

Thành phần cung cấp REST API, tiếp nhận yêu cầu từ phía Client, kiểm tra dữ liệu đầu vào và thực hiện các thao tác với cơ sở dữ liệu.

### 4.2. Booking.Worker

Project Worker Service đã được khởi tạo để phục vụ quá trình xử lý yêu cầu đặt vé bất đồng bộ trong các giai đoạn tiếp theo.

### 4.3. Ticket.Client

Project Console Application đã được khởi tạo để xây dựng ứng dụng khách giao tiếp với Ticket API.

## 5. Thiết kế cơ sở dữ liệu

Hệ thống sử dụng PostgreSQL với cơ sở dữ liệu TicketSystemDb.

Cơ sở dữ liệu gồm ba bảng nghiệp vụ chính.

### 5.1. Bảng Events

Lưu trữ thông tin các sự kiện.

| Thuộc tính | Kiểu dữ liệu C# | Mô tả |
|------------|----------------|-------|
| Id | int | Khóa chính |
| Name | string | Tên sự kiện |
| Description | string | Mô tả sự kiện |
| StartTime | DateTime | Thời gian tổ chức |
| Location | string | Địa điểm tổ chức |
| TotalTickets | int | Tổng số vé |
| AvailableTickets | int | Số vé còn lại |

### 5.2. Bảng Users

Lưu trữ thông tin người dùng.

| Thuộc tính | Kiểu dữ liệu C# | Mô tả |
|------------|----------------|-------|
| Id | int | Khóa chính |
| FullName | string | Họ và tên |
| Email | string | Địa chỉ email |
| PhoneNumber | string | Số điện thoại |

### 5.3. Bảng Bookings

Lưu trữ thông tin yêu cầu đặt vé.

| Thuộc tính | Kiểu dữ liệu C# | Mô tả |
|------------|----------------|-------|
| Id | int | Khóa chính |
| EventId | int | Khóa ngoại đến Events |
| UserId | int | Khóa ngoại đến Users |
| Quantity | int | Số lượng vé đặt |
| Status | string | Trạng thái đặt vé |
| CreatedAt | DateTime | Thời gian tạo yêu cầu |

### 5.4. Quan hệ giữa các bảng

```text
Events (1) -------- (N) Bookings
Users  (1) -------- (N) Bookings
```

- Một sự kiện có thể có nhiều yêu cầu đặt vé.
- Một người dùng có thể thực hiện nhiều lần đặt vé.
- Mỗi yêu cầu đặt vé thuộc về một sự kiện và một người dùng.

### 5.5. Entity Framework Core

TicketDbContext được xây dựng để quản lý các thực thể:

- Events.
- Users.
- Bookings.

Sử dụng phương pháp Code First và Migration để tạo cấu trúc cơ sở dữ liệu PostgreSQL từ các Model trong mã nguồn.

## 6. Dữ liệu mẫu

Sử dụng lớp SeedData để khởi tạo dữ liệu phục vụ quá trình kiểm thử.

### 6.1. Danh sách sự kiện

| Tên sự kiện | Địa điểm | Tổng số vé ban đầu |
|-------------|----------|-------------------|
| Đêm nhạc sinh viên 2026 | Thái Nguyên | 200 |
| Hội thảo công nghệ AI | ICTU - Thái Nguyên | 100 |
| Ngày hội việc làm IT | Thái Nguyên | 300 |

### 6.2. Danh sách người dùng

| Họ và tên | Email |
|-----------|-------|
| Nguyễn Văn An | an@example.com |
| Trần Thị Mai | mai@example.com |

Dữ liệu mẫu được khởi tạo khi API chạy trong môi trường Development và bảng tương ứng chưa có dữ liệu.

## 7. Các API đã xây dựng

| Method | Endpoint | Chức năng |
|--------|----------|-----------|
| GET | / | Kiểm tra trạng thái API |
| GET | /db-check | Kiểm tra kết nối PostgreSQL |
| GET | /events | Lấy danh sách sự kiện |
| GET | /events/{id} | Lấy chi tiết sự kiện |
| POST | /bookings | Tạo yêu cầu đặt vé |
| GET | /bookings/{id} | Tra cứu trạng thái đặt vé |
| GET | /users/{userId}/bookings | Lấy danh sách đặt vé theo người dùng |

### 7.1. Kiểm tra trạng thái API

```http
GET /
```

Kết quả trả về:

```json
{
  "message": "Ticket API is running",
  "status": "OK"
}
```

### 7.2. Kiểm tra kết nối cơ sở dữ liệu

```http
GET /db-check
```

Kết quả khi kết nối thành công:

```json
{
  "database": "PostgreSQL",
  "connected": true
}
```

### 7.3. Lấy danh sách sự kiện

```http
GET /events
```

API trả về danh sách sự kiện trong PostgreSQL, bao gồm thông tin sự kiện, tổng số vé và số vé còn lại.

### 7.4. Lấy chi tiết sự kiện

```http
GET /events/1
```

API tìm kiếm sự kiện theo ID.

- HTTP 200 OK: Tìm thấy sự kiện.
- HTTP 404 Not Found: Không tìm thấy sự kiện.

### 7.5. Tạo yêu cầu đặt vé

```http
POST /bookings
```

Request Body:

```json
{
  "eventId": 1,
  "userId": 1,
  "quantity": 2
}
```

Quy trình xử lý hiện tại:

1. Tiếp nhận dữ liệu thông qua CreateBookingRequest.
2. Kiểm tra số lượng vé phải lớn hơn 0.
3. Kiểm tra sự kiện có tồn tại hay không.
4. Kiểm tra người dùng có tồn tại hay không.
5. Tạo yêu cầu đặt vé với trạng thái Pending.
6. Lưu yêu cầu vào PostgreSQL.
7. Trả về HTTP 201 Created.

Các mã trạng thái được xử lý:

| HTTP Status | Ý nghĩa |
|-------------|---------|
| 201 Created | Tạo yêu cầu thành công |
| 400 Bad Request | Số lượng vé không hợp lệ |
| 404 Not Found | Không tìm thấy sự kiện hoặc người dùng |

Ở giai đoạn hiện tại, API mới thực hiện tiếp nhận và lưu yêu cầu đặt vé. Yêu cầu chưa được xác nhận và số lượng vé chưa bị trừ.

### 7.6. Tra cứu trạng thái đặt vé

```http
GET /bookings/1
```

API trả về thông tin yêu cầu đặt vé, bao gồm:

- Mã đặt vé.
- Mã sự kiện.
- Mã người dùng.
- Số lượng vé.
- Trạng thái đặt vé.
- Thời gian tạo yêu cầu.

### 7.7. Danh sách đặt vé theo người dùng

```http
GET /users/1/bookings
```

API kiểm tra người dùng và trả về danh sách yêu cầu đặt vé tương ứng, được sắp xếp theo thời gian tạo mới nhất.

## 8. Kiểm tra dữ liệu đầu vào

Sử dụng DTO CreateBookingRequest để tiếp nhận dữ liệu từ Client.

DTO bao gồm:

- EventId.
- UserId.
- Quantity.

Các thuộc tính Id, Status và CreatedAt được hệ thống tự thiết lập.

API thực hiện kiểm tra số lượng vé, sự tồn tại của sự kiện và người dùng trước khi lưu yêu cầu đặt vé.

## 9. Cấu hình môi trường

Thông tin kết nối PostgreSQL được quản lý thông qua .NET User Secrets trong môi trường Development.

Connection String được đọc từ Configuration thay vì ghi trực tiếp trong mã nguồn.

File .gitignore được sử dụng để loại trừ các thư mục và file không cần thiết như:

- bin/
- obj/
- .vs/
- .env
- Các file log và file tạm.

## 10. Hướng dẫn cài đặt và chạy

### 10.1. Yêu cầu môi trường

- .NET SDK 10.
- PostgreSQL.
- pgAdmin 4.
- Visual Studio Code.
- Git.
- Postman.

### 10.2. Clone repository

```bash
git clone https://github.com/DTC245200915/He-Thong-Dat-Ve-Su-Kien-Phan-Tan.git
```

```bash
cd He-Thong-Dat-Ve-Su-Kien-Phan-Tan
```

### 10.3. Khôi phục thư viện và build

```bash
dotnet restore
dotnet build
```

### 10.4. Cấu hình PostgreSQL

Tạo cơ sở dữ liệu TicketSystemDb.

Cấu hình ConnectionStrings:DefaultConnection bằng User Secrets với thông tin PostgreSQL tương ứng trên máy cá nhân.

### 10.5. Cập nhật cơ sở dữ liệu

Cài đặt dotnet-ef phiên bản tương thích với EF Core 10 nếu chưa có.

```bash
dotnet ef database update --project src/Ticket.Api --startup-project src/Ticket.Api
```

### 10.6. Khởi chạy Ticket API

```bash
dotnet run --project src/Ticket.Api --urls http://localhost:5100
```

Địa chỉ API:

```text
http://localhost:5100
```

## 11. Kết quả thực hiện

- Build thành công Solution .NET 10.
- Kết nối thành công với PostgreSQL.
- Tạo được các bảng Events, Users và Bookings.
- Khởi tạo được dữ liệu mẫu.
- Xây dựng được các API tra cứu sự kiện.
- Tạo thành công yêu cầu đặt vé bằng Postman.
- Lưu yêu cầu đặt vé với trạng thái Pending.
- Kiểm tra được dữ liệu đặt vé trong pgAdmin.
- Xây dựng API tra cứu trạng thái đặt vé.
- Xây dựng API lấy danh sách đặt vé theo người dùng.
- Đưa mã nguồn lên GitHub.

## 12. Tiến độ thực hiện

### Tuần 1 - Khởi tạo dự án

- [x] Khảo sát và xác định yêu cầu đề tài.
- [x] Lựa chọn công nghệ phát triển.
- [x] Khởi tạo Solution .NET 10.
- [x] Khởi tạo Ticket.Api.
- [x] Khởi tạo Booking.Worker.
- [x] Khởi tạo Ticket.Client.

### Tuần 2 - Xây dựng nền tảng cơ sở dữ liệu

- [x] Khởi tạo Git và kết nối GitHub.
- [x] Cài đặt Entity Framework Core.
- [x] Cài đặt thư viện Npgsql.
- [x] Thiết kế Model Event.
- [x] Thiết kế Model User.
- [x] Thiết kế Model Booking.
- [x] Xây dựng TicketDbContext.
- [x] Cấu hình kết nối PostgreSQL.

### Tuần 3 - Xây dựng và kiểm thử REST API

- [x] Tạo Migration.
- [x] Cập nhật cơ sở dữ liệu PostgreSQL.
- [x] Xây dựng SeedData.
- [x] Khởi tạo dữ liệu sự kiện và người dùng.
- [x] Xây dựng API kiểm tra trạng thái hệ thống.
- [x] Xây dựng API kiểm tra kết nối database.
- [x] Xây dựng API danh sách sự kiện.
- [x] Xây dựng API chi tiết sự kiện.
- [x] Xây dựng DTO CreateBookingRequest.
- [x] Xây dựng API tạo yêu cầu đặt vé.
- [x] Xây dựng API tra cứu trạng thái đặt vé.
- [x] Xây dựng API danh sách đặt vé theo người dùng.
- [x] Kiểm thử tạo yêu cầu đặt vé bằng Postman.
- [x] Kiểm tra dữ liệu bằng pgAdmin.
- [x] Commit và push mã nguồn lên GitHub.

## 13. Thông tin đồ án

- Học phần: Phát triển ứng dụng phân tán.
- Đề tài: 03 - Hệ thống đặt vé sự kiện phân tán.
- Hình thức: Đồ án cá nhân.
- Thời gian thực hiện: 9 tuần.
- Tiến độ hiện tại: Hoàn thành các nội dung nền tảng và REST API của tuần 1 đến tuần 3.
- Trạng thái: Đang phát triển.
### Tuần 4 - Triển khai hệ thống với Docker

- [x] Rà soát và khắc phục các cảnh báo bảo mật của thư viện NuGet.
- [x] Cập nhật Microsoft.OpenApi lên phiên bản 2.7.5.
- [x] Cập nhật System.Security.Cryptography.Pkcs lên phiên bản 9.0.21.
- [x] Kiểm tra và build thành công toàn bộ Solution.
- [x] Kiểm thử lại các REST API bằng Postman.
- [x] Xây dựng Dockerfile cho Ticket.Api.
- [x] Xây dựng Dockerfile cho Booking.Worker.
- [x] Xây dựng Dockerfile cho Ticket.Client.
- [x] Build thành công Docker Image cho cả ba project.
- [x] Tạo file .dockerignore.
- [x] Tách cấu hình môi trường thông qua .env và .env.example.
- [x] Xây dựng file docker-compose.yml.
- [x] Cấu hình Docker Network và Docker Volume.
- [x] Triển khai PostgreSQL trong Docker.
- [x] Triển khai RabbitMQ trong Docker.
- [x] Truy cập thành công RabbitMQ Management.
- [x] Triển khai Ticket API trong Docker.
- [x] Kiểm tra kết nối giữa Ticket API và PostgreSQL.
- [x] Kiểm thử REST API sau khi triển khai bằng Docker Compose.

**Kết quả đạt được:**

Hệ thống đã triển khai thành công Ticket API, PostgreSQL
và RabbitMQ bằng Docker Compose. Ticket API hoạt động
tại cổng 5100 trên máy host và cổng 8080 trong container.
Các chức năng REST API hiện có hoạt động bình thường
sau khi đóng gói và triển khai bằng Docker.