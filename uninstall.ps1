# EduSafe - премахване (като администратор).
#   powershell -ExecutionPolicy Bypass -File .\uninstall.ps1 [-RemoveData]
param([switch]$RemoveData)
$ErrorActionPreference = 'Continue'

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Стартирайте PowerShell като администратор.' -ForegroundColor Red; exit 1
}

$dest = Join-Path $env:ProgramFiles 'AppGuard'
$data = Join-Path $env:ProgramData 'AppGuard'

if (Get-Service AppGuard -ErrorAction SilentlyContinue) {
    Stop-Service AppGuard -Force
    sc.exe delete AppGuard | Out-Null
}
Get-Process AppGuardAgent, AppGuardAdmin -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -Name 'AppGuardAgent' -ErrorAction SilentlyContinue
foreach ($n in 'EduSafe Admin.lnk', 'AppGuard Admin.lnk') { Remove-Item (Join-Path $env:ProgramData "Microsoft\Windows\Start Menu\Programs\$n") -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 1
Remove-Item $dest -Recurse -Force -ErrorAction SilentlyContinue
if ($RemoveData) {
    Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'Настройките и дневниците са изтрити.'
} else {
    Write-Host "Настройките и дневниците са запазени в $data (използвайте -RemoveData, за да ги изтриете)."
}
Write-Host 'EduSafe е премахнат.' -ForegroundColor Green
