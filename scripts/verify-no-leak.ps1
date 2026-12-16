<#
.SYNOPSIS
  Çalışan Compose ortamında secret değerlerinin sızmadığını doğrular.

.DESCRIPTION
  secrets/*.txt ve .env içindeki değerleri okur (ekrana yazdırmaz) ve şunlarda arar:
    - imaj geçmişi (docker history) ve imaj ENV ayarları
    - container ortam değişkenleri (docker compose exec ... env)
    - container günlükleri (docker compose logs)
    - HTTP uç noktalarının yanıtları
    - git tarafından izlenen dosyalar
  Ayrıca servis bazlı erişimi (/secrets/visible) kontrol eder.
  Önce: ./scripts/init-secrets.ps1 ve docker compose up -d --build

.EXAMPLE
  ./scripts/verify-no-leak.ps1
  ./scripts/verify-no-leak.ps1 -BaseHost 192.168.1.49
#>
[CmdletBinding()]
param(
    [string]$BaseHost = 'localhost',
    [string]$Image = 'secrets-lab-api:local'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
$failures = 0

function Write-Check([string]$name, [bool]$ok, [string]$detail = '') {
    if ($ok) { Write-Host "[ OK ] $name" -ForegroundColor Green }
    else { Write-Host "[HATA] $name $detail" -ForegroundColor Red; $script:failures++ }
}

function Test-ContainsAny([string]$text, [string[]]$values) {
    foreach ($v in $values) { if ($text -and $text.Contains($v)) { return $true } }
    return $false
}

try {
    # --- Aranacak değerler (yalnızca bellekte) ---
    $values = New-Object System.Collections.Generic.List[string]
    foreach ($f in 'db_connection.txt', 'payment_api_key.txt', 'nuget_token.txt') {
        $p = Join-Path $root "secrets/$f"
        if (Test-Path $p) {
            $v = [IO.File]::ReadAllText($p)
            if ($v.Length -ge 8) { $values.Add($v) }
        }
    }
    # Bağlantı dizesinin içindeki parolayı ayrıca ara
    $db = Join-Path $root 'secrets/db_connection.txt'
    if (Test-Path $db) {
        $m = [regex]::Match([IO.File]::ReadAllText($db), '(?i)(?:Password|Pwd)=([^;]+)')
        if ($m.Success) { $values.Add($m.Groups[1].Value) }
    }
    $envFile = Join-Path $root '.env'
    if (Test-Path $envFile) {
        $m = [regex]::Match([IO.File]::ReadAllText($envFile), '(?m)^TELEMETRY_TOKEN=(.+)$')
        if ($m.Success) { $values.Add($m.Groups[1].Value.Trim()) }
    }
    if ($values.Count -eq 0) { throw 'Secret dosyası bulunamadı. Önce scripts/init-secrets.ps1 çalıştırın.' }
    Write-Host "Aranan secret sayısı: $($values.Count) (değerler yazdırılmaz)"
    Write-Host ''

    # --- 1. İmaj ---
    $history = (docker history --no-trunc --format '{{.CreatedBy}}' $Image) -join "`n"
    Write-Check 'İmaj geçmişinde secret yok' (-not (Test-ContainsAny $history $values))
    $imageEnv = (docker image inspect $Image --format '{{json .Config.Env}}') -join ''
    Write-Check 'İmaj ENV ayarlarında secret yok' (-not (Test-ContainsAny $imageEnv $values))

    # --- 2. Container ortamı ve günlükler ---
    foreach ($svc in 'api', 'telemetry') {
        $envText = (docker compose exec -T $svc env) -join "`n"
        Write-Check "$svc ortam değişkenlerinde secret yok" (-not (Test-ContainsAny $envText $values))
    }
    $logs = (docker compose logs --no-color 2>&1) -join "`n"
    Write-Check 'Container günlüklerinde secret yok' (-not (Test-ContainsAny $logs $values))

    # --- 3. HTTP yanıtları ---
    $urls = @(
        "http://${BaseHost}:5260/", "http://${BaseHost}:5260/health", "http://${BaseHost}:5260/secrets/status",
        "http://${BaseHost}:5260/secrets/visible", "http://${BaseHost}:5260/db/connection-info",
        "http://${BaseHost}:5260/rotation/status", "http://${BaseHost}:5261/secrets/visible",
        "http://${BaseHost}:5261/rotation/status"
    )
    foreach ($u in $urls) {
        try { $body = (Invoke-WebRequest -Uri $u -UseBasicParsing).Content }
        catch { $body = "$($_.ErrorDetails.Message)" }
        Write-Check "Yanıtta secret yok: $u" (-not (Test-ContainsAny $body $values))
    }

    # --- 4. Servis bazlı erişim ---
    $apiFiles = (Invoke-RestMethod "http://${BaseHost}:5260/secrets/visible").files -join ','
    $telFiles = (Invoke-RestMethod "http://${BaseHost}:5261/secrets/visible").files -join ','
    Write-Check 'api yalnızca kendi secret dosyalarını görüyor' ($apiFiles -eq 'ConnectionStrings__Main,PaymentApi__ApiKey') "(görülen: $apiFiles)"
    Write-Check 'telemetry yalnızca Telemetry__Token görüyor' ($telFiles -eq 'Telemetry__Token') "(görülen: $telFiles)"

    # --- 5. Git ---
    $tracked = (git ls-files secrets .env) -join ','
    Write-Check 'Git yalnızca örnek dosyaları izliyor' (($tracked -split ',' | Where-Object { $_ -and $_ -notlike '*.example' }).Count -eq 0) "(izlenen: $tracked)"
}
finally {
    Pop-Location
}

Write-Host ''
if ($failures -gt 0) { Write-Host "$failures kontrol başarısız." -ForegroundColor Red; exit 1 }
Write-Host 'Tüm sızıntı kontrolleri başarılı.' -ForegroundColor Green
