# Email Queue Issues - Troubleshooting Guide

## Vấn đề: Messages bị stuck trong queue

### Triệu chứng

```
cuemasters.email.send: ✅ 0 messages (normal)
cuemasters.email.retry: ⚠️  2 messages (waiting)
cuemasters.email.dead: ❌ 1 message (failed)
```

### Nguyên nhân Phổ Biến

#### 1. **Email Service Not Configured** (Lỗi phổ biến nhất)

```
Error: "Email sending is not configured"
Retry: 0, 1, 2, 3, 4, 5 → Dead Letter
```

**Nguyên nhân:**

- Environment variables không được load vào container
- `.env` file chưa cập nhật app password
- API không rebuilt sau khi thay đổi `.env`

**Fix:**

```bash
# 1. Verify .env
grep EMAIL_PASSWORD .env

# 2. Rebuild API
docker-compose down
docker-compose up --build -d

# 3. Verify email service
curl http://localhost:9080/api/email/status
```

#### 2. **Invalid Gmail Credentials**

```
Error: "535 5.7.8 Invalid credentials"
```

**Nguyên nhân:**

- App password có spaces
- 2FA không bật
- App password expired
- Wrong username/password

**Fix:**

```bash
# 1. Get new App Password từ:
https://myaccount.google.com/apppasswords

# 2. Kiểm tra 2FA:
https://myaccount.google.com/security

# 3. Update .env (NO SPACES!)
EMAIL_PASSWORD=abcdefghijklmnop

# 4. Rebuild
docker-compose down
docker-compose up --build -d
```

#### 3. **SMTP Connection Timeout**

```
Error: "Connection timed out to smtp.gmail.com:587"
```

**Nguyên nhân:**

- Port 587 bị block
- Network/internet problem
- Wrong SMTP host

**Fix:**

```bash
# Test SMTP connection
telnet smtp.gmail.com 587

# If telnet doesn't work, check firewall/proxy
# Verify in docker-compose.yml:
# EmailSettings__Host: 'smtp.gmail.com'
# EmailSettings__Port: '587'
```

#### 4. **Too Many Login Attempts**

```
Error: "454 4.7.0 Too many login attempts. Please try again later"
```

**Nguyên nhân:**

- Failed login attempts terlalu banyak
- Rate limit Gmail

**Fix:**

```bash
# 1. Wait 30 minutes
# 2. Check logs for actual error:
docker-compose logs -f api | grep -i error

# 3. Restart API:
docker-compose restart api
```

## Solusi Cepat

### Quick Fix (Step-by-step)

```bash
cd /home/quocthoaii/BE_Cuemasters

# Option 1: Run fix script (recommended)
./fix-email-config.sh

# Option 2: Manual fix
# 1. Update .env with correct app password
vim .env

# 2. Rebuild
docker-compose down
docker-compose up --build -d

# 3. Clean queues
./cleanup-queues.sh

# 4. Send test email
curl -X POST http://localhost:9080/api/email/send-test \
  -H "Content-Type: application/json" \
  -d '{"toEmail":"quocthoai2306@gmail.com","customerName":"Test"}'
```

### Deep Dive Debugging

#### 1. Check API Logs

```bash
# Last 100 lines
docker-compose logs api --tail 100

# Filter for email errors
docker-compose logs api | grep -i "email\|error\|exception"

# Follow logs in real-time
docker-compose logs -f api
```

#### 2. Check RabbitMQ Queue Status

```bash
# Via RabbitMQ UI
http://localhost:15672
- Username: guest
- Password: guest
- Go to: Queues

# Via curl
curl -u guest:guest http://localhost:15672/api/queues/%2F

# Check specific queue
curl -u guest:guest http://localhost:15672/api/queues/%2F/cuemasters.email.send
```

#### 3. View Message Content

```bash
# Get message details from queue
curl -u guest:guest -X GET \
  'http://localhost:15672/api/queues/%2F/cuemasters.email.dead?ackmode=ack_requeue_true&truncate=50000' \
  | jq '.messages'
```

#### 4. Test SMTP Directly

```bash
# Use docker to test SMTP
docker run -it --rm alpine/flmail \
  --host smtp.gmail.com \
  --port 587 \
  --user quocthoai2306@gmail.com \
  --pass 'your_app_password' \
  --from quocthoai2306@gmail.com \
  --to quocthoai2306@gmail.com \
  --subject "Test" \
  --body "Test email"
```

## Cleaning Up

### Purge Single Queue

```bash
# Direct to specific queue
curl -u guest:guest -X POST \
  'http://localhost:15672/api/queues/%2F/cuemasters.email.dead/contents' \
  -H 'content-type: application/json' \
  -d '{}'
```

### Purge All Email Queues

```bash
./cleanup-queues.sh
```

### Full Reset (Nuclear Option)

```bash
# Remove all data including database
docker-compose down -v

# Rebuild everything fresh
docker-compose up --build -d
```

## Verification Checklist

After fix, verify these:

- [ ] `.env` has EMAIL_PASSWORD set correctly
- [ ] 2FA enabled on Gmail account
- [ ] Gmail App Password generated (16 chars, no spaces)
- [ ] API rebuilt: `docker-compose up --build -d`
- [ ] Email service enabled: `curl http://localhost:9080/api/email/status`
- [ ] Queues are empty: http://localhost:15672/api/queues/%2F
- [ ] Test email sends: `curl -X POST http://localhost:9080/api/email/send-test ...`

## Files

- **fix-email-config.sh** - Automatic fix script
- **cleanup-queues.sh** - Purge stuck messages
- **.env** - Configuration file
- **docker-compose.yml** - Email settings
- **GMAIL_SETUP.md** - Gmail configuration guide

## Common Error Messages

| Error                             | Cause               | Fix                 |
| --------------------------------- | ------------------- | ------------------- |
| "Email sending is not configured" | Env vars not loaded | Rebuild API         |
| "Invalid credentials"             | Wrong password/2FA  | Update app password |
| "Connection timed out"            | Port blocked        | Check firewall      |
| "Too many login attempts"         | Rate limited        | Wait 30 min         |
| "Authentication failed"           | 2FA not enabled     | Enable 2FA          |
| "535 5.7.8"                       | Gmail auth error    | Verify credentials  |
| "Mailbox unavailable"             | Recipient invalid   | Check email format  |

## Prevention

1. Always rebuild after changing `.env`:

   ```bash
   docker-compose down
   docker-compose up --build -d
   ```

2. Monitor queues regularly:

   ```bash
   watch -n 5 'curl -s http://localhost:15672/api/queues/%2F | grep cuemasters'
   ```

3. Keep Gmail credentials secure:
   - Don't commit `.env` to Git
   - Rotate app password periodically
   - Use separate app password for each environment

4. Test email flow regularly:
   ```bash
   # Add to cron or monitoring
   curl -X POST http://localhost:9080/api/email/send-test \
     -H "Content-Type: application/json" \
     -d '{"toEmail":"quocthoai2306@gmail.com","customerName":"Monitor"}'
   ```

## Support

- Check logs: `docker-compose logs -f api`
- Monitor queue: http://localhost:15672
- Verify API: `curl http://localhost:9080/api/email/status`
- Run fix script: `./fix-email-config.sh`
