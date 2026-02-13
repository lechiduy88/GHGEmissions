# Rebuild Database Completely from Migrations
param(
    [string]$Server = "192.168.20.7",
    [string]$Database = "GHGEmissions",
    [string]$Username = "sa",
    [string]$Password = "Vpic1@2024"
)

Write-Host "========================================" -ForegroundColor Red
Write-Host "REBUILD DATABASE HOAN TOAN" -ForegroundColor Red
Write-Host "========================================" -ForegroundColor Red
Write-Host ""
Write-Host "CANH BAO: Script nay se XOA TOAN BO database va tao lai tu migrations!" -ForegroundColor Yellow
Write-Host "Server: $Server" -ForegroundColor Yellow
Write-Host "Database: $Database" -ForegroundColor Yellow
Write-Host ""

$confirmation = Read-Host "Ban co chac chan muon tiep tuc? (yes/no)"
if ($confirmation -ne "yes") {
    Write-Host "Da huy." -ForegroundColor Gray
    exit 0
}

Write-Host ""
Write-Host "Buoc 1: Drop database..." -ForegroundColor Cyan

$dropScript = @"
USE master;
GO
IF EXISTS (SELECT name FROM sys.databases WHERE name = N'$Database')
BEGIN
    ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$Database];
    PRINT 'Database dropped';
END
GO
"@

$dropScript | sqlcmd -S $Server -U $Username -P $Password -b 2>&1 | Write-Host
Write-Host "Done drop database" -ForegroundColor Green

Write-Host ""
Write-Host "Buoc 2: Xoa migrations cu..." -ForegroundColor Cyan

$migrationsPath = "GHGEmissions.Infrastructure\Migrations"
if (Test-Path $migrationsPath) {
    Get-ChildItem -Path $migrationsPath -Filter "*.cs" | Remove-Item -Force
    Write-Host "Da xoa migrations cu" -ForegroundColor Green
}

Write-Host ""
Write-Host "Buoc 3: Tao migration moi..." -ForegroundColor Cyan

dotnet ef migrations add InitialCreate --project GHGEmissions.Infrastructure --startup-project GHGEmissions.API --context ApplicationDbContext --verbose

if ($LASTEXITCODE -ne 0) {
    Write-Host "Loi khi tao migration!" -ForegroundColor Red
    exit 1
}

Write-Host "Done tao migration" -ForegroundColor Green

Write-Host ""
Write-Host "Buoc 4: Ap dung migration (tao database)..." -ForegroundColor Cyan

dotnet ef database update --project GHGEmissions.Infrastructure --startup-project GHGEmissions.API --context ApplicationDbContext --verbose

if ($LASTEXITCODE -ne 0) {
    Write-Host "Loi khi tao database!" -ForegroundColor Red
    exit 1
}

Write-Host "Done tao database" -ForegroundColor Green

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "HOAN THANH!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Database da duoc tao lai hoan toan tu migrations" -ForegroundColor Cyan
Write-Host "Seed data tu Configuration files da duoc tu dong insert" -ForegroundColor Cyan
Write-Host ""
Write-Host "Tiep theo, chay script insert du lieu mau:" -ForegroundColor Yellow
Write-Host "  sqlcmd -S $Server -d $Database -U $Username -P `"$Password`" -i insert-missing-data.sql" -ForegroundColor Gray
Write-Host "  sqlcmd -S $Server -d $Database -U $Username -P `"$Password`" -i insert-sample-data.sql" -ForegroundColor Gray
Write-Host ""
