param(
    [Parameter(Mandatory = $true)]
    [string]$BackupFile,
    [string]$ConnectionString = $env:FABRIVA_DB_CONNECTION_STRING,
    [string]$EncryptionKey = $env:BACKUP_ENCRYPTION_KEY,
    [string]$ExpectedDatabase,
    [switch]$ConfirmRestore,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupFile)) {
    throw "Backup file not found: $BackupFile"
}

$rawBytes = [System.IO.File]::ReadAllBytes($BackupFile)
$magic = if ($rawBytes.Length -ge 4) { [System.Text.Encoding]::ASCII.GetString($rawBytes, 0, 4) } else { "" }

if ($magic -eq "FBV1") {
    if ([string]::IsNullOrWhiteSpace($EncryptionKey)) {
        throw "Encrypted backup requires BACKUP_ENCRYPTION_KEY (or -EncryptionKey)."
    }
    if ($rawBytes.Length -lt 68) {
        throw "Corrupt encrypted backup envelope."
    }

    $salt = New-Object byte[] 16
    $iv = New-Object byte[] 16
    $tag = New-Object byte[] 32
    $cipherLen = $rawBytes.Length - 68
    $cipher = New-Object byte[] $cipherLen

    [Buffer]::BlockCopy($rawBytes, 4, $salt, 0, 16)
    [Buffer]::BlockCopy($rawBytes, 20, $iv, 0, 16)
    [Buffer]::BlockCopy($rawBytes, 36, $tag, 0, 32)
    [Buffer]::BlockCopy($rawBytes, 68, $cipher, 0, $cipherLen)

    $kdf = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($EncryptionKey, $salt, 100000, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    $encKey = $kdf.GetBytes(32)
    $macKey = $kdf.GetBytes(32)
    $kdf.Dispose()

    $macInput = New-Object byte[] ($salt.Length + $iv.Length + $cipher.Length)
    [Buffer]::BlockCopy($salt, 0, $macInput, 0, $salt.Length)
    [Buffer]::BlockCopy($iv, 0, $macInput, $salt.Length, $iv.Length)
    [Buffer]::BlockCopy($cipher, 0, $macInput, $salt.Length + $iv.Length, $cipher.Length)
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(,$macKey)
    $expectedTag = $hmac.ComputeHash($macInput)
    $hmac.Dispose()

    $diff = 0
    for ($i = 0; $i -lt 32; $i++) {
        $diff = $diff -bor ($tag[$i] -bxor $expectedTag[$i])
    }
    if ($diff -ne 0) {
        throw "Backup authentication failed: wrong encryption key or tampered file."
    }

    $aes = [System.Security.Cryptography.Aes]::Create()
    $aes.KeySize = 256
    $aes.Mode = [System.Security.Cryptography.CipherMode]::CBC
    $aes.Padding = [System.Security.Cryptography.PaddingMode]::PKCS7
    $aes.Key = $encKey
    $aes.IV = $iv
    $dec = $aes.CreateDecryptor()
    $jsonBytes = $dec.TransformFinalBlock($cipher, 0, $cipher.Length)
    $dec.Dispose()
    $aes.Dispose()
    $jsonText = [System.Text.Encoding]::UTF8.GetString($jsonBytes)
}
else {
    $jsonText = [System.Text.Encoding]::UTF8.GetString($rawBytes)
}

$backup = $jsonText | ConvertFrom-Json
$tableProps = @($backup.tables.PSObject.Properties)

# Strict identifier validation prevents SQL injection from tampered/untrusted backup keys.
$identRegex = '^[A-Za-z_][A-Za-z0-9_]*$'
foreach ($tp in $tableProps) {
    $parts = $tp.Name.Split('.')
    if ($parts.Count -ne 2 -or $parts[0] -notmatch $identRegex -or $parts[1] -notmatch $identRegex) {
        throw "Unsafe table identifier in backup file: '$($tp.Name)'."
    }
}

Write-Output "Backup verified: database=$($backup.database) exported=$($backup.exported_at_utc) redacted=$($backup.secrets_redacted) tables=$($tableProps.Count)"
foreach ($tp in $tableProps) {
    Write-Output "  $($tp.Name): $($tp.Value.row_count) rows"
}

if ($DryRun) {
    Write-Output "DryRun complete — database was not modified."
    exit 0
}

if ($backup.secrets_redacted -eq $true) {
    throw "Cannot perform full restore from a redacted backup (password/2FA columns are null). Use an encrypted full backup."
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw "Connection string required for non-DryRun restore. Set FABRIVA_DB_CONNECTION_STRING."
}

if ([string]::IsNullOrWhiteSpace($ExpectedDatabase)) {
    throw "Safety check failed: -ExpectedDatabase <dbName> is mandatory for destructive restore."
}

if (-not $ConfirmRestore) {
    throw "Safety check failed: -ConfirmRestore switch is mandatory before deleting existing table data."
}

function Quote-SqlIdentifier([string]$name) {
    if ($name -notmatch $identRegex) {
        throw "Refusing unsafe SQL identifier: '$name'."
    }
    return "[" + $name.Replace("]", "]]") + "]"
}

Add-Type -AssemblyName System.Data
$conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$conn.Open()

if (-not [string]::Equals($conn.Database, $ExpectedDatabase, [System.StringComparison]::OrdinalIgnoreCase)) {
    $actualDb = $conn.Database
    $conn.Close()
    throw "Safety check failed: connected database '$actualDb' does not match -ExpectedDatabase '$ExpectedDatabase'."
}

$tx = $conn.BeginTransaction()

try {
    # Load allowlist of real base tables from catalog (never trust backup names blindly).
    $catalogCmd = $conn.CreateCommand()
    $catalogCmd.Transaction = $tx
    $catalogCmd.CommandText = "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';"
    $catalogAdapter = New-Object System.Data.SqlClient.SqlDataAdapter $catalogCmd
    $catalogDt = New-Object System.Data.DataTable
    [void]$catalogAdapter.Fill($catalogDt)
    $validTables = @{}
    foreach ($cr in $catalogDt.Rows) {
        $validTables["$($cr.TABLE_SCHEMA).$($cr.TABLE_NAME)"] = $true
    }

    $cmd = $conn.CreateCommand()
    $cmd.Transaction = $tx
    $cmd.CommandText = "EXEC sp_MSforeachtable 'ALTER TABLE ? NOCHECK CONSTRAINT ALL';"
    [void]$cmd.ExecuteNonQuery()

    foreach ($tp in $tableProps) {
        if (-not $validTables.ContainsKey($tp.Name)) {
            throw "Backup references unknown table '$($tp.Name)' not present in target database catalog."
        }

        $parts = $tp.Name.Split('.')
        $schema = $parts[0]
        $table = $parts[1]
        if ($table -eq "__EFMigrationsHistory") { continue }

        $qSchema = Quote-SqlIdentifier $schema
        $qTable = Quote-SqlIdentifier $table
        $fullName = "$schema.$table"

        $del = $conn.CreateCommand()
        $del.Transaction = $tx
        $del.CommandText = "DELETE FROM $qSchema.$qTable;"
        [void]$del.ExecuteNonQuery()

        $metaCmd = $conn.CreateCommand()
        $metaCmd.Transaction = $tx
        $metaCmd.CommandText = "SELECT c.name, c.is_identity, t.name AS type_name FROM sys.columns c JOIN sys.types t ON c.user_type_id = t.user_type_id WHERE c.object_id = OBJECT_ID(@fullName);"
        [void]$metaCmd.Parameters.AddWithValue("@fullName", $fullName)
        $metaAdapter = New-Object System.Data.SqlClient.SqlDataAdapter $metaCmd
        $metaDt = New-Object System.Data.DataTable
        [void]$metaAdapter.Fill($metaDt)

        $writableCols = @()
        $hasIdentity = $false
        $binaryCols = @{}
        foreach ($mc in $metaDt.Rows) {
            if ($mc.type_name -eq "timestamp" -or $mc.type_name -eq "rowversion") { continue }
            $writableCols += $mc.name
            if ($mc.is_identity) { $hasIdentity = $true }
            if ($mc.type_name -in @("varbinary", "binary", "image")) { $binaryCols[$mc.name] = $true }
        }

        if ($hasIdentity) {
            $idOn = $conn.CreateCommand(); $idOn.Transaction = $tx
            $idOn.CommandText = "SET IDENTITY_INSERT $qSchema.$qTable ON;"
            [void]$idOn.ExecuteNonQuery()
        }

        foreach ($rowObj in $tp.Value.rows) {
            $colList = ($writableCols | ForEach-Object { Quote-SqlIdentifier $_ }) -join ", "
            $paramNames = @()
            for ($pi = 0; $pi -lt $writableCols.Count; $pi++) {
                $paramNames += "@p$pi"
            }
            $paramList = $paramNames -join ", "
            $ins = $conn.CreateCommand(); $ins.Transaction = $tx
            $ins.CommandText = "INSERT INTO $qSchema.$qTable ($colList) VALUES ($paramList);"
            for ($pi = 0; $pi -lt $writableCols.Count; $pi++) {
                $col = $writableCols[$pi]
                $val = $rowObj.$col
                if ($null -eq $val) {
                    [void]$ins.Parameters.AddWithValue("@p$pi", [DBNull]::Value)
                }
                elseif ($binaryCols.ContainsKey($col) -and $val -is [string]) {
                    [void]$ins.Parameters.AddWithValue("@p$pi", [Convert]::FromBase64String($val))
                }
                else {
                    [void]$ins.Parameters.AddWithValue("@p$pi", $val)
                }
            }
            [void]$ins.ExecuteNonQuery()
        }

        if ($hasIdentity) {
            $idOff = $conn.CreateCommand(); $idOff.Transaction = $tx
            $idOff.CommandText = "SET IDENTITY_INSERT $qSchema.$qTable OFF;"
            [void]$idOff.ExecuteNonQuery()
        }
    }

    $chk = $conn.CreateCommand(); $chk.Transaction = $tx
    $chk.CommandText = "EXEC sp_MSforeachtable 'ALTER TABLE ? WITH CHECK CHECK CONSTRAINT ALL';"
    [void]$chk.ExecuteNonQuery()

    $tx.Commit()
    Write-Output "Restore completed successfully into '$ExpectedDatabase'."
}
catch {
    $tx.Rollback()
    throw
}
finally {
    $conn.Close()
}
