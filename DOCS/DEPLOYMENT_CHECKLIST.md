# Deployment Checklist

## Pre-Deployment

### Code Review
- [ ] All code changes reviewed and approved
- [ ] No hardcoded credentials in source code
- [ ] No sensitive data in comments or debug code
- [ ] All TODO/FIXME items addressed or documented
- [ ] Code follows project coding standards

### Testing
- [ ] All unit tests passing
- [ ] Integration tests completed
- [ ] Manual testing completed for new features
- [ ] Database migrations tested
- [ ] ERP sync functionality tested
- [ ] Authentication/authorization tested
- [ ] File upload/download tested
- [ ] Report generation tested

### Security
- [ ] No secrets in `appsettings.json` or source control
- [ ] Environment variables documented
- [ ] CORS origins restricted to required domains only
- [ ] HTTPS enforced for production
- [ ] JWT secret key is strong (≥32 characters)
- [ ] Database credentials are unique per environment
- [ ] SQL injection vulnerabilities checked
- [ ] XSS vulnerabilities checked
- [ ] CSRF protection enabled

### Database
- [ ] Database backup created
- [ ] Migration scripts tested on staging
- [ ] Rollback plan documented
- [ ] Database user permissions verified
- [ ] Connection strings tested

## Deployment Steps

### 1. Prepare Environment Variables

**Production Server:**
```powershell
# Set environment variables (run as Administrator)
[System.Environment]::SetEnvironmentVariable("DB_SERVER", "192.168.20.7", "Machine")
[System.Environment]::SetEnvironmentVariable("DB_NAME", "GHGEmissions2", "Machine")
[System.Environment]::SetEnvironmentVariable("DB_USER", "sa", "Machine")
[System.Environment]::SetEnvironmentVariable("DB_PASSWORD", "PRODUCTION_PASSWORD_HERE", "Machine")
[System.Environment]::SetEnvironmentVariable("ERP_SERVER", "192.168.20.201", "Machine")
[System.Environment]::SetEnvironmentVariable("ERP_DATABASE", "TEST2024", "Machine")
[System.Environment]::SetEnvironmentVariable("ERP_USER", "query", "Machine")
[System.Environment]::SetEnvironmentVariable("ERP_PASSWORD", "PRODUCTION_ERP_PASSWORD_HERE", "Machine")
[System.Environment]::SetEnvironmentVariable("JWT_SECRET_KEY", "PRODUCTION_JWT_SECRET_32_CHARS_MIN", "Machine")
[System.Environment]::SetEnvironmentVariable("CORS_ALLOWED_ORIGINS", "http://192.168.40.34:8065", "Machine")
[System.Environment]::SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production", "Machine")
```

- [ ] Environment variables set on production server
- [ ] Environment variables verified with `echo %VARIABLE_NAME%`
- [ ] IIS restarted after setting variables

### 2. Build Application

```bash
cd GHGEmissions.API
dotnet publish -c Release -o ./publish
```

- [ ] Build completed without errors
- [ ] Build warnings reviewed and addressed
- [ ] Output files verified in `./publish` folder

### 3. Database Migration

```bash
# Apply migrations
dotnet ef database update --project GHGEmissions.Infrastructure --startup-project GHGEmissions.API
```

- [ ] Migrations applied successfully
- [ ] Database schema verified
- [ ] Seed data loaded (if applicable)
- [ ] Database backup created after migration

### 4. Deploy Files

**IIS Deployment:**
1. Stop IIS application pool
2. Backup existing deployment folder
3. Copy new files to deployment folder
4. Verify `web.config` is present
5. Start IIS application pool

- [ ] Application pool stopped
- [ ] Existing files backed up to `backup_YYYYMMDD_HHMMSS/`
- [ ] New files copied to `C:\inetpub\wwwroot\ghg-emissions\`
- [ ] File permissions verified (IIS_IUSRS has read access)
- [ ] Application pool started

### 5. Verify Deployment

**Health Checks:**
- [ ] Application starts without errors
- [ ] Health endpoint responds: `GET /api/health` (if implemented)
- [ ] Database connection successful
- [ ] ERP connection successful
- [ ] Authentication works (login test)
- [ ] File upload works
- [ ] Report generation works
- [ ] Logs are being written

**Smoke Tests:**
```bash
# Test API is running
curl http://192.168.40.34:8065/api/health

