param(
    [int]$BackendPort = 18080,
    [int]$CoopUdpPort = 7777
)

$ErrorActionPreference = "Stop"
Write-Host "Opening Windows Firewall ports for AF LAN / Tailscale Multiplayer..."
Write-Host "  TCP $BackendPort (REST + SignalR Backend)"
Write-Host "  UDP $CoopUdpPort (Unity NGO Host)"

$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Please run PowerShell as Administrator to create Windows Firewall rules."
    exit 1
}

New-NetFirewallRule -DisplayName "AF Backend TCP $BackendPort" -Direction Inbound -Protocol TCP -LocalPort $BackendPort -Action Allow -ErrorAction SilentlyContinue | Out-Null
New-NetFirewallRule -DisplayName "AF Co-op NGO UDP $CoopUdpPort" -Direction Inbound -Protocol UDP -LocalPort $CoopUdpPort -Action Allow -ErrorAction SilentlyContinue | Out-Null
Write-Host "Done! Friends on the same Wi-Fi or Tailscale can now connect to your IP."
