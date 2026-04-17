# Docker Setup Guide for BE_Cuemasters

## Prerequisites

- Docker Desktop installed
- Docker Compose installed (included with Docker Desktop)

## Services Included

1. **SQL Server 2022** - Database (Port: 1433)
2. **RabbitMQ 3.13** - Message Queue with Management UI (Ports: 5672, 15672)
3. **.NET 10 API** - BilliardsBooking API (Port: 8080)

## Quick Start

### 1. Start all services

```bash
docker-compose up -d
```

### 2. Check service status

```bash
docker-compose ps
```

### 3. View logs

```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f api
docker-compose logs -f sqlserver
docker-compose logs -f rabbitmq
```

### 4. Stop all services

```bash
docker-compose down
```

### 5. Stop and remove volumes

```bash
docker-compose down -v
```

## Access Services

### API

- URL: http://localhost:8080
- Swagger UI: http://localhost:8080/swagger/index.html

### RabbitMQ Management UI

- URL: http://localhost:15672
- Username: guest
- Password: guest

### SQL Server

- Server: localhost,1433
- Username: sa
- Password: YourPassword@123
- Database: BilliardsBookingDB

## Database Setup

The database will be created automatically when the API starts due to migrations.
If you need to run migrations manually:

```bash
# Access the API container
docker-compose exec api bash

# Inside container, run migrations
dotnet ef database update
```

## Email Service Testing

### 1. Check email service status

```bash
curl http://localhost:8080/api/email/status
```

### 2. Send test email via queue

```bash
curl -X POST http://localhost:8080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "test@example.com",
    "subject": "Test Email",
    "body": "This is a test email from Docker"
  }'
```

### 3. Monitor RabbitMQ queue

- Visit http://localhost:15672
- Go to Queues tab
- Check `cuemasters.email.send` queue

## Troubleshooting

### Port already in use

If port 8080, 5672, or 1433 is already in use, edit `docker-compose.yml`:

```yaml
ports:
  - '9090:8080' # Use 9090 instead of 8080
  - '5673:5672' # Use 5673 instead of 5672
  - '1434:1433' # Use 1434 instead of 1433
```

### SQL Server connection issues

Wait a few seconds for SQL Server to fully start:

```bash
docker-compose logs sqlserver
```

### RabbitMQ connection issues

Check RabbitMQ logs:

```bash
docker-compose logs rabbitmq
```

### Rebuild image after code changes

```bash
docker-compose up --build -d
```

## Development Tips

### 1. Hot reload code changes

The docker-compose.yml already mounts your local volume. Changes to code will be picked up on API restart:

```bash
docker-compose restart api
```

### 2. View real-time logs

```bash
docker-compose logs -f api
```

### 3. Execute commands in container

```bash
docker-compose exec api dotnet --version
docker-compose exec sqlserver sqlcmd -S localhost -U sa -P YourPassword@123
```

## Environment Variables

Edit `.env` file to customize:

- Database credentials
- RabbitMQ credentials
- JWT settings
- CORS origins
- API environment

## Production Notes

For production deployment:

1. Change SA_PASSWORD to a strong password
2. Update JWT_SECRET_KEY
3. Configure CORS_ALLOWED_ORIGINS properly
4. Set ASPNETCORE_ENVIRONMENT to Production
5. Use managed services instead of containers (Azure SQL, Azure Service Bus)
6. Implement SSL/TLS certificates
