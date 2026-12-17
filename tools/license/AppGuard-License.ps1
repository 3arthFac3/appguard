<#
  AppGuard – издаване на лицензи.  Работи само на компютъра, където е тайният ключ.

  Първоначално (еднократно) – създава двойката ключове:
      .\AppGuard-License.ps1 -Init
  Тайният ключ отива в %USERPROFILE%\AppGuard-keys\ (или -KeyDir). ПАЗЕТЕ ГО И НАПРАВЕТЕ РЕЗЕРВНО КОПИЕ.
  Публичният ключ се записва в кода (src\Core\LicensePublicKey.cs и server\app\license_public.xml) –
  след това компилирайте наново (build.ps1) и обновете конзолата.

  Издаване на лиценз:
      .\AppGuard-License.ps1 -Customer "СУ Христо Ботев" -MaxDevices 30 -Expires 2027-12-31
      .\AppGuard-License.ps1 -Customer "Фирма ООД" -MaxDevices 5            # безсрочен
      .\AppGuard-License.ps1 -Customer "СУ Васил Левски" -MaxDevices 30 -Server appguard.vision-grid.eu
  -Server обвързва лиценза с конзолата: важи само там и на компютрите, свързани с нея.
  Резултатът е файл .lic в папката licenses\ при тайния ключ и текст за поставяне в конзолата.

  Проверка на лиценз:
      .\AppGuard-License.ps1 -Show C:\path\license.lic
