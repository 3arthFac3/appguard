# EduSafe - инсталиране (стартирайте като администратор от папката с компилираните файлове).
#   powershell -ExecutionPolicy Bypass -File .\install.ps1
# Параметри:
#   -Enforce        : включва блокирането веднага (по подразбиране започва в режим "само наблюдение")
#   -ServerUrl      : адрес на конзолата (напр. https://appguard.firma.bg) - включва онлайн управлението
#   -EnrollmentKey  : ключът за регистрация на клиента (училището) от конзолата
#   -Group          : кабинетът/групата, напр. "Кабинет 2"
#   -LicenseFile    : файл .lic (за компютри без онлайн управление; иначе лицензът идва от конзолата)
# Пример (готовата команда се копира от конзолата: Клиенти -> Инсталиране):
#   .\install.ps1 -ServerUrl https://appguard.firma.bg -EnrollmentKey ABCD-EFGH-JKLM-NPQR -Group "Кабинет 2"
param(
    [switch]$Enforce,
    [string]$ServerUrl = '',
    [string]$EnrollmentKey = '',
    [string]$Group = '',
    [string]$LicenseFile = ''
)
$ErrorActionPreference = 'Stop'

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Стартирайте PowerShell като администратор.' -ForegroundColor Red; exit 1
}

$src  = Split-Path -Parent $MyInvocation.MyCommand.Path
$dest = Join-Path $env:ProgramFiles 'AppGuard'
$data = Join-Path $env:ProgramData 'AppGuard'
$svc  = 'AppGuard'
$files = 'AppGuard.Core.dll', 'AppGuardService.exe', 'AppGuardAgent.exe', 'AppGuardAdmin.exe'
foreach ($f in $files) { if (-not (Test-Path (Join-Path $src $f))) { throw "Липсва $f - първо изпълнете build.ps1" } }

# 1) Спиране на стара версия (ако има)
if (Get-Service $svc -ErrorAction SilentlyContinue) {
    Write-Host 'Спиране на предишната версия...'
    Stop-Service $svc -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
}
Get-Process AppGuardAgent -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

# 2) Копиране на файловете в Program Files (обикновените потребители нямат право да ги променят)
New-Item -ItemType Directory -Force $dest | Out-Null
foreach ($f in $files) { Copy-Item (Join-Path $src $f) $dest -Force }
Copy-Item (Join-Path $src 'uninstall.ps1') $dest -Force -ErrorAction SilentlyContinue

# 3) Папка с данни: само SYSTEM и администратори
New-Item -ItemType Directory -Force $data | Out-Null
icacls $data /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null

# 4) Windows услуга: автоматичен старт, рестартиране при срив
$bin = '"' + (Join-Path $dest 'AppGuardService.exe') + '"'
if (-not (Get-Service $svc -ErrorAction SilentlyContinue)) {
    sc.exe create $svc binPath= $bin start= auto obj= LocalSystem DisplayName= 'EduSafe Protection' | Out-Null
}
else {
    sc.exe config $svc binPath= $bin start= auto DisplayName= 'EduSafe Protection' | Out-Null
}
sc.exe description $svc 'Allows only approved applications to run. / Разрешава само одобрените програми.' | Out-Null
sc.exe failure $svc reset= 86400 actions= restart/5000/restart/5000/restart/30000 | Out-Null
sc.exe failureflag $svc 1 | Out-Null
# Само SYSTEM и администраторите могат да спират/конфигурират услугата; потребителите могат само да я виждат.
sc.exe sdset $svc 'D:(A;;CCLCSWRPWPDTLOCRRC;;;SY)(A;;CCDCLCSWRPWPDTLOCRSDRCWDWO;;;BA)(A;;CCLCSWLOCRRC;;;IU)(A;;CCLCSWLOCRRC;;;SU)' | Out-Null

# 5) Агентът стартира при влизане на всеки потребител
New-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -Name 'AppGuardAgent' `
    -Value ('"' + (Join-Path $dest 'AppGuardAgent.exe') + '"') -PropertyType String -Force | Out-Null

# 6) Пряк път към панела в менюто "Старт" (само за администратори - панелът изисква повишени права)
$startMenu = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs'
Remove-Item (Join-Path $startMenu 'AppGuard Admin.lnk') -ErrorAction SilentlyContinue   # старото име
$lnkPath = Join-Path $startMenu 'EduSafe Admin.lnk'
$sh = New-Object -ComObject WScript.Shell
$lnk = $sh.CreateShortcut($lnkPath)
$lnk.TargetPath = Join-Path $dest 'AppGuardAdmin.exe'
$lnk.Description = 'EduSafe Administration'
$lnk.Save()

# 7) Старт
Start-Service $svc
Start-Sleep -Seconds 2
if ($Enforce) {
    $pf = Join-Path $data 'policy.json'
    $json = Get-Content $pf -Raw -Encoding UTF8
    $json = $json -replace '"Enforce"\s*:\s*false', '"Enforce":true'
    [IO.File]::WriteAllText($pf, $json, (New-Object Text.UTF8Encoding($false)))
    Write-Host 'Блокирането е ВКЛЮЧЕНО.' -ForegroundColor Yellow
}
# 8) Онлайн управление и лиценз
$pf = Join-Path $data 'policy.json'
if ($ServerUrl -and $EnrollmentKey) {
    for ($i = 0; $i -lt 20 -and -not (Test-Path $pf); $i++) { Start-Sleep -Milliseconds 500 }
    $j = Get-Content $pf -Raw -Encoding UTF8 | ConvertFrom-Json
    $srv = [pscustomobject]@{ Enabled = $true; Url = $ServerUrl.TrimEnd('/'); EnrollmentKey = $EnrollmentKey.Trim().ToUpper(); Group = $Group; SyncIntervalSeconds = 300 }
    if ($j.PSObject.Properties['Server']) { $j.Server = $srv } else { $j | Add-Member -NotePropertyName Server -NotePropertyValue $srv }
    [IO.File]::WriteAllText($pf, ($j | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding($false)))
    Write-Host "Онлайн управление: $ServerUrl, група „$Group“" -ForegroundColor Green
}
if ($LicenseFile) {
    Copy-Item $LicenseFile (Join-Path $data 'license.lic') -Force
    Write-Host 'Лицензът е инсталиран.' -ForegroundColor Green
}

Start-Process (Join-Path $dest 'AppGuardAgent.exe')

Write-Host ''
Write-Host 'EduSafe е инсталиран.' -ForegroundColor Green
Write-Host "  Програма:  $dest"
Write-Host "  Данни:     $data"
Write-Host '  Панел:     Старт -> EduSafe Admin (при първо отваряне задайте парола)'
if (-not $Enforce) {
    Write-Host ''
    Write-Host 'Защитата е в режим НАБЛЮДЕНИЕ - нищо не се блокира.' -ForegroundColor Yellow
    Write-Host 'Работете нормално с компютъра, прегледайте "Събития" в панела, разрешете нужното'
    Write-Host 'и след това включете "Блокиране" от "Настройки".'
}
