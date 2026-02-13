# Check All Data in Database
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$connectionString = "Data Source=192.168.20.7;Initial Catalog=GHGEmissions;User Id=sa;Password=Vpic1@2024;TrustServerCertificate=true"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "KIEM TRA TAT CA DU LIEU TRONG DATABASE" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

try {
    $connection = New-Object System.Data.SqlClient.SqlConnection
    $connection.ConnectionString = $connectionString
    $connection.Open()
    
    Write-Host "Da ket noi thanh cong!" -ForegroundColor Green
    Write-Host ""
    
    # Count all tables
    Write-Host "=== SO LUONG BAN GHI ===" -ForegroundColor Yellow
    
    $tables = @("Scopes", "Categories", "EmissionSources", "Fuels", "Units", "DataSources", "Activities", "Emissions", "AspNetUsers", "AspNetRoles")
    
    foreach ($table in $tables) {
        $command = $connection.CreateCommand()
        $command.CommandText = "SELECT COUNT(*) FROM $table"
        $count = $command.ExecuteScalar()
        Write-Host "$table : $count ban ghi" -ForegroundColor White
    }
    
    Write-Host ""
    Write-Host "=== CHI TIET SCOPES ===" -ForegroundColor Yellow
    $command = $connection.CreateCommand()
    $command.CommandText = "SELECT ScopeId, ScopeName FROM Scopes ORDER BY ScopeId"
    $reader = $command.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "  $($reader['ScopeId']): $($reader['ScopeName'])"
    }
    $reader.Close()
    
    Write-Host ""
    Write-Host "=== CHI TIET CATEGORIES ===" -ForegroundColor Yellow
    $command.CommandText = "SELECT CategoryId, CategoryName, ScopeId FROM Categories ORDER BY CategoryId"
    $reader = $command.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "  $($reader['CategoryId']): $($reader['CategoryName']) (Scope $($reader['ScopeId']))"
    }
    $reader.Close()
    
    Write-Host ""
    Write-Host "=== CHI TIET FUELS ===" -ForegroundColor Yellow
    $command.CommandText = "SELECT FuelId, FuelName, Unit, EmissionFactor FROM Fuels ORDER BY FuelId"
    $reader = $command.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "  $($reader['FuelId']): $($reader['FuelName']) ($($reader['Unit'])) - EF: $($reader['EmissionFactor'])"
    }
    $reader.Close()
    
    Write-Host ""
    Write-Host "=== CHI TIET UNITS ===" -ForegroundColor Yellow
    $command.CommandText = "SELECT UnitId, UnitName, Description FROM Units ORDER BY UnitId"
    $reader = $command.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "  $($reader['UnitId']): $($reader['UnitName']) - $($reader['Description'])"
    }
    $reader.Close()
    
    Write-Host ""
    Write-Host "=== CHI TIET DATA SOURCES ===" -ForegroundColor Yellow
    $command.CommandText = "SELECT DataSourceId, SourceName, ReliabilityLevel FROM DataSources ORDER BY DataSourceId"
    $reader = $command.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "  $($reader['DataSourceId']): $($reader['SourceName']) ($($reader['ReliabilityLevel']))"
    }
    $reader.Close()
    
    Write-Host ""
    Write-Host "=== CHI TIET EMISSION SOURCES ===" -ForegroundColor Yellow
    $command.CommandText = "SELECT SourceId, SourceName, Scope, CategoryId FROM EmissionSources ORDER BY SourceId"
    $reader = $command.ExecuteReader()
    $count = 0
    while ($reader.Read()) {
        Write-Host "  $($reader['SourceId']): $($reader['SourceName']) (Scope $($reader['Scope']), Cat $($reader['CategoryId']))"
        $count++
    }
    if ($count -eq 0) {
        Write-Host "  KHONG CO DU LIEU!" -ForegroundColor Red
    }
    $reader.Close()
    
    $connection.Close()
    
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "HOAN THANH!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    
} catch {
    Write-Host ""
    Write-Host "LOI: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