# Test authentication
curl -X POST http://192.168.40.34:8065/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"testuser","password":"testpass"}'

# Test CORS
curl -H "Origin: http://192.168.40.34" \
  -H "Access-Control-Request-Method: GET" \
  -X OPTIONS http://192.168.40.34:8065/api/activities
```

- [ ] API responds to requests
- [ ] Authentication endpoint works
- [ ] CORS headers present
- [ ] No 500 errors in logs

### 6. Frontend Deployment

```bash
cd ghg-emissions-frontend
npm run build
```

- [ ] Frontend built successfully
- [ ] `dist/` folder contains built files
- [ ] API URL configured correctly in `.env.production`
- [ ] Files copied to web server
- [ ] Frontend loads in browser
- [ ] Frontend can connect to API
- [ ] Authentication flow works end-to-end

## Post-Deployment

### Monitoring
- [ ] Application logs reviewed (first 15 minutes)
- [ ] Error logs checked (no critical errors)
- [ ] Performance metrics baseline established
- [ ] Disk space sufficient (>20% free)
- [ ] Memory usage normal
- [ ] CPU usage normal

### User Acceptance
- [ ] Key users notified of deployment
- [ ] User acceptance testing completed
- [ ] Known issues documented
- [ ] User feedback collected

### Documentation
- [ ] Deployment notes documented
- [ ] Configuration changes documented
- [ ] Known issues added to issue tracker
- [ ] Runbook updated (if applicable)

## Rollback Plan

### If Deployment Fails

**Immediate Actions:**
1. Stop the application
2. Restore previous deployment from backup
3. Restart application
4. Verify application is working
5. Notify stakeholders

**Database Rollback:**
```bash
# Rollback last migration
dotnet ef database update PreviousMigrationName --project GHGEmissions.Infrastructure --startup-project GHGEmissions.API
```

**Rollback Checklist:**
- [ ] Application stopped
- [ ] Previous version restored from `backup_YYYYMMDD_HHMMSS/`
- [ ] Database rolled back (if needed)
- [ ] Application restarted
- [ ] Smoke tests passed
- [ ] Users notified
- [ ] Incident documented

## Environment-Specific Notes

### Development
- No deployment needed (runs locally)
- Use `.env` file for configuration
- Database: Local or shared dev server

### Staging
- Deploy to staging server first
- Test all functionality before production
- Use staging database (separate from production)
- CORS: Allow staging frontend URL

### Production
- **CRITICAL**: Backup database before deployment
- Deploy during maintenance window (if possible)
- Monitor closely for first 30 minutes
- Have rollback plan ready
- HTTPS required
- CORS: Production domain only

## Common Issues

### Issue: Application won't start
**Check:**
- IIS application pool is running
- Environment variables are set correctly
- Database is accessible
- Logs in `Logs/` folder for error details

### Issue: Database connection fails
**Check:**
- SQL Server is running
- Firewall allows port 1433
- Credentials are correct
- Database exists
- User has appropriate permissions

### Issue: CORS errors
**Check:**
- `CORS_ALLOWED_ORIGINS` includes frontend URL
- No trailing slashes in URLs
- Protocol matches (http vs https)
- IIS restarted after environment variable changes

### Issue: 500 Internal Server Error
**Check:**
- Application logs in `Logs/` folder
- Event Viewer → Application logs
- Database connection
- File permissions
- Missing configuration values

## Contacts

### Emergency Contacts
- **Development Team Lead**: [Name] - [Phone]
- **Database Administrator**: [Name] - [Phone]
- **System Administrator**: [Name] - [Phone]
- **Business Owner**: [Name] - [Phone]

### Support Resources
- **Documentation**: `DOCS/` folder
- **Configuration Guide**: `DOCS/CONFIGURATION_SECURITY_GUIDE.md`
- **Issue Tracker**: [URL]
- **Team Chat**: [Platform/Channel]

## Sign-Off

### Deployment Approval
- [ ] Development Team Lead: _________________ Date: _______
- [ ] QA Lead: _________________ Date: _______
- [ ] Business Owner: _________________ Date: _______

### Deployment Completion
- [ ] Deployed By: _________________ Date: _______ Time: _______
- [ ] Verified By: _________________ Date: _______ Time: _______

### Notes
```
[Add any deployment-specific notes here]
```
