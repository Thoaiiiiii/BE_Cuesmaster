#!/bin/bash

# Quick Fix Script for Email Configuration Issues

set -e

echo "╔════════════════════════════════════════════════════════════════╗"
echo "║     🔧 CueMasters Email Configuration Fix Script              ║"
echo "╚════════════════════════════════════════════════════════════════╝"
echo ""

# Step 1: Check .env file
echo "📋 Step 1: Checking .env configuration..."
if [ ! -f .env ]; then
    echo "❌ .env file not found!"
    exit 1
fi

if grep -q "EMAIL_PASSWORD=" .env; then
    PASSWORD=$(grep "EMAIL_PASSWORD=" .env | cut -d'=' -f2 | tr -d ' ')
    if [ -z "$PASSWORD" ] || [ "$PASSWORD" = "your_app_password_here" ]; then
        echo "⚠️  Gmail App Password not set in .env"
        echo "    Update .env: EMAIL_PASSWORD=your_16_char_password"
        exit 1
    fi
    echo "✅ Gmail App Password configured"
else
    echo "❌ EMAIL_PASSWORD not found in .env"
    exit 1
fi

# Step 2: Rebuild API
echo ""
echo "🔨 Step 2: Rebuilding API container..."
docker-compose down -t 5
docker-compose up --build -d
sleep 15

# Step 3: Verify email service is enabled
echo ""
echo "📧 Step 3: Verifying email service..."
STATUS=$(curl -s http://localhost:9080/api/email/status)
if echo "$STATUS" | grep -q '"isEnabled":true'; then
    echo "✅ Email service is ENABLED"
else
    echo "❌ Email service is not enabled"
    echo "   Response: $STATUS"
    exit 1
fi

# Step 4: Cleanup queues
echo ""
echo "🧹 Step 4: Cleaning up stuck messages..."
curl -s -X POST "http://guest:guest@localhost:15672/api/queues/%2F/cuemasters.email.send/contents" \
    -H "Content-Type: application/json" -d '{}' > /dev/null
curl -s -X POST "http://guest:guest@localhost:15672/api/queues/%2F/cuemasters.email.retry/contents" \
    -H "Content-Type: application/json" -d '{}' > /dev/null
curl -s -X POST "http://guest:guest@localhost:15672/api/queues/%2F/cuemasters.email.dead/contents" \
    -H "Content-Type: application/json" -d '{}' > /dev/null
echo "✅ All queues cleaned"

# Step 5: Send test email
echo ""
echo "🧪 Step 5: Sending test email..."
TEST=$(curl -s -X POST http://localhost:9080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "quocthoai2306@gmail.com",
    "customerName": "Test",
    "tableType": "Pool"
  }')

if echo "$TEST" | grep -q "published to queue successfully"; then
    echo "✅ Test email sent"
else
    echo "⚠️  Response: $TEST"
fi

echo ""
echo "╔════════════════════════════════════════════════════════════════╗"
echo "║              ✅ FIX COMPLETE!                                 ║"
echo "╚════════════════════════════════════════════════════════════════╝"
echo ""
echo "📧 Check your inbox: quocthoai2306@gmail.com"
echo "📊 Monitor queue: http://localhost:15672 (guest/guest)"
echo "📋 View logs: docker-compose logs -f api"
echo ""
