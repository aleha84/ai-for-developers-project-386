param(
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

# Pick up tools installed after the current shell started (for example, mise via WinGet).
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'User') + ';' + [Environment]::GetEnvironmentVariable('Path', 'Machine')

function Test-Url {
    param([string]$Url)

    try {
        return (Invoke-WebRequest -UseBasicParsing -Uri $Url -TimeoutSec 2).StatusCode -eq 200
    }
    catch {
        return $false
    }
}

if (-not (Get-Command mise -ErrorAction SilentlyContinue)) {
    Write-Host 'mise not found in PATH. Restart the terminal or check the installation.' -ForegroundColor Red
    exit 1
}

$backendUrl = 'http://localhost:5000/health'
$frontendUrl = 'http://localhost:5173/'

if (-not (Test-Url $backendUrl)) {
    Write-Host 'Starting backend...' -ForegroundColor Cyan
    Start-Process cmd.exe -ArgumentList '/k', 'mise run dev:backend' -WorkingDirectory $root
}
else {
    Write-Host 'Backend is already running.' -ForegroundColor DarkGray
}

if (-not (Test-Url $frontendUrl)) {
    Write-Host 'Starting frontend...' -ForegroundColor Cyan
    Start-Process cmd.exe -ArgumentList '/k', 'mise run dev:frontend' -WorkingDirectory $root
}
else {
    Write-Host 'Frontend is already running.' -ForegroundColor DarkGray
}

Write-Host 'Waiting for both servers...' -ForegroundColor Cyan
$deadline = (Get-Date).AddSeconds(90)

while ((Get-Date) -lt $deadline) {
    if ((Test-Url $backendUrl) -and (Test-Url $frontendUrl)) {
        if (-not $NoBrowser) {
            Start-Process 'http://localhost:5173'
            Write-Host 'Opened http://localhost:5173' -ForegroundColor Green
        }
        else {
            Write-Host 'Both servers are ready; browser launch skipped.' -ForegroundColor Green
        }

        exit 0
    }

    Start-Sleep -Milliseconds 500
}

Write-Host 'Servers did not start in 90 seconds. Check the terminal windows.' -ForegroundColor Yellow
exit 1
