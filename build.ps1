# Компилира AppGuard с вградения в Windows компилатор за C# (.NET Framework 4.8).
# Не изисква Visual Studio или допълнителни инсталации.
# Използване:  powershell -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc  = Join-Path $fw 'csc.exe'
$wpf  = Join-Path $fw 'WPF'
$out  = Join-Path $root 'build'
if (-not (Test-Path $csc)) { throw "Не е намерен $csc (.NET Framework 4.8)" }
New-Item -ItemType Directory -Force $out | Out-Null

function Invoke-Csc([string]$target, [string]$outFile, [string]$srcDir, [string[]]$refs, [string[]]$extra) {
    $sources = Get-ChildItem (Join-Path $root $srcDir) -Filter *.cs | ForEach-Object { $_.FullName }
    $cargs = @('/nologo', '/codepage:65001', '/optimize+', '/warn:4', '/nowarn:649', "/target:$target", "/out:$(Join-Path $out $outFile)")
    foreach ($r in $refs) { $cargs += "/reference:$r" }
    if ($extra) { $cargs += $extra }
    $cargs += $sources
    & $csc @cargs
    if ($LASTEXITCODE -ne 0) { throw "Грешка при компилиране на $outFile" }
    Write-Host "OK  $outFile" -ForegroundColor Green
}

$core = Join-Path $out 'AppGuard.Core.dll'
$icon = Join-Path $root 'assets\appguard.ico'
$iconArg = @(); $resArg = @()
if (Test-Path $icon) { $iconArg = @("/win32icon:$icon"); $resArg = @("/resource:$icon,EduSafe.ico") }

Invoke-Csc 'library' 'AppGuard.Core.dll' 'src\Core' @('System.Runtime.Serialization.dll') @()
Invoke-Csc 'exe' 'AppGuardService.exe' 'src\Service' @($core, 'System.ServiceProcess.dll', 'System.Management.dll', 'System.Runtime.Serialization.dll', 'System.Core.dll') $iconArg
$wpf = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'WPF'
Invoke-Csc 'winexe' 'AppGuardAgent.exe' 'src\Agent' @($core, 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Runtime.Serialization.dll', 'System.Core.dll', "$wpf\UIAutomationClient.dll", "$wpf\UIAutomationTypes.dll") ($iconArg + $resArg)
Invoke-Csc 'winexe' 'AppGuardAdmin.exe' 'src\Admin' @($core, 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Runtime.Serialization.dll', 'System.ServiceProcess.dll', 'System.Management.dll', 'System.Core.dll') (@("/win32manifest:$(Join-Path $root 'src\Admin\app.manifest')") + $iconArg + $resArg)

Copy-Item (Join-Path $root 'install.ps1'), (Join-Path $root 'uninstall.ps1') $out -Force
Write-Host "`nГотово: $out" -ForegroundColor Cyan
