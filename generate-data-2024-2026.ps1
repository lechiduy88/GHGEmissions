# Generate sample data for 2024-2026
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$connectionString = "Data Source=192.168.20.7;Initial Catalog=GHGEmissions;User Id=sa;Password=Vpic1@2024;TrustServerCertificate=true"

try {
    $connection = New-Object System.Data.SqlClient.SqlConnection
    $connection.ConnectionString = $connectionString
    $connection.Open()
    
    Write-Host "Connected to database" -ForegroundColor Green
    
    # Delete existing data
    Write-Host "Deleting existing data..." -ForegroundColor Yellow
    $command = $connection.CreateCommand()
    $command.CommandText = "DELETE FROM Emissions; DELETE FROM Activities;"
    $command.ExecuteNonQuery() | Out-Null
    
    Write-Host "Generating data for 2024-2026..." -ForegroundColor Yellow
    
    $activityId = 1
    $emissionId = 1
    
    # Loop through years
    for ($year = 2024; $year -le 2026; $year++) {
        # Loop through months
        for ($month = 1; $month -le 12; $month++) {
            $period = Get-Date -Year $year -Month $month -Day 15 -Format "yyyy-MM-dd"
            
            # Year factor (increase over time)
            $yearFactor = 1.0 + (($year - 2024) * 0.1)
            
            # Seasonal factor
            $seasonFactor = 1.0 + ([Math]::Sin($month * [Math]::PI / 6) * 0.2)
            
            # VPIC1 Location
            $location = 'VPIC1'
            
            # Activity 1: Diesel (Scope 1)
            $qty = [Math]::Round(500 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 2.7, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (1, 1, $qty, N'lít', N'Máy phát điện', '$location', 2, '$period', 'Manual', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '1', $co2eq, 'Emission Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            # Activity 2: Gasoline (Scope 1)
            $qty = [Math]::Round(300 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 2.32, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (4, 7, $qty, N'lít', N'Xe ô tô', '$location', 2, '$period', 'Manual', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '1', $co2eq, 'Emission Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            # Activity 3: Electricity (Scope 2)
            $qty = [Math]::Round(50000 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 0.5, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (10, 11, $qty, N'kWh', N'Hệ thống điện', '$location', 2, '$period', 'Import', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '2', $co2eq, 'Grid Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            # VPIC1-X Location
            $location = 'VPIC1-X'
            
            # Activity 4: Diesel (Scope 1)
            $qty = [Math]::Round(400 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 2.7, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (1, 1, $qty, N'lít', N'Máy phát điện', '$location', 2, '$period', 'Manual', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '1', $co2eq, 'Emission Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            # Activity 5: Gasoline (Scope 1)
            $qty = [Math]::Round(250 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 2.32, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (4, 7, $qty, N'lít', N'Xe ô tô', '$location', 2, '$period', 'Manual', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '1', $co2eq, 'Emission Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            # Activity 6: Electricity (Scope 2)
            $qty = [Math]::Round(40000 * $yearFactor * $seasonFactor, 2)
            $co2eq = [Math]::Round($qty * 0.5, 2)
            $command.CommandText = "INSERT INTO Activities (SourceId, FuelId, Quantity, Unit, EquipmentName, Location, DataSourceId, Period, InputMode, IsYearlyTotal, CreatedBy, CreatedAt, UpdatedAt) VALUES (10, 11, $qty, N'kWh', N'Hệ thống điện', '$location', 2, '$period', 'Import', 0, 5, GETUTCDATE(), GETUTCDATE()); SELECT SCOPE_IDENTITY();"
            $activityId = [int]$command.ExecuteScalar()
            
            $command.CommandText = "INSERT INTO Emissions (ActivityId, Scope, CO2eq, CalculationMethod, CreatedAt) VALUES ($activityId, '2', $co2eq, 'Grid Factor', GETUTCDATE());"
            $command.ExecuteNonQuery() | Out-Null
            
            Write-Host "  Generated data for $year-$month" -ForegroundColor Gray
        }
    }
    
    $connection.Close()
    
    Write-Host ""
    Write-Host "Data generation completed successfully!" -ForegroundColor Green
    Write-Host "Generated data for all months from 2024 to 2026" -ForegroundColor Green
    
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
