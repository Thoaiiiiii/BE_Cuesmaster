# ⚙️ CueMasters API - .NET 10 Docker Setup

Hệ thống Backend mạnh mẽ hỗ trợ quản lý đặt bàn bida, xử lý thanh toán và cập nhật trạng thái thời gian thực.

## 🚀 Quick Start with Docker (No .NET Installation Required!)

### Yêu cầu

- Docker Desktop (bao gồm Docker Compose)
- Không cần cài .NET 10 trên máy local!

### Bắt đầu

```bash
cd /home/quocthoaii/BE_Cuemasters
docker-compose up -d
```

Tất cả services sẽ khởi động tự động:

- ✅ SQL Server 2022 (Port 1434)
- ✅ RabbitMQ 3.13 (Ports 5672, 15672)
- ✅ .NET 10 API (Port 9080)

### Kiểm tra Status

```bash
docker-compose ps
docker-compose logs -f api
```

## 📍 Truy cập dịch vụ

### API

- **Base URL:** `http://localhost:9080`
- **Swagger/OpenAPI:** `http://localhost:9080/swagger/index.html`
- **Email Status:** `http://localhost:9080/api/email/status`

### Dịch vụ khác

| Dịch vụ          | Port  | Địa chỉ                |
| ---------------- | ----- | ---------------------- |
| API (.NET 10)    | 9080  | http://localhost:9080  |
| RabbitMQ Console | 15672 | http://localhost:15672 |
| RabbitMQ AMQP    | 5672  | amqp://localhost:5672  |
| SQL Server       | 1434  | localhost:1434         |

## 📧 Email System via Message Queue

### Kiến trúc

```
API → IEmailMessagePublisher → RabbitMQ Queue → EmailMessageConsumerWorker → SMTP Server
```

### Hàng đợi RabbitMQ

- **`cuemasters.email.send`** - Hàng đợi chính
- **`cuemasters.email.retry`** - Hàng đợi retry (tối đa 5 lần)
- **`cuemasters.email.dead`** - Dead letter queue (email thất bại)

### Test Endpoints

#### 1. Kiểm tra trạng thái Email Service

```bash
curl http://localhost:9080/api/email/status
```

**Response:**

```json
{
  "isEnabled": false,
  "message": "Email service is disabled."
}
```

#### 2. Gửi Email Test qua Queue (Async)

```bash
curl -X POST http://localhost:9080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "customer@example.com",
    "customerName": "John Doe",
    "bookingDate": "2026-04-25T14:00:00Z",
    "startTime": "14:00:00",
    "endTime": "15:00:00",
    "tableType": "Pool"
  }'
```

**Response:**

```json
{
  "message": "Test reservation confirmation email published to queue successfully.",
  "toEmail": "customer@example.com"
}
```

#### 3. Gửi Email Trực tiếp (Bypass Queue)

```bash
curl -X POST http://localhost:9080/api/email/send-direct \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "admin@example.com",
    "subject": "Test Subject",
    "body": "This is a test email"
  }'
```

## 🐳 Quản lý Docker

### View Logs

```bash
# Tất cả services
docker-compose logs -f

# API logs
docker-compose logs -f api

# Database logs
docker-compose logs -f sqlserver

# RabbitMQ logs
docker-compose logs -f rabbitmq
```

### Dừng services

```bash
docker-compose down
```

### Xóa dữ liệu

```bash
docker-compose down -v
```

### Rebuild sau khi thay đổi code

```bash
docker-compose up --build -d
```

## 🧪 Test với Postman

### Import Collection

1. Mở Postman
2. File → Import → Chọn `CueMasters_Email_API.postman_collection.json`
3. Chạy các endpoint có sẵn

### Workflow

1. **Health Check** - Xác nhận API chạy
2. **Send Test Email** - Publish vào queue
3. **Monitor RabbitMQ** - Theo dõi queue tại http://localhost:15672 (guest/guest)
4. **Check Logs** - Xem processing `docker-compose logs api`

## 🔗 Database Connection

### Credentials

- **Server:** `localhost,1434`
- **Database:** `BilliardsBookingDB`
- **Username:** `sa`
- **Password:** `YourPassword@123`

### SQL Server Management Studio

```
Server: localhost,1434
Login: sa
Password: YourPassword@123
```

## 🔄 Background Services

### EmailMessageConsumerWorker

- Xử lý emails từ RabbitMQ
- Gửi qua SMTP
- Retry logic (max 5 lần)
- Delay giữa retries: 60 giây

### NoShowWorker

- Theo dõi reservations
- Đánh dấu no-show tự động

## 🆘 Troubleshooting

### Port bị chiếm

Sửa `docker-compose.yml`:

```yaml
ports:
  - '9090:8080' # Dùng port 9090 thay vì 9080
```

### SQL Server không khởi động

```bash
docker-compose logs sqlserver
# Chờ 15-30 giây
```

### API restart liên tục

```bash
docker-compose logs api --tail 50
docker-compose up --build -d
```

### RabbitMQ connection failed

```bash
docker-compose logs rabbitmq
docker-compose restart rabbitmq
```

## 📊 Tech Stack

- **Runtime:** .NET 10.0
- **Framework:** ASP.NET Core
- **Database:** SQL Server 2022
- **Message Queue:** RabbitMQ 3.13
- **Authentication:** JWT Bearer
- **Real-time:** SignalR
- **ORM:** Entity Framework Core 10.0

## 🔐 Security

### JWT

- Issuer: `BilliardsBookingAPI`
- Audience: `BilliardsBookingClients`
- Expiry: 1440 minutes (24 hours)

### CORS

- http://localhost:5173 (Vite)
- http://localhost:3000 (React)

## 📝 Main API Endpoints

### Public

- `GET /api/email/status` - Check email service
- `POST /api/email/send-test` - Publish email test
- `POST /api/email/send-direct` - Send direct email
- `GET /api/reservations/category-availability` - Check availability

### Protected (Need JWT Token)

- `GET /api/reservations` - List reservations
- `POST /api/reservations` - Create reservation
- `PUT /api/reservations/{id}/cancel` - Cancel
- `PUT /api/reservations/{id}/reschedule` - Reschedule
- ... 50+ more endpoints

## 📂 Important Files

- `docker-compose.yml` - Services configuration
- `Dockerfile` - .NET 10 image build
- `.env` - Environment variables
- `DOCKER_SETUP.md` - Detailed Docker guide
- `CueMasters_Email_API.postman_collection.json` - Postman tests

## 🆙 Update Code

### Khi thay đổi code

```bash
# Rebuild image
docker-compose up --build -d

# Hoặc chỉ restart API
docker-compose restart api
```

## 🎯 Next Steps

1. ✅ Docker Compose chạy với .NET 10
2. ✅ SQL Server kết nối
3. ✅ RabbitMQ queue hoạt động
4. 🔄 Configure SMTP email
5. 🔄 Deploy migrations database
6. 🔄 Test các endpoints khác
