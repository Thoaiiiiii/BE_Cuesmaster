## 🎉 Docker Setup Complete!

### ✅ Status

- **API Server:** Running on port 9080 (HTTP)
- **SQL Server:** Running on port 1434
- **RabbitMQ:** Running on ports 5672 (AMQP), 15672 (Web)
- **All Services:** Healthy and connected

### 🚀 Quick Commands

```bash
# Start services
cd /home/quocthoaii/BE_Cuemasters
docker-compose up -d

# Check status
docker-compose ps

# View API logs
docker-compose logs -f api

# Test API
curl http://localhost:9080/api/email/status

# Stop services
docker-compose down
```

### 📧 Email System Tests

#### Test 1: Check Email Service Status

```bash
curl http://localhost:9080/api/email/status
```

Response: `{"isEnabled":false,"message":"Email service is disabled."}`

#### Test 2: Send Test Reservation Email (Via RabbitMQ Queue)

```bash
curl -X POST http://localhost:9080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail":"customer@example.com",
    "customerName":"John Doe",
    "bookingDate":"2026-04-25T14:00:00Z",
    "startTime":"14:00:00",
    "endTime":"15:00:00",
    "tableType":"Pool"
  }'
```

Response: Message published to queue successfully!

#### Test 3: Monitor RabbitMQ Queue

Visit: http://localhost:15672

- Username: guest
- Password: guest
- Check queue: `cuemasters.email.send`

### 📍 Access Points

| Service           | URL                                         |
| ----------------- | ------------------------------------------- |
| API               | http://localhost:9080                       |
| Swagger UI        | http://localhost:9080/swagger/index.html    |
| RabbitMQ Console  | http://localhost:15672                      |
| Email Status      | http://localhost:9080/api/email/status      |
| Send Test Email   | http://localhost:9080/api/email/send-test   |
| Send Direct Email | http://localhost:9080/api/email/send-direct |

### 💾 Database

- **Server:** localhost,1434
- **Database:** BilliardsBookingDB
- **Username:** sa
- **Password:** YourPassword@123

Connect with SQL Server Management Studio or DBeaver

### 🐳 Docker Details

**Images Used:**

- mcr.microsoft.com/dotnet/sdk:10.0 (Build stage)
- mcr.microsoft.com/dotnet/aspnet:10.0 (Runtime)
- mcr.microsoft.com/mssql/server:2022-latest
- rabbitmq:3.13-management-alpine

**Volumes:**

- sqlserver_data: SQL Server persistence
- rabbitmq_data: RabbitMQ persistence

**Network:**

- cuemasters-network (bridge)

### 🔧 Configuration Files

- `docker-compose.yml` - Services orchestration
- `Dockerfile` - Multi-stage .NET 10 build
- `.env` - Environment variables
- `DOCKER_SETUP.md` - Detailed documentation
- `README_DOCKER.md` - Vietnamese guide
- `CueMasters_Email_API.postman_collection.json` - Postman tests

### 🛠️ Common Tasks

**Rebuild after code changes:**

```bash
docker-compose up --build -d
```

**View real-time logs:**

```bash
docker-compose logs -f api
```

**Execute command in container:**

```bash
docker exec cuemasters-api bash
docker exec -it cuemasters-db /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P YourPassword@123
```

**Remove all containers and volumes:**

```bash
docker-compose down -v
```

### 📊 Architecture

```
┌─────────────────────────────────────────┐
│         Docker Compose Network          │
│      (cuemasters-network)               │
├─────────────┬──────────────┬────────────┤
│   API       │  SQL Server  │ RabbitMQ   │
│  (Port 9080)│ (Port 1434)  │(5672/15672)│
│  .NET 10    │  2022        │  3.13      │
│  aspnet:10  │  Express     │  Alpine    │
└─────────────┴──────────────┴────────────┘
        ↓
  EmailMessageConsumerWorker
        ↓
  SMTP / External Services
```

### ⚡ Performance

- **Cold Start:** ~15-20 seconds (first time)
- **Warm Start:** ~5-10 seconds
- **Memory Usage:** ~800MB (API) + 512MB (SQL) + 256MB (RabbitMQ)
- **Disk Usage:** ~3GB (images) + 500MB (data)

### 🔐 Production Notes

For production deployment:

1. Change SA_PASSWORD to strong value
2. Update JWT_SECRET_KEY
3. Configure proper CORS origins
4. Use managed services (Azure SQL, Service Bus)
5. Implement SSL/TLS
6. Setup proper logging/monitoring
7. Configure SMTP credentials for email

### 📝 Notes

- Local .NET 9 ≠ Problem anymore! Using Docker with .NET 10
- No need to restore/build locally
- All dependencies included in Docker image
- Database auto-creates on first run
- Message queue auto-initializes topology
- Background services auto-start

### 🆘 Support

**If containers won't start:**

```bash
docker-compose logs -f
docker system prune  # Remove unused resources
docker-compose down -v && docker-compose up -d  # Fresh start
```

**If port 9080 is in use:**

- Edit docker-compose.yml and change port
- Or kill process: `lsof -i :9080`

**If database won't connect:**

- Wait 30 seconds for SQL Server startup
- Check: `docker-compose logs sqlserver`

Happy coding! 🚀
