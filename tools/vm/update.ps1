# Обновява AppGuard до версията от диска (настройките и данните се запазват).
$ErrorActionPreference = 'Stop'
$src = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'AppGuard'
$dst = Join-Path $env:ProgramFiles 'AppGuard'
Stop-Service AppGuard -Force
Get-Process AppGuardAgent, AppGuardAdmin -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
Copy-Item (Join-Path $src '*.exe'), (Join-Path $src '*.dll') $dst -Force
Start-Service AppGuard
Write-Host ('AppGuard е обновен: ' + (Get-Item (Join-Path $dst 'AppGuardService.exe')).LastWriteTime) -ForegroundColor Green
