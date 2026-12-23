param(
    [string]$ConnectionString = $env:FABRIVA_DB_CONNECTION_STRING,
    [string]$OutputDir = (Join-Path $PSScriptRoot "..\backups"),
    [int]$RetentionDays = 14
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $devSettings = Join-Path $PSScriptRoot "..\ExportDocTrackerPlatform\ExportDocTrackerPlatform\appsettings.Development.json"
    if (Test-Path $devSettings) {
        $json = Get-Content $devSettings -Raw | ConvertFrom-Json
        $ConnectionString = $json.ConnectionStrings.DefaultConnection
    }
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw "Database connection string not found. Set FABRIVA_DB_CONNECTION_STRING or configure appsettings.Development.json."
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$timestamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmss")
$backupFile = Join-Path $OutputDir "fabriva_db_$timestamp.json"

Add-Type -AssemblyName System.Data
$conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$conn.Open()

try {
    $tablesCmd = $conn.CreateCommand()
    $tablesCmd.CommandText = @"
SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_SCHEMA, TABLE_NAME;
"@
    $tableAdapter = New-Object System.Data.SqlClient.SqlDataAdapter $tablesCmd
    $tablesDt = New-Object System.Data.DataTable
    [void]$tableAdapter.Fill($tablesDt)

    $backup = [ordered]@{
        exported_at_utc = (Get-Date).ToUniversalTime().ToString("o")
        database        = $conn.Database
        tables          = [ordered]@{}
    }

    foreach ($t in $tablesDt.Rows) {
        $schema = $t.TABLE_SCHEMA
        $name = $t.TABLE_NAME
        $key = "$schema.$name"

        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "SELECT * FROM [$schema].[$name];"
        $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $cmd
        $dt = New-Object System.Data.DataTable
        [void]$adapter.Fill($dt)

        $rows = @()
        foreach ($row in $dt.Rows) {
            $obj = [ordered]@{}
            foreach ($col in $dt.Columns) {
                $val = $row[$col.ColumnName]
                if ($val -is [DBNull]) {
                    $obj[$col.ColumnName] = $null
                }
                elseif ($val -is [byte[]]) {
                    $obj[$col.ColumnName] = [Convert]::ToBase64String($val)
                }
                elseif ($val -is [DateTime]) {
                    $obj[$col.ColumnName] = $val.ToString("o")
                }
                else {
                    $obj[$col.ColumnName] = $val
                }
            }
            $rows += $obj
        }

        $backup.tables[$key] = [ordered]@{
            row_count = $rows.Count
            rows      = $rows
        }
    }

    $backup | ConvertTo-Json -Depth 10 | Set-Content -Path $backupFile -Encoding UTF8
    Write-Output "Backup saved: $backupFile (tables: $($tablesDt.Rows.Count))"
}
finally {
    $conn.Close()
}

if ($RetentionDays -gt 0) {
    $cutoff = (Get-Date).AddDays(-$RetentionDays)
    Get-ChildItem -Path $OutputDir -Filter "fabriva_db_*.json" |
        Where-Object { $_.LastWriteTime -lt $cutoff } |
        ForEach-Object {
            Remove-Item -Path $_.FullName -Force
            Write-Output "Pruned expired backup: $($_.Name)"
        }
}
