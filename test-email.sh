#!/bin/bash

# CueMasters Email Test Script
# Usage: ./test-email.sh <app_password>

set -e

API_URL="http://localhost:9080"
TO_EMAIL="quocthoai2306@gmail.com"

# Colors
GREEN='\033[0;32m'
BLUE='\033[0;34m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

echo -e "${BLUE}╔════════════════════════════════════════════════════════╗${NC}"
echo -e "${BLUE}║         CueMasters Email Configuration Test           ║${NC}"
echo -e "${BLUE}╚════════════════════════════════════════════════════════╝${NC}"
echo ""

# Check if app password provided
if [ -z "$1" ]; then
    echo -e "${YELLOW}⚠️  No app password provided${NC}"
    echo ""
    echo "Usage: ./test-email.sh <gmail_app_password>"
    echo ""
    echo "Steps:"
    echo "1. Get Gmail App Password from: https://myaccount.google.com/apppasswords"
    echo "2. Run: ./test-email.sh 'your_16_char_app_password'"
    echo ""
    echo "Example:"
    echo "  ./test-email.sh 'abcd efgh ijkl mnop'"
    echo ""
    exit 1
fi

APP_PASSWORD="$1"

echo -e "${BLUE}📧 Email Configuration:${NC}"
echo "  Email: $TO_EMAIL"
echo "  App Password: ${APP_PASSWORD:0:4}****${APP_PASSWORD: -4}"
echo ""

# Step 1: Check API status
echo -e "${BLUE}Step 1: Checking API status...${NC}"
if curl -s "$API_URL/api/email/status" > /dev/null 2>&1; then
    echo -e "${GREEN}✅ API is running${NC}"
else
    echo -e "${RED}❌ API is not running at $API_URL${NC}"
    exit 1
fi
echo ""

# Step 2: Restart API with new email settings
echo -e "${BLUE}Step 2: Updating environment variables and restarting API...${NC}"
export EMAIL_PASSWORD="$APP_PASSWORD"
docker-compose restart api
echo -e "${GREEN}✅ API restarted with email settings${NC}"
echo "   Waiting for container to be healthy..."
sleep 10
echo ""

# Step 3: Verify email service is enabled
echo -e "${BLUE}Step 3: Verifying email service is enabled...${NC}"
STATUS=$(curl -s "$API_URL/api/email/status")
echo "  Response: $STATUS"

if echo "$STATUS" | grep -q '"isEnabled":true'; then
    echo -e "${GREEN}✅ Email service is enabled${NC}"
else
    echo -e "${YELLOW}⚠️  Email service may not be enabled${NC}"
fi
echo ""

# Step 4: Send direct email test
echo -e "${BLUE}Step 4: Sending direct email test...${NC}"
TIMESTAMP=$(date '+%Y-%m-%d %H:%M:%S')
RESPONSE=$(curl -s -X POST "$API_URL/api/email/send-direct" \
  -H "Content-Type: application/json" \
  -d "{
    \"toEmail\": \"$TO_EMAIL\",
    \"subject\": \"CueMasters Test Email - Direct Send\",
    \"body\": \"This is a test email from CueMasters API.\\n\\nSent: $TIMESTAMP\\n\\nIf you receive this, email configuration is working!\"
  }")

echo "  Response: $RESPONSE"

if echo "$RESPONSE" | grep -q '"message":"Email sent successfully"'; then
    echo -e "${GREEN}✅ Direct email sent successfully!${NC}"
elif echo "$RESPONSE" | grep -q '"message":"Email service is not configured"'; then
    echo -e "${RED}❌ Email service not configured${NC}"
    echo "   Check EMAIL_PASSWORD environment variable"
else
    echo -e "${YELLOW}⚠️  Response unclear${NC}"
fi
echo ""

# Step 5: Send queue-based test
echo -e "${BLUE}Step 5: Sending queue-based email test...${NC}"
QUEUE_RESPONSE=$(curl -s -X POST "$API_URL/api/email/send-test" \
  -H "Content-Type: application/json" \
  -d "{
    \"toEmail\": \"$TO_EMAIL\",
    \"customerName\": \"Test User\",
    \"bookingDate\": \"2026-04-25T14:00:00Z\",
    \"startTime\": \"14:00:00\",
    \"endTime\": \"15:00:00\",
    \"tableType\": \"Pool\"
  }")

echo "  Response: $QUEUE_RESPONSE"

if echo "$QUEUE_RESPONSE" | grep -q "published to queue successfully"; then
    echo -e "${GREEN}✅ Email published to queue${NC}"
else
    echo -e "${YELLOW}⚠️  Response unclear${NC}"
fi
echo ""

# Step 6: Check RabbitMQ queue
echo -e "${BLUE}Step 6: Checking RabbitMQ queue status...${NC}"
QUEUE_INFO=$(curl -s http://guest:guest@localhost:15672/api/queues/%2F/cuemasters.email.send)
if echo "$QUEUE_INFO" | grep -q "messages_ready"; then
    echo -e "${GREEN}✅ Queue exists${NC}"
    echo "  $(echo $QUEUE_INFO | grep -o '"messages_ready":[0-9]*')"
else
    echo -e "${YELLOW}⚠️  Could not check queue${NC}"
fi
echo ""

# Step 7: View logs
echo -e "${BLUE}Step 7: Recent API logs (last 20 lines):${NC}"
docker-compose logs --tail=20 api
echo ""

echo -e "${GREEN}╔════════════════════════════════════════════════════════╗${NC}"
echo -e "${GREEN}║              📧 Test Complete!                        ║${NC}"
echo -e "${GREEN}╚════════════════════════════════════════════════════════╝${NC}"
echo ""
echo -e "${BLUE}📋 Next Steps:${NC}"
echo "1. Check your Gmail inbox: $TO_EMAIL"
echo "2. Check spam folder if not found"
echo "3. Monitor RabbitMQ UI: http://localhost:15672"
echo "4. View logs: docker-compose logs -f api"
echo ""
echo -e "${BLUE}🔗 Useful Links:${NC}"
echo "  API Swagger: http://localhost:9080/swagger"
echo "  RabbitMQ UI: http://localhost:15672 (guest/guest)"
echo "  Email Config: GMAIL_SETUP.md"
echo ""
