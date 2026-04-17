#!/bin/bash
# CueMasters Docker Manager Script

cd "$(dirname "$0")" || exit 1

case "$1" in
  start)
    echo "🚀 Starting CueMasters services..."
    docker-compose up -d
    sleep 3
    docker-compose ps
    echo ""
    echo "✅ Services started!"
    echo "📍 API: http://localhost:9080"
    echo "📍 RabbitMQ: http://localhost:15672 (guest/guest)"
    ;;
  
  stop)
    echo "🛑 Stopping CueMasters services..."
    docker-compose down
    echo "✅ Services stopped!"
    ;;
  
  restart)
    echo "🔄 Restarting CueMasters services..."
    docker-compose restart
    sleep 3
    docker-compose ps
    ;;
  
  rebuild)
    echo "🏗️  Rebuilding Docker images..."
    docker-compose down
    docker-compose up --build -d
    sleep 5
    docker-compose ps
    echo "✅ Rebuild complete!"
    ;;
  
  logs)
    echo "📋 Showing logs (Press Ctrl+C to exit)..."
    docker-compose logs -f "${2:-api}"
    ;;
  
  status)
    echo "📊 Service Status:"
    docker-compose ps
    echo ""
    echo "Testing API..."
    curl -s http://localhost:9080/api/email/status | grep -q "isEnabled" && echo "✅ API is responding" || echo "❌ API is not responding"
    ;;
  
  test-email)
    echo "📧 Testing email endpoint..."
    curl -X POST http://localhost:9080/api/email/send-test \
      -H "Content-Type: application/json" \
      -d '{
        "toEmail":"test@example.com",
        "customerName":"Test User",
        "tableType":"Pool"
      }'
    echo ""
    ;;
  
  clean)
    echo "🧹 Cleaning up (removing data volumes)..."
    docker-compose down -v
    echo "✅ Cleanup complete!"
    ;;
  
  shell-api)
    echo "🐚 Opening shell in API container..."
    docker exec -it cuemasters-api /bin/sh
    ;;
  
  shell-db)
    echo "🐚 Opening SQL Server sqlcmd..."
    docker exec -it cuemasters-db /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P YourPassword@123
    ;;
  
  help)
    cat << EOF
CueMasters Docker Manager

Usage: $0 <command> [options]

Commands:
  start       - Start all services
  stop        - Stop all services
  restart     - Restart all services
  rebuild     - Stop, clean, and rebuild everything
  status      - Show status of all services
  logs [service]    - View logs (default: api)
  test-email  - Send test email via RabbitMQ
  clean       - Remove all containers and volumes
  shell-api   - Open shell in API container
  shell-db    - Open SQL Server shell
  help        - Show this help message

Examples:
  $0 start           # Start services
  $0 logs api        # View API logs
  $0 logs sqlserver  # View SQL Server logs
  $0 test-email      # Send test email

Access Points:
  API: http://localhost:9080
  Swagger: http://localhost:9080/swagger/index.html
  RabbitMQ: http://localhost:15672 (guest/guest)
  SQL Server: localhost,1434 (sa/YourPassword@123)

EOF
    ;;
  
  *)
    echo "Unknown command: $1"
    echo "Use '$0 help' for usage information"
    exit 1
    ;;
esac
