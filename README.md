# ⚙️ CueMasters API

Hệ thống Backend mạnh mẽ hỗ trợ quản lý đặt bàn bida, xử lý thanh toán và cập nhật trạng thái thời gian thực.

## Công nghệ sử dụng

- **Framework:** .NET 10.0 Web API
- **Database:** SQL Server
- **ORM:** Entity Framework Core
- **Auth:** JWT (JSON Web Token)
- **Real-time:** SignalR Hubs
- **Validation:** FluentValidation patterns

## Hướng dẫn cài đặt

### Yêu cầu môi trường

- .NET 10 SDK
- SQL Server
- `dotnet-ef` CLI tool

1. **Clone repository**

   ```bash
   git clone https://github.com/phunguyen2005/BE_Cuemasters.git
   cd BE_Cuemasters
   ```

2. **Khôi phục package**

   ```bash
   dotnet restore
   ```

3. **Cài `dotnet ef` nếu máy chưa có**

   ```bash
   dotnet tool install --global dotnet-ef
   ```

4. **Tạo file cấu hình local**
   - Tạo file `appsettings.Development.json` tại thư mục gốc.
   - Có thể sao chép từ `appsettings.json` rồi chỉnh lại các giá trị bên dưới.

   ```json
   {
     "Logging": {
       "LogLevel": {
         "Default": "Information",
         "Microsoft.AspNetCore": "Warning"
       }
     },
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=BilliardsBookingDB;User Id=sa;Password=YourStrongPassword123!;TrustServerCertificate=True;"
     },
     "JwtSettings": {
       "SecretKey": "your_super_secret_key_at_least_32_characters_long",
       "Issuer": "BilliardsBookingAPI",
       "Audience": "BilliardsBookingClients",
       "ExpiryMinutes": 1440
     },
     "Cors": {
       "AllowedOrigins": "http://localhost:5173,http://localhost:3000"
     }
   }
   ```

   Cần cập nhật:
   - `ConnectionStrings:DefaultConnection`: chuỗi kết nối SQL Server của bạn.
   - `JwtSettings:SecretKey`: khóa bí mật dài tối thiểu 32 ký tự.
   - `Cors:AllowedOrigins`: domain frontend nếu khác mặc định.

5. **Chạy migration để tạo/cập nhật database**

   ```bash
   dotnet ef database update
   ```

6. **Khởi động ứng dụng**

   ```bash
   dotnet run
   ```

7. **Truy cập Swagger khi chạy local**
   - `https://localhost:xxxx/swagger` hoặc `http://localhost:xxxx/swagger`

### Lưu ý

- Nếu chạy bằng .NET 9 SDK, project sẽ lỗi vì hiện tại đang target `net10.0`.
- Chuỗi kết nối mặc định trong `appsettings.json` dùng `Trusted_Connection=True`, phù hợp chủ yếu với môi trường Windows cục bộ.

## 📡 API Endpoints chính

- `POST /api/auth/login`: Đăng nhập & cấp token.
- `GET /api/tables`: Lấy danh sách bàn & trạng thái thời gian thực.
- `POST /api/bookings`: Đặt bàn mới.
- `PUT /api/admin/bookings/{id}/checkout`: Thanh toán và kết thúc phiên chơi.
