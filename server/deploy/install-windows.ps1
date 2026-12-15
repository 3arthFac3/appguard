# AppGuard Console - инсталиране на Windows компютър в офиса, с Cloudflare Tunnel.
# Не се отварят портове: конзолата слуша само на 127.0.0.1, а cloudflared я публикува навън.
#
# Стартирайте PowerShell като администратор в папка server\deploy:
#   powershell -ExecutionPolicy Bypass -File .\install-windows.ps1 -TunnelToken "eyJh..."
#
# Или на ваш сървър с публичен IP адрес и домейн (без Cloudflare), с автоматичен HTTPS:
#   powershell -ExecutionPolicy Bypass -File .\install-windows.ps1 -Domain console.firma.bg
#   (DNS записът трябва да сочи към сървъра; отварят се портове 80 и 443 САМО на този сървър)
#
# Повторно изпълнение = обновяване (данните се запазват).
# Параметри:
#   -TunnelToken  : токенът на тунела от Cloudflare Zero Trust (може и по-късно)
#   -Domain       : публичен домейн за директно хостване с HTTPS (Caddy + Let's Encrypt)
#   -InstallDir   : по подразбиране C:\AppGuardConsole
#   -Port         : локален порт, по подразбиране 8000
#   -NoTask       : само подготвя файловете (за тест, без автоматичен старт)
param(
    [string]$TunnelToken,
    [string]$Domain,
    [string]$InstallDir = 'C:\AppGuardConsole',
    [int]$Port = 8000,
    [switch]$NoTask
)
$ErrorActionPreference = 'Stop'
$taskName = 'AppGuard Console'
$serverDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

