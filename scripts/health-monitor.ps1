param(
    [string]$HealthUrl = "http://localhost:5000/api/health",
    [string]$LogFile = (Join-Path $PSScriptRoot "..\logs\health-monitor.log"),
    [string]$WebhookUrl = $env:HEALTH_ALERT_WEBHOOK_URL,
    [int]$TimeoutSeconds = 10
)

$ErrorActionPreference = "Stop"

$logDir = Split-Path -Parent $LogFile
if (-not [string]::IsNullOrWhiteSpace($logDir)) {
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
}

$now = (Get-Date).ToUniversalTime().ToString("o")
$status = "Unreachable"
$detail = ""
$isAlert = $false

try {
    $resp = Invoke-WebRequest -Uri $HealthUrl -TimeoutSec $TimeoutSeconds -UseBasicParsing -ErrorAction Stop
    $body = $resp.Content | ConvertFrom-Json
    $status = $body.status
    $detail = "db=$($body.database) storage=$($body.storage.status) ledger=$($body.ledger) failedOutbox=$($body.failedOutboxCount)"
    if ($status -ne "Healthy") {
        $isAlert = $true
    }
}
catch {
    $isAlert = $true
    $detail = $_.Exception.Message
}

$entry = "$now [$status] $HealthUrl $detail"
Add-Content -Path $LogFile -Value $entry -Encoding UTF8
Write-Output $entry

if ($isAlert -and -not [string]::IsNullOrWhiteSpace($WebhookUrl)) {
    try {
        $payload = @{
            text = "FABRIVA Health Alert: $entry"
            content = "FABRIVA Health Alert: $entry"
        } | ConvertTo-Json
        Invoke-RestMethod -Uri $WebhookUrl -Method Post -ContentType "application/json" -Body $payload -TimeoutSec $TimeoutSeconds | Out-Null
        Write-Output "Webhook alert sent."
    }
    catch {
        Add-Content -Path $LogFile -Value "$now [AlertError] Failed to deliver webhook: $($_.Exception.Message)" -Encoding UTF8
    }
}

if ($isAlert) {
    exit 1
}
exit 0
