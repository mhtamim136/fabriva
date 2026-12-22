param(
    [string]$OrganizationsRoot = "$PSScriptRoot\..\test-network\organizations\peerOrganizations",
    [string]$OpenSslPath = "C:\Program Files\Git\usr\bin\openssl.exe"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $OpenSslPath)) {
    throw "OpenSSL not found at $OpenSslPath"
}

$roles = @(
    @{ Org = "org1.example.com"; User = "Exporter";  RoleAttr = "exporter" },
    @{ Org = "org1.example.com"; User = "PortAdmin"; RoleAttr = "admin"    },
    @{ Org = "org2.example.com"; User = "Bank";      RoleAttr = "bank"     },
    @{ Org = "org2.example.com"; User = "Buyer";     RoleAttr = "buyer"    }
)

foreach ($r in $roles) {
    $orgDir = Join-Path $OrganizationsRoot $r.Org
    $caCert = Join-Path $orgDir "ca\ca.$($r.Org)-cert.pem"
    $caKey  = Join-Path $orgDir "ca\priv_sk"

    if (-not (Test-Path $caCert) -or -not (Test-Path $caKey)) {
        throw "CA cert/key missing in $orgDir\ca"
    }

    $userLabel = "$($r.User)@$($r.Org)"
    $userMsp   = Join-Path $orgDir "users\$userLabel\msp"
    $signDir   = Join-Path $userMsp "signcerts"
    $keyDir    = Join-Path $userMsp "keystore"
    $caDest    = Join-Path $userMsp "cacerts"
    $tlsDest   = Join-Path $userMsp "tlscacerts"

    New-Item -ItemType Directory -Path $signDir, $keyDir, $caDest, $tlsDest -Force | Out-Null

    $keyPath  = Join-Path $keyDir "priv_sk"
    $certPath = Join-Path $signDir "$userLabel-cert.pem"
    $csrPath  = Join-Path $env:TEMP "$userLabel.csr"
    $extPath  = Join-Path $env:TEMP "$userLabel.ext"

    $attrJson = "{""attrs"":{""fabriva.role"":""$($r.RoleAttr)""}}"
    $hexBytes = ([System.Text.Encoding]::UTF8.GetBytes($attrJson) | ForEach-Object { $_.ToString("x2") }) -join ""

    @(
        "keyUsage = critical,digitalSignature"
        "basicConstraints = critical,CA:FALSE"
        "subjectKeyIdentifier = hash"
        "authorityKeyIdentifier = keyid,issuer"
        "1.2.3.4.5.6.7.8.1 = DER:$hexBytes"
    ) | Set-Content -Path $extPath -Encoding Ascii

    $prevErr = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    & $OpenSslPath ecparam -name prime256v1 -genkey -noout -out $keyPath 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed generating key for $userLabel" }
    & $OpenSslPath req -new -key $keyPath -out $csrPath -subj "/C=US/ST=California/L=San Francisco/OU=client/CN=$userLabel" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed creating CSR for $userLabel" }
    & $OpenSslPath x509 -req -in $csrPath -CA $caCert -CAkey $caKey -CAcreateserial -out $certPath -days 3650 -sha256 -extfile $extPath 2>&1 | Out-Null
    $signCode = $LASTEXITCODE
    $ErrorActionPreference = $prevErr
    if ($signCode -ne 0) {
        throw "Failed signing cert for $userLabel"
    }

    Copy-Item $caCert (Join-Path $caDest "ca.$($r.Org)-cert.pem") -Force
    $tlsCa = Join-Path $orgDir "tlsca\tlsca.$($r.Org)-cert.pem"
    if (Test-Path $tlsCa) {
        Copy-Item $tlsCa (Join-Path $tlsDest "tlsca.$($r.Org)-cert.pem") -Force
    }

    $orgConfigYaml = Join-Path $orgDir "msp\config.yaml"
    if (Test-Path $orgConfigYaml) {
        Copy-Item $orgConfigYaml (Join-Path $userMsp "config.yaml") -Force
    }

    Remove-Item $csrPath, $extPath -Force -ErrorAction SilentlyContinue

    & $OpenSslPath verify -CAfile $caCert $certPath | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "OpenSSL verify failed for $userLabel"
    }

    Write-Output "Issued $userLabel (fabriva.role=$($r.RoleAttr)) -> verified against $caCert"
}