#>
[CmdletBinding(DefaultParameterSetName = 'Issue')]
param(
    [Parameter(ParameterSetName = 'Init', Mandatory)] [switch] $Init,
    [Parameter(ParameterSetName = 'Init')] [switch] $Force,
    [Parameter(ParameterSetName = 'Issue', Mandatory)] [string] $Customer,
    [Parameter(ParameterSetName = 'Issue')] [int] $MaxDevices = 0,
    [Parameter(ParameterSetName = 'Issue')] [string] $Expires = '',
    [Parameter(ParameterSetName = 'Issue')] [string] $Id = '',
    [Parameter(ParameterSetName = 'Issue')] [string] $Server = '',
    [Parameter(ParameterSetName = 'Show', Mandatory)] [string] $Show,
    [string] $KeyDir = (Join-Path $env:USERPROFILE 'AppGuard-keys')
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$privFile = Join-Path $KeyDir 'appguard-license-private.xml'
$pubFile = Join-Path $KeyDir 'appguard-license-public.xml'
$utf8 = New-Object System.Text.UTF8Encoding $false

function ConvertTo-B64Url([byte[]] $b) { [Convert]::ToBase64String($b).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
function ConvertFrom-B64Url([string] $s) {
    $s = $s.Replace('-', '+').Replace('_', '/'); switch ($s.Length % 4) { 2 { $s += '==' } 3 { $s += '=' } }
    [Convert]::FromBase64String($s)
}

function Write-PublicKeyToSource([string] $xml) {
    $cs = @"
// Създадено от tools\license\AppGuard-License.ps1 -Init. Не редактирайте ръчно.
// Публичен ключ за проверка на лицензите (тайният ключ е само у фирмата).
namespace AppGuard.Core
{
    public static class LicensePublicKey
    {
        public const string Xml = "$xml";
    }
}
"@
    [IO.File]::WriteAllText((Join-Path $root 'src\Core\LicensePublicKey.cs'), $cs, $utf8)
    [IO.File]::WriteAllText((Join-Path $root 'server\app\license_public.xml'), $xml, $utf8)
}

if ($Init) {
    if ((Test-Path $privFile) -and -not $Force) {
        Write-Host "Ключът вече съществува: $privFile" -ForegroundColor Yellow
        Write-Host "Публичният ключ се записва отново в кода (без да се създава нов)."
        Write-PublicKeyToSource ([IO.File]::ReadAllText($pubFile))
        return
    }
    New-Item -ItemType Directory -Force $KeyDir | Out-Null
    $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider 3072
    $rsa.PersistKeyInCsp = $false
    [IO.File]::WriteAllText($privFile, $rsa.ToXmlString($true), $utf8)
    [IO.File]::WriteAllText($pubFile, $rsa.ToXmlString($false), $utf8)
    # Тайният ключ - достъпен само за текущия потребител и администраторите
    icacls $KeyDir /inheritance:r /grant:r "${env:USERNAME}:(OI)(CI)F" "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F" | Out-Null
    Write-PublicKeyToSource $rsa.ToXmlString($false)
    Write-Host "Създадени са ключове в $KeyDir" -ForegroundColor Green
    Write-Host "ВАЖНО: направете резервно копие на $privFile на сигурно място (USB, сейф)." -ForegroundColor Yellow
    Write-Host "Без него не можете да издавате лицензи за вече инсталираните компютри."
    Write-Host "Следва: компилирайте клиента (build.ps1) и обновете конзолата."
    return
}

if ($Show) {
    $text = ([IO.File]::ReadAllText($Show) -replace '\s', '')
    $p = $text.Split('.')
    $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
    $rsa.PersistKeyInCsp = $false
    $rsa.FromXmlString([IO.File]::ReadAllText($pubFile))
    $ok = $rsa.VerifyData([Text.Encoding]::ASCII.GetBytes($p[0] + '.' + $p[1]), 'SHA256', (ConvertFrom-B64Url $p[2]))
    [Text.Encoding]::UTF8.GetString((ConvertFrom-B64Url $p[1])) | ConvertFrom-Json | Format-List
    if ($ok) { Write-Host 'Подписът е валиден.' -ForegroundColor Green } else { Write-Host 'НЕВАЛИДЕН подпис!' -ForegroundColor Red }
    return
}

# ---------------------------------------------------------------- издаване
if (-not (Test-Path $privFile)) { throw "Няма таен ключ в $KeyDir. Пуснете първо с -Init." }
if ($Expires) {
    $d = [datetime]::MinValue
    if (-not [datetime]::TryParseExact($Expires, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, 'None', [ref]$d)) {
        throw 'Датата трябва да е във вида 2027-12-31.'
    }
}
if ($MaxDevices -lt 0) { throw 'MaxDevices не може да е отрицателно.' }
$licDir = Join-Path $KeyDir 'licenses'
New-Item -ItemType Directory -Force $licDir | Out-Null
$ledger = Join-Path $KeyDir 'issued.csv'
if (-not $Id) {
    $year = (Get-Date).Year
    $n = 1
    # AGP = издаден с този инструмент (офлайн); конзолата издава AG-... - така номерата не се засичат
    if (Test-Path $ledger) { $n = @(Import-Csv $ledger | Where-Object { $_.Id -like "AGP-$year-*" }).Count + 1 }
    $Id = 'AGP-{0}-{1:D4}' -f $year, $n
}

$payload = [ordered]@{ Id = $Id; Customer = $Customer.Trim(); MaxDevices = $MaxDevices; Issued = (Get-Date -Format 'yyyy-MM-dd'); Expires = $Expires; Server = $Server.Trim().ToLower() }
$json = $payload | ConvertTo-Json -Compress
$body = 'AGL1.' + (ConvertTo-B64Url ([Text.Encoding]::UTF8.GetBytes($json)))
$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
$rsa.PersistKeyInCsp = $false
$rsa.FromXmlString([IO.File]::ReadAllText($privFile))
$sig = $rsa.SignData([Text.Encoding]::ASCII.GetBytes($body), 'SHA256')
$license = $body + '.' + (ConvertTo-B64Url $sig)

$safe = ($Customer -replace '[\\/:*?"<>|]', '_').Trim()
$out = Join-Path $licDir "$Id $safe.lic"
[IO.File]::WriteAllText($out, $license, $utf8)
[pscustomobject]@{ Id = $Id; Customer = $payload.Customer; MaxDevices = $MaxDevices; Issued = $payload.Issued; Expires = $Expires; File = $out } |
    Export-Csv $ledger -Append -NoTypeInformation -Encoding UTF8

Write-Host "Лиценз $Id за „$($payload.Customer)“ – компютри: $(if ($MaxDevices) { $MaxDevices } else { 'без ограничение' }), валиден до: $(if ($Expires) { $Expires } else { 'безсрочен' })" -ForegroundColor Green
Write-Host "Файл: $out"
Write-Host ''
Write-Host 'Текст за поставяне в конзолата (Клиенти -> Лиценз):'
Write-Host $license
