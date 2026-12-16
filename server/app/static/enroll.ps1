# AppGuard – инсталиране от сървъра (bootstrap).
# НЕ се пуска ръчно – конзолата генерира готовия ред: Клиенти → Инсталиране → „От сървъра (един ред)".
# Сваля програмата от конзолата, проверява целостта ѝ и извиква install.ps1.
#
# Изисквания за сигурност:
#   • Конзолата трябва да е с ВАЛИДЕН TLS сертификат (не самоподписан) – иначе сваляното е незащитено.
#   • Свалянето е позволено само с валиден ключ за регистрация на училището.
#   • Хешът на архива се сверява преди инсталиране.
param(
    [Parameter(Mandatory = $true)][string]$ServerUrl,
    [Parameter(Mandatory = $true)][string]$Key,
    [string]$Group = '',
    [switch]$Enforce   # включва блокирането веднага; без него – режим „само наблюдение"
)
$ErrorActionPreference = 'Stop'

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Стартирайте PowerShell като администратор.' -ForegroundColor Red; exit 1
}

$ServerUrl = $ServerUrl.TrimEnd('/')
$Key = $Key.Trim().ToUpper()
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch { }

$tmp = Join-Path $env:TEMP ('appguard-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $tmp | Out-Null
try {
    $headers = @{ 'X-Enroll-Key' = $Key }
    Write-Host 'Сваляне на AppGuard от сървъра…'
    $want = (Invoke-RestMethod -Headers $headers -Uri "$ServerUrl/download/appguard.sha256").Trim().ToLower()
    $zip = Join-Path $tmp 'appguard.zip'
    Invoke-WebRequest -Headers $headers -Uri "$ServerUrl/download/appguard.zip" -OutFile $zip -UseBasicParsing

    $got = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
    if ($got -ne $want) { throw 'Проверката за цялост не мина (хешът не съвпада). Инсталацията е спряна.' }

    Expand-Archive -Path $zip -DestinationPath $tmp -Force
    $installer = Join-Path $tmp 'install.ps1'
    if (-not (Test-Path $installer)) { throw 'Архивът не съдържа install.ps1.' }

    $a = @{ ServerUrl = $ServerUrl; EnrollmentKey = $Key; Group = $Group }
    if ($Enforce) { & $installer @a -Enforce } else { & $installer @a }
}
finally {
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