$isAdmin = (New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin -and -not $NoTask) { Write-Host 'Стартирайте PowerShell като администратор.' -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 1. Python
function Find-Python {
    foreach ($cmd in @('py -3', 'python')) {
        try {
            $parts = $cmd.Split(' ')
            $v = & $parts[0] $parts[1..9] -c "import sys; print(sys.executable if sys.version_info >= (3, 10) else '')" 2>$null
            if ($LASTEXITCODE -eq 0 -and $v -and (Test-Path $v.Trim())) { return $v.Trim() }
        } catch { }
    }
    return $null
}
$python = Find-Python
if (-not $python) {
    Write-Host 'Python 3.10+ не е намерен - инсталиране чрез winget...'
    winget install --id Python.Python.3.12 -e --scope machine --accept-source-agreements --accept-package-agreements
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
    $python = Find-Python
    if (-not $python) { throw 'Python не може да бъде инсталиран. Инсталирайте Python 3.12 ръчно от python.org и пуснете скрипта отново.' }
}
Write-Host "Python: $python"

# ---------------------------------------------------------------- 2. Файлове
if (-not $NoTask -and (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue)) {
    Write-Host 'Спиране на работещата версия...'
    Stop-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
    Get-CimInstance Win32_Process -Filter "Name = 'python.exe'" | Where-Object { $_.CommandLine -like "*$InstallDir*uvicorn*" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
}
New-Item -ItemType Directory -Force $InstallDir, (Join-Path $InstallDir 'data') | Out-Null
if (Test-Path (Join-Path $InstallDir 'app')) { Remove-Item (Join-Path $InstallDir 'app') -Recurse -Force }
Copy-Item (Join-Path $serverDir 'app') $InstallDir -Recurse -Force
Get-ChildItem (Join-Path $InstallDir 'app') -Recurse -Directory -Filter __pycache__ | Remove-Item -Recurse -Force
Copy-Item (Join-Path $serverDir 'requirements.txt') $InstallDir -Force

$venvPy = Join-Path $InstallDir '.venv\Scripts\python.exe'
if (-not (Test-Path $venvPy)) { & $python -m venv (Join-Path $InstallDir '.venv'); if ($LASTEXITCODE) { throw 'venv' } }
& $venvPy -m pip install --disable-pip-version-check -q --upgrade pip
& $venvPy -m pip install --disable-pip-version-check -q -r (Join-Path $InstallDir 'requirements.txt')
if ($LASTEXITCODE) { throw 'Неуспешно инсталиране на библиотеките.' }

$data = Join-Path $InstallDir 'data'
if ($isAdmin) {
    # Базата с данни: само SYSTEM и администраторите
    icacls $data /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null
}

$run = @"
@echo off
rem Starts AppGuard Console (used by the scheduled task "$taskName")
cd /d "$InstallDir"
set PYTHONUTF8=1
set PYTHONIOENCODING=utf-8
set APPGUARD_DB=$data\appguard.db
set APPGUARD_TRUST_PROXY=1
"$venvPy" -m uvicorn app.main:app --host 127.0.0.1 --port $Port --proxy-headers --timeout-keep-alive 75 >> "$data\console.log" 2>&1
"@
[IO.File]::WriteAllText((Join-Path $InstallDir 'run-console.cmd'), $run, [Text.Encoding]::ASCII)

if ($NoTask) { Write-Host "Файловете са подготвени в $InstallDir (без автоматичен старт)."; exit 0 }

# ---------------------------------------------------------------- 3. Автоматичен старт (без нужда от влизане в Windows)
$action = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument ('/c "' + (Join-Path $InstallDir 'run-console.cmd') + '"')
$trigger = New-ScheduledTaskTrigger -AtStartup
$principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
    -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
Start-ScheduledTask -TaskName $taskName

Write-Host 'Изчакване на конзолата...'
$ok = $false
for ($i = 0; $i -lt 30; $i++) {
    Start-Sleep -Seconds 1
    try { if ((Invoke-WebRequest "http://127.0.0.1:$Port/healthz" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200) { $ok = $true; break } } catch { }
}
if (-not $ok) { throw "Конзолата не стартира. Вижте $data\console.log" }
Write-Host "Конзолата работи локално: http://127.0.0.1:$Port" -ForegroundColor Green

# ---------------------------------------------------------------- 4. Cloudflare Tunnel
if ($TunnelToken) {
    $cf = Get-Command cloudflared -ErrorAction SilentlyContinue
    $cfPath = if ($cf) { $cf.Source } else { $null }
    foreach ($p in @("${env:ProgramFiles(x86)}\cloudflared\cloudflared.exe", "$env:ProgramFiles\cloudflared\cloudflared.exe")) {
        if (-not $cfPath -and (Test-Path $p)) { $cfPath = $p }
    }
    if (-not $cfPath) {
        Write-Host 'Инсталиране на cloudflared чрез winget...'
        winget install --id Cloudflare.cloudflared -e --accept-source-agreements --accept-package-agreements
        foreach ($p in @("${env:ProgramFiles(x86)}\cloudflared\cloudflared.exe", "$env:ProgramFiles\cloudflared\cloudflared.exe")) {
            if (-not $cfPath -and (Test-Path $p)) { $cfPath = $p }
        }
        if (-not $cfPath) { throw 'cloudflared не е намерен след инсталиране.' }
    }
    if (Get-Service cloudflared -ErrorAction SilentlyContinue) {
        Write-Host 'cloudflared вече е инсталиран като услуга - пропускам (за смяна на токена: cloudflared service uninstall).'
    } else {
        & $cfPath service install $TunnelToken
        if ($LASTEXITCODE) { throw 'Неуспешно инсталиране на услугата cloudflared.' }
    }
    Write-Host 'Cloudflare Tunnel е активен.' -ForegroundColor Green
} else {
    Write-Host 'Тунелът не е настроен (няма -TunnelToken). Пуснете скрипта отново с токена, когато е готов.' -ForegroundColor Yellow
}

# ---------------------------------------------------------------- 4б. Директно хостване с HTTPS (Caddy)
if ($Domain) {
    $caddyDir = Join-Path $InstallDir 'caddy'
    New-Item -ItemType Directory -Force $caddyDir | Out-Null
    $caddy = Get-Command caddy -ErrorAction SilentlyContinue
    $caddyPath = if ($caddy) { $caddy.Source } else { $null }
    if (-not $caddyPath) {
        Write-Host 'Инсталиране на Caddy (HTTPS) чрез winget...'
        winget install --id CaddyServer.Caddy -e --scope machine --accept-source-agreements --accept-package-agreements
        $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
        $caddy = Get-Command caddy -ErrorAction SilentlyContinue
        if ($caddy) { $caddyPath = $caddy.Source }
        foreach ($p in @("$env:ProgramFiles\WinGet\Links\caddy.exe", "$env:LOCALAPPDATA\Microsoft\WinGet\Links\caddy.exe")) {
            if (-not $caddyPath -and (Test-Path $p)) { $caddyPath = $p }
        }
        if (-not $caddyPath) { throw 'Caddy не е намерен след инсталиране.' }
    }
    # Копие на caddy.exe в папката на конзолата (задачата работи като SYSTEM)
    Copy-Item $caddyPath (Join-Path $caddyDir 'caddy.exe') -Force
    $caddyfile = @"
$Domain {
	encode gzip
	reverse_proxy 127.0.0.1:$Port {
		transport http {
			read_timeout 90s
		}
	}
	header {
		Strict-Transport-Security "max-age=31536000"
		X-Content-Type-Options nosniff
		X-Frame-Options DENY
	}
}
"@
    [IO.File]::WriteAllText((Join-Path $caddyDir 'Caddyfile'), $caddyfile, (New-Object Text.UTF8Encoding($false)))
    $caddyRun = @"
@echo off
cd /d "$caddyDir"
set XDG_DATA_HOME=$caddyDir\data
set XDG_CONFIG_HOME=$caddyDir\config
"$caddyDir\caddy.exe" run --config "$caddyDir\Caddyfile" --adapter caddyfile >> "$caddyDir\caddy.log" 2>&1
"@
    [IO.File]::WriteAllText((Join-Path $caddyDir 'run-caddy.cmd'), $caddyRun, [Text.Encoding]::ASCII)
    $a2 = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument ('/c "' + (Join-Path $caddyDir 'run-caddy.cmd') + '"')
    Register-ScheduledTask -TaskName "$taskName HTTPS" -Action $a2 -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
    foreach ($port in 80, 443) {
        if (-not (Get-NetFirewallRule -DisplayName "AppGuard Console $port" -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName "AppGuard Console $port" -Direction Inbound -Protocol TCP -LocalPort $port -Action Allow | Out-Null
        }
    }
    Stop-ScheduledTask -TaskName "$taskName HTTPS" -ErrorAction SilentlyContinue
    Start-ScheduledTask -TaskName "$taskName HTTPS"
    Write-Host "HTTPS: https://$Domain  (сертификатът се издава автоматично при първото отваряне)" -ForegroundColor Green
    Write-Host 'Уверете се, че рутерът пренасочва портове 80 и 443 към този сървър.' -ForegroundColor Yellow
}

# ---------------------------------------------------------------- 5. Начална парола
$log = Get-Content "$data\console.log" -Encoding UTF8 -ErrorAction SilentlyContinue
$pwLine = $log | Select-String 'Парола:' | Select-Object -Last 1
Write-Host ''
Write-Host '============================================================'
Write-Host ' AppGuard Console е инсталирана.'
Write-Host "  Програма: $InstallDir"
Write-Host "  Данни:    $data  (архивирайте appguard.db)"
if ($pwLine) { Write-Host "  Вход:     admin / $(($pwLine.Line -split 'Парола:')[1].Trim())  <- сменете я след първия вход" -ForegroundColor Yellow }
Write-Host '============================================================'
