param(
    [string]$ConnectionString = $env:FABRIVA_DB_CONNECTION_STRING,
    [string]$OutputDir = (Join-Path $PSScriptRoot "..\backups"),
    [int]$RetentionDays = 14,
    [string]$EncryptionKey = $env:BACKUP_ENCRYPTION_KEY,
    [switch]$RedactSecrets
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

if ([string]::IsNullOrWhiteSpace($EncryptionKey) -and -not $RedactSecrets) {
    throw "Refusing to write unencrypted backup containing credential hashes. Set BACKUP_ENCRYPTION_KEY (or -EncryptionKey) for AES-256 encryption, or pass -RedactSecrets."
}

$sensitiveColumns = @("password", "totp_secret_protected", "totp_pending_secret_protected", "two_factor_recovery_codes_hash")

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$timestamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmss")
$useEncryption = -not [string]::IsNullOrWhiteSpace($EncryptionKey)
$backupFile = Join-Path $OutputDir $(if ($useEncryption) { "fabriva_db_$timestamp.json.enc" } else { "fabriva_db_$timestamp.redacted.json" })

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
        secrets_redacted = [bool]$RedactSecrets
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
                $colName = $col.ColumnName
                if ($RedactSecrets -and ($name -eq "Users") -and ($sensitiveColumns -contains $colName.ToLowerInvariant())) {
                    $obj[$colName] = $null
                    continue
                }
                $val = $row[$colName]
                if ($val -is [DBNull]) {
                    $obj[$colName] = $null
                }
                elseif ($val -is [byte[]]) {
                    $obj[$colName] = [Convert]::ToBase64String($val)
                }
                elseif ($val -is [DateTime]) {
                    $obj[$colName] = $val.ToString("o")
                }
                else {
                    $obj[$colName] = $val
                }
            }
            $rows += $obj
        }

        $backup.tables[$key] = [ordered]@{
            row_count = $rows.Count
            rows      = $rows
        }
    }

    $jsonBytes = [System.Text.Encoding]::UTF8.GetBytes(($backup | ConvertTo-Json -Depth 10 -Compress))

    if ($useEncryption) {
        # Envelope: [4-byte magic "FBV1"][16-byte salt][16-byte IV][32-byte HMAC-SHA256][AES-256-CBC ciphertext]
        $salt = New-Object byte[] 16
        $iv = New-Object byte[] 16
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        $rng.GetBytes($salt)
        $rng.GetBytes($iv)
        $rng.Dispose()

        $kdf = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($EncryptionKey, $salt, 100000, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
        $encKey = $kdf.GetBytes(32)
        $macKey = $kdf.GetBytes(32)
        $kdf.Dispose()

        $aes = [System.Security.Cryptography.Aes]::Create()
        $aes.KeySize = 256
        $aes.Mode = [System.Security.Cryptography.CipherMode]::CBC
        $aes.Padding = [System.Security.Cryptography.PaddingMode]::PKCS7
        $aes.Key = $encKey
        $aes.IV = $iv
        $enc = $aes.CreateEncryptor()
        $cipher = $enc.TransformFinalBlock($jsonBytes, 0, $jsonBytes.Length)
        $enc.Dispose()
        $aes.Dispose()

        $macInput = New-Object byte[] ($salt.Length + $iv.Length + $cipher.Length)
        [Buffer]::BlockCopy($salt, 0, $macInput, 0, $salt.Length)
        [Buffer]::BlockCopy($iv, 0, $macInput, $salt.Length, $iv.Length)
        [Buffer]::BlockCopy($cipher, 0, $macInput, $salt.Length + $iv.Length, $cipher.Length)
        $hmac = New-Object System.Security.Cryptography.HMACSHA256(,$macKey)
        $tag = $hmac.ComputeHash($macInput)
        $hmac.Dispose()

        $magic = [System.Text.Encoding]::ASCII.GetBytes("FBV1")
        $ms = New-Object System.IO.MemoryStream
        $ms.Write($magic, 0, $magic.Length)
        $ms.Write($salt, 0, $salt.Length)
        $ms.Write($iv, 0, $iv.Length)
        $ms.Write($tag, 0, $tag.Length)
        $ms.Write($cipher, 0, $cipher.Length)
        [System.IO.File]::WriteAllBytes($backupFile, $ms.ToArray())
        $ms.Dispose()
        Write-Output "Encrypted backup saved: $backupFile (tables: $($tablesDt.Rows.Count), bytes: $((Get-Item $backupFile).Length))"
    }
    else {
        [System.IO.File]::WriteAllBytes($backupFile, $jsonBytes)
        Write-Output "Redacted backup saved: $backupFile (tables: $($tablesDt.Rows.Count), bytes: $((Get-Item $backupFile).Length))"
    }
}
finally {
    $conn.Close()
}

if ($RetentionDays -gt 0) {
    $cutoff = (Get-Date).AddDays(-$RetentionDays)
    Get-ChildItem -Path $OutputDir -Filter "fabriva_db_*" |
        Where-Object { $_.LastWriteTime -lt $cutoff } |
        ForEach-Object {
            Remove-Item -Path $_.FullName -Force
            Write-Output "Pruned expired backup: $($_.Name)"
        }
}
