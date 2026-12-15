# Прави диск (ISO) с AppGuard за ръчно инсталирана виртуална машина.
# Сложете ISO-то в CD устройството на виртуалната машина и пуснете ИНСТАЛИРАЙ.cmd от диска.
#   powershell -ExecutionPolicy Bypass -File .\tools\make-test-iso.ps1 -OutDir "$env:USERPROFILE\Downloads"
# По желание - свързване с конзола:  -ServerUrl https://10.0.2.2:8443 -EnrollmentKey XXXX -CertFile cert.pem -Group "Кабинет 1"
param([string]$OutDir = (Join-Path $env:USERPROFILE 'Downloads'),
      [string]$ServerUrl, [string]$EnrollmentKey, [string]$CertFile, [string]$Group = 'Кабинет 1',
      [switch]$UpdateOnly)  # само нова версия на програмата (UPDATE.cmd), без акаунти и пароли
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'build'
if (-not (Test-Path (Join-Path $build 'AppGuardService.exe'))) { throw 'Първо изпълнете build.ps1' }

function New-TestPassword([string]$prefix) {
    $chars = 'abcdefghjkmnpqrstuvwxyz23456789'.ToCharArray()
    $rnd = New-Object Security.Cryptography.RNGCryptoServiceProvider
    $b = New-Object byte[] 6; $rnd.GetBytes($b)
    return $prefix + '-' + (-join ($b | ForEach-Object { $chars[$_ % $chars.Length] }))
}
if (-not $UpdateOnly) {
$pwStudent = New-TestPassword 'Uchenik'
$pwTeacher = New-TestPassword 'Uchitel'
}

$stage = Join-Path $env:TEMP ('appguard-iso-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force (Join-Path $stage 'AppGuard') | Out-Null
Get-ChildItem $build -File | Copy-Item -Destination (Join-Path $stage 'AppGuard')
if ($UpdateOnly) {
    Copy-Item (Join-Path $root 'tools\vm\update.ps1') $stage
    $u = "@echo off`r`npowershell -NoProfile -Command `"Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -NoExit -File \`"%~dp0update.ps1\`"'`"`r`n"
    [IO.File]::WriteAllText((Join-Path $stage 'UPDATE.cmd'), $u, [Text.Encoding]::ASCII)
} else {
Copy-Item (Join-Path $root 'tools\vm\setup-appguard.ps1'), (Join-Path $root 'tools\vm\install-test.ps1') $stage
@{ Student = $pwStudent; Teacher = $pwTeacher } | ConvertTo-Json |
    ForEach-Object { [IO.File]::WriteAllText((Join-Path $stage 'accounts.json'), $_, (New-Object Text.UTF8Encoding($false))) }
if ($ServerUrl) {
    @{ Url = $ServerUrl; EnrollmentKey = $EnrollmentKey; Group = $Group } | ConvertTo-Json |
        ForEach-Object { [IO.File]::WriteAllText((Join-Path $stage 'server.json'), $_, (New-Object Text.UTF8Encoding($false))) }
}
if ($CertFile) { Copy-Item $CertFile (Join-Path $stage 'console.cer') }
}
if (-not $UpdateOnly) {
$cmd = "@echo off`r`npowershell -NoProfile -Command `"Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \`"%~dp0install-test.ps1\`"'`"`r`n"
[IO.File]::WriteAllText((Join-Path $stage 'INSTALL.cmd'), $cmd, [Text.Encoding]::ASCII)
}

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class AgIsoWriter2 {
    public static void Save(object stream, string path) {
        IStream s = (IStream)stream;
        byte[] buf = new byte[1 << 16];
        IntPtr read = Marshal.AllocHGlobal(4);
        try {
            using (System.IO.FileStream fs = System.IO.File.Create(path)) {
                while (true) {
                    s.Read(buf, buf.Length, read);
                    int n = Marshal.ReadInt32(read);
                    if (n <= 0) break;
                    fs.Write(buf, 0, n);
                }
            }
        } finally { Marshal.FreeHGlobal(read); }
    }
}
'@
$fsi = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$fsi.FileSystemsToCreate = 7
$fsi.VolumeName = 'APPGUARD'
$fsi.Root.AddTree($stage, $false)
$iso = Join-Path $OutDir ($(if ($UpdateOnly) { 'AppGuard-update.iso' } else { 'AppGuard-test.iso' }))
[AgIsoWriter2]::Save($fsi.CreateResultImage().ImageStream, $iso)
Remove-Item $stage -Recurse -Force

if ($UpdateOnly) { Write-Host "OK  $iso"; return }
$pwFile = Join-Path $OutDir 'AppGuard-test-ПАРОЛИ.txt'
[IO.File]::WriteAllText($pwFile, "Тестови акаунти във виртуалната машина`r`nUchenik (ученик): $pwStudent`r`nUchitel (учител): $pwTeacher`r`n", (New-Object Text.UTF8Encoding($true)))
Write-Host "OK  $iso"
Write-Host "Пароли: $pwFile"
