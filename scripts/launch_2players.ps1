param(
    [string]$BackendUrl = "http://localhost:18080",
    [switch]$RebuildIfMissing
)

$ErrorActionPreference = "Continue"
$repoRoot = Split-Path -Parent $PSScriptRoot
$clientDir = Join-Path $repoRoot "builds\WindowsClient"
$exePath = Join-Path $clientDir "AF.exe"
$cfgPath = Join-Path $clientDir "af-config.json"

if (-not (Test-Path $exePath)) {
    if ($RebuildIfMissing) {
        & (Join-Path $PSScriptRoot "build_windows_client.ps1")
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    } else {
        Write-Error "AF.exe not found at $exePath. Run .\scripts\build_windows_client.ps1 first!"
        exit 1
    }
}

# Write af-config.json next to AF.exe so both windows connect automatically
$cfg = @{
    backendBaseUrl = $BackendUrl.TrimEnd('/')
    defaultHostAddress = "127.0.0.1"
} | ConvertTo-Json
Set-Content -Path $cfgPath -Value $cfg -Encoding UTF8

# Check backend health; start Docker Compose if needed
try {
    $h = Invoke-RestMethod "$($BackendUrl.TrimEnd('/'))/health" -TimeoutSec 2
    Write-Host "Backend reachable at $BackendUrl ($($h.status))"
} catch {
    Write-Host "Backend not reachable at $BackendUrl - starting Docker stack on port 18080..."
    Push-Location $repoRoot
    $env:BACKEND_PORT = "18080"
    docker compose up -d postgres redis backend
    Pop-Location
}

Write-Host "Launching 2 AF Windows clients (Windowed 1280x720)..."
Write-Host "  Window 1: Click [Tab] RPG -> Co-op & Home -> [Quick Login P1] -> Create Lobby"
Write-Host "  Window 2: Click [Tab] RPG -> Co-op & Home -> [Quick Login P2] -> Refresh -> Join / Trade / Visit"

Start-Process -FilePath $exePath -WorkingDirectory $clientDir -ArgumentList "-screen-width 960 -screen-height 680 -screen-fullscreen 0"
Start-Sleep -Seconds 1
Start-Process -FilePath $exePath -WorkingDirectory $clientDir -ArgumentList "-screen-width 960 -screen-height 680 -screen-fullscreen 0"
