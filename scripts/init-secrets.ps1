<#
.SYNOPSIS
  Yerel geliştirme için rastgele, gerçek olmayan secret dosyaları üretir.

.DESCRIPTION
  secrets/db_connection.txt, secrets/payment_api_key.txt, secrets/nuget_token.txt ve .env
  dosyalarını oluşturur. Mevcut dosyalar -Force verilmedikçe ezilmez.
  Üretilen değerler ekrana YAZDIRILMAZ. Bu dosyalar .gitignore ile repodan dışarıda tutulur.

.EXAMPLE
  ./scripts/init-secrets.ps1
  ./scripts/init-secrets.ps1 -Force   # rotasyon provası: yeni değerler üret
#>
[CmdletBinding()]
param(
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$secretsDir = Join-Path $root 'secrets'
New-Item -ItemType Directory -Force -Path $secretsDir | Out-Null

function New-RandomSecret([int]$bytes = 32) {
    $buffer = New-Object byte[] $bytes
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($buffer) } finally { $rng.Dispose() }
    # URL/bağlantı dizesi güvenli karakterler: base64url, '=' yok
    return [Convert]::ToBase64String($buffer).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

function Write-SecretFile([string]$path, [string]$value) {
    if ((Test-Path $path) -and -not $Force) {
        Write-Host "Atlandı (zaten var): $([IO.Path]::GetFileName($path))"
        return
    }
    # Sonda satır sonu olmadan, BOM'suz UTF-8 yaz: Key-per-file değeri birebir okur.
    [IO.File]::WriteAllText($path, $value, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Oluşturuldu: $([IO.Path]::GetFileName($path))"
}

$dbPassword = New-RandomSecret 24
Write-SecretFile (Join-Path $secretsDir 'db_connection.txt') `
    "Server=db.internal;Database=SecretsLab;User Id=secrets_lab_app;Password=$dbPassword;TrustServerCertificate=True"
Write-SecretFile (Join-Path $secretsDir 'payment_api_key.txt') ("pk_lab_" + (New-RandomSecret 32))

# Build-time belirteci yoksa boş dosya yeterli; Dockerfile boş dosyada özel feed adımını atlar.
$nugetPath = Join-Path $secretsDir 'nuget_token.txt'
if (-not (Test-Path $nugetPath)) {
    [IO.File]::WriteAllText($nugetPath, '', (New-Object System.Text.UTF8Encoding($false)))
    Write-Host 'Oluşturuldu: nuget_token.txt (boş)'
}

$envPath = Join-Path $root '.env'
$envContent = "TELEMETRY_TOKEN=tt_lab_$(New-RandomSecret 32)`nPRIVATE_FEED_URL=`n"
Write-SecretFile $envPath $envContent

Write-Host ''
Write-Host 'Secret dosyaları hazır. Değerler yazdırılmadı.'
Write-Host 'Öneri: secrets klasörü yalnızca sizin hesabınızca okunabilir olmalı (NTFS izinlerini kontrol edin).'
