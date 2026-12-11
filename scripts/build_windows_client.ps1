param(
    [string]$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.0.41f1\Editor\Unity.exe",
    [string]$LogFile = ""
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$unityProject = Join-Path $repoRoot "src\Client.Unity"

if (-not (Test-Path $UnityExe)) {
    Write-Error "Unity executable not found at: $UnityExe"
    exit 1
}

if ([string]::IsNullOrWhiteSpace($LogFile)) {
    $LogFile = Join-Path $repoRoot "builds\WindowsClient\build.log"
}
$logDir = Split-Path -Parent $LogFile
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

$running = Get-Process Unity -ErrorAction SilentlyContinue
if ($running) {
    Write-Warning "Unity Editor is currently open (PID $($running[0].Id)). Close Unity Editor first or build via Menu: AF -> Build Windows Client."
    exit 2
}

Write-Host "Building AF Windows Standalone client (Windowed 1280x720)..."
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $UnityExe
$psi.Arguments = "-batchmode -quit -projectPath `"$unityProject`" -executeMethod AF.Client.Editor.AFBuildPipeline.BuildWindowsClientFromCli -logFile `"$LogFile`""
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
$proc.WaitForExit()

if ($proc.ExitCode -ne 0) {
    Write-Error "Unity Windows build failed (ExitCode=$($proc.ExitCode)). Check $LogFile"
    exit $proc.ExitCode
}

$exePath = Join-Path $repoRoot "builds\WindowsClient\AF.exe"
Write-Host "Build completed cleanly: $exePath"
