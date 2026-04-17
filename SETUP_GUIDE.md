# Environment Setup Guide

## For Developers

### 1. Clone Repository

```bash
git clone https://github.com/phunguyen2005/BE_Cuemasters.git
cd BE_Cuemasters
```

### 2. Create .env File

```bash
# Copy the template
cp .env.example .env

# Edit .env with your values
vim .env
```

### 3. Configure Required Values

#### Database (SQL Server)

```env
SA_PASSWORD=YourSecurePassword@123
DB_PASSWORD=YourSecurePassword@123
```

#### Email (Gmail SMTP)

1. Go to https://myaccount.google.com/security
2. Enable 2-Factor Authentication
3. Go to https://myaccount.google.com/apppasswords
4. Select: Mail / Your Device
5. Copy the 16-character App Password
6. Update .env:

```env
EMAIL_USERNAME=your_email@gmail.com
EMAIL_PASSWORD=your_16_char_app_password (NO SPACES!)
EMAIL_FROM=your_email@gmail.com
```

#### JWT Secret (Generate New)

```bash
# Generate a random secret key
openssl rand -base64 32

# Update .env with the generated key
JWT_SECRET_KEY=your_generated_key_here
```

#### CORS Origins

```env
# Add your frontend URLs (comma-separated)
ALLOWED_ORIGINS=http://localhost:5173,http://localhost:3000
```

### 4. Start Services

```bash
# Build and start all services
docker-compose up -d

# OR use the management script
./docker-manager.sh start
```

### 5. Verify Setup

```bash
# Check services
docker-compose ps

# Test API
curl http://localhost:9080/api/email/status

# View logs
docker-compose logs -f api
```

## Important Notes

⚠️ **Security:**

- `.env` is in `.gitignore` - NEVER commit sensitive data
- Use `.env.example` for template only
- Rotate passwords regularly
- Use strong, unique passwords

🔐 **Credentials:**

- Database: SA password must be 8+ chars, mix of upper/lower/numbers/special
- Gmail: Use App Password (16 chars), NOT your Gmail password
- JWT Secret: Generate new for each environment (dev/staging/prod)

📝 **Configuration Files:**

- `.env` - Local development (ignored by git)
- `.env.example` - Template for developers (COMMITTED to git)
- `appsettings.json` - Default configuration (COMMITTED to git)
- `appsettings.Development.json` - Local overrides (IGNORED by git)

## Troubleshooting

### Email Not Working?

1. Check `.env` has EMAIL_ENABLED=true
2. Verify Gmail App Password (no spaces)
3. Rebuild API: `docker-compose up --build -d`
4. Check logs: `docker-compose logs -f api`
5. Run fix script: `./fix-email-config.sh`

### Database Connection Failed?

1. Wait 30 seconds for SQL Server to start
2. Check password in .env matches Docker Compose
3. Verify port 1434 is not blocked
4. Check logs: `docker-compose logs sqlserver`

### Port Already in Use?

1. Edit `docker-compose.yml` to use different ports
2. Or stop other services: `docker-compose down`

## File Structure

```
BE_Cuemasters/
├── .env                          ← YOUR LOCAL CONFIG (git ignored)
├── .env.example                  ← TEMPLATE (git tracked)
├── docker-compose.yml            ← Services (git tracked)
├── Dockerfile                    ← Build image (git tracked)
├── appsettings.json             ← Default config (git tracked)
├── appsettings.Development.json ← Dev overrides (git ignored)
├── Controllers/                  ← API endpoints
├── Services/                     ← Business logic
├── Models/                       ← Database models
├── DTOs/                        ← Data transfer objects
└── ...
```

## Next Steps

1. ✅ Copy `.env.example` to `.env`
2. ✅ Fill in sensitive values
3. ✅ Run `docker-compose up -d`
4. ✅ Test endpoints
5. ✅ Push to GitHub (`.env` will NOT be included)

## Documentation

- `DOCKER_SETUP.md` - Docker configuration details
- `DOCKER_SETUP_COMPLETE.md` - Quick reference
- `README_DOCKER.md` - Vietnamese guide
- `GMAIL_SETUP.md` - Gmail SMTP configuration
- `EMAIL_TROUBLESHOOTING.md` - Email debugging guide
- `EMAIL_TEST_GUIDE.txt` - Email testing instructions

## Questions?

Check the relevant documentation or run:

```bash
./docker-manager.sh help
```
