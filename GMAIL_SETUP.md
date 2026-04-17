# Gmail SMTP Setup Guide

## Step 1: Enable 2-Factor Authentication on Gmail

1. Go to https://myaccount.google.com/security
2. Look for "2-Step Verification"
3. Follow steps to enable 2FA
4. Confirm with phone/method

## Step 2: Create App Password

1. Go to https://myaccount.google.com/apppasswords
2. Select:
   - App: Mail
   - Device: Windows PC (or your OS)
3. Google will generate a 16-character password
   Example: `abcd efgh ijkl mnop`
4. **Copy this password** (without spaces)

## Step 3: Update Configuration

### Option A: Update .env file (Recommended)

Edit `.env` in your project root:

```env
# Email Settings (Gmail SMTP)
EMAIL_ENABLED=true
EMAIL_HOST=smtp.gmail.com
EMAIL_PORT=587
EMAIL_USERNAME=quocthoai2306@gmail.com
EMAIL_PASSWORD=abcdefghijklmnop
EMAIL_FROM=quocthoai2306@gmail.com
EMAIL_FROM_NAME=CueMasters
```

Replace `abcdefghijklmnop` with your 16-char app password (no spaces)

### Option B: Direct Environment Variables

```bash
export EMAIL_PASSWORD="abcdefghijklmnop"
docker-compose up -d
```

## Step 4: Test Email

### Using curl

```bash
curl -X POST http://localhost:9080/api/email/send-direct \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "quocthoai2306@gmail.com",
    "subject": "Test Email from CueMasters",
    "body": "This is a test email sent via Gmail SMTP from Docker"
  }'
```

### Using Postman

1. Import `CueMasters_Email_API.postman_collection.json`
2. Go to "Send Direct Email" request
3. Update `toEmail` to your email
4. Send request
5. Check your Gmail inbox

## Step 5: Monitor Logs

```bash
# Watch API logs
docker-compose logs -f api

# Check RabbitMQ for queued messages
docker-compose logs -f rabbitmq
```

## Troubleshooting

### "535 5.7.8 Invalid credentials"

- Check 2FA is enabled
- Verify App Password is correct
- No spaces in password
- Use Gmail account, not alias

### "454 4.7.0 Too many login attempts"

- Wait 30 minutes
- Check logs for errors
- Restart container: `docker-compose restart api`

### Email not received

- Check spam folder
- Verify recipient email is correct
- Check logs: `docker-compose logs api | grep -i email`
- Check RabbitMQ queue for stuck messages

### Cannot connect to Gmail

- Check internet connection
- Port 587 must be open (SMTP)
- Verify host is `smtp.gmail.com`
- Use `UseSsl: true` for port 587

## Security Notes

⚠️ **Important:**

- Never commit `.env` to Git (already in .gitignore)
- Use App Password, not your actual Gmail password
- Rotate App Password periodically
- For production: use Azure Key Vault or similar

## Full Email Flow

```
API Request
    ↓
EmailSenderService (SmtpEmailSenderService)
    ↓
SMTP Connection to Gmail
    ↓
Gmail validates credentials
    ↓
Email sent to recipient
    ↓
Check inbox/spam
```

## Queue-based Email (via RabbitMQ)

For async email sending via queue:

```bash
curl -X POST http://localhost:9080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{
    "toEmail": "quocthoai2306@gmail.com",
    "customerName": "John Doe",
    "bookingDate": "2026-04-18",
    "startTime": "14:00",
    "endTime": "15:00",
    "tableType": "Pool"
  }'
```

This will:

1. Publish to RabbitMQ queue
2. EmailMessageConsumerWorker picks it up
3. Sends via Gmail SMTP
4. Retries 5 times if failed
5. Dead letter queue if all retries fail

## Environment Variables Reference

```env
EmailSettings__Enabled=true                          # Enable email service
EmailSettings__Host=smtp.gmail.com                   # Gmail SMTP server
EmailSettings__Port=587                              # SMTP port (587 for TLS)
EmailSettings__Username=quocthoai2306@gmail.com      # Gmail address
EmailSettings__Password=abcdefghijklmnop             # 16-char app password
EmailSettings__FromEmail=quocthoai2306@gmail.com     # Sender email
EmailSettings__FromName=CueMasters                   # Sender display name
EmailSettings__UseSsl=true                           # Use SSL/TLS
```

## Support

For more info:

- Docker Guide: DOCKER_SETUP.md
- API Docs: http://localhost:9080/swagger
- RabbitMQ UI: http://localhost:15672
