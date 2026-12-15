# Създава тестова виртуална машина във VMware Workstation с Windows 10 Pro,
# инсталирана напълно автоматично, с AppGuard (режим "само наблюдение").
#
#   powershell -ExecutionPolicy Bypass -File .\tools\create-test-vm.ps1 -IsoPath "C:\...\Win10_22H2_Bulgarian_x64v1.iso"
#
# Параметри:
#   -IsoPath   : инсталационният образ на Windows 10 от microsoft.com
#   -Language  : bg-BG / en-US / en-GB (по подразбиране се познава от името на ISO файла)
#   -VmDir     : къде да е машината (по подразбиране Документи\Virtual Machines\AppGuard-Win10)
#   -MemoryMB  : RAM за машината (по подразбиране 3072)
#   -NoStart   : само създава, без да стартира
param(
    [string]$IsoPath,
    [string]$Language,
    [string]$VmDir = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Virtual Machines\AppGuard-Win10'),
    [int]$MemoryMB = 3072,
    [int]$DiskGB = 60,
    [switch]$NoStart
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$vmwDir = 'C:\Program Files (x86)\VMware\VMware Workstation'
$vmrun = Join-Path $vmwDir 'vmrun.exe'
$vdisk = Join-Path $vmwDir 'vmware-vdiskmanager.exe'
if (-not (Test-Path $vmrun)) { throw 'Не е намерен VMware Workstation.' }
if ($IsoPath -and -not (Test-Path $IsoPath)) { throw "Не е намерен ISO файлът: $IsoPath" }

# --- Език на инсталацията (трябва да съвпада с езика на ISO образа)
if (-not $Language -and $IsoPath) {
    # Четем езика от sources\lang.ini в самия образ
    try {
        $img = Mount-DiskImage -ImagePath (Resolve-Path $IsoPath).Path -PassThru
        $letter = ($img | Get-Volume).DriveLetter
        $ini = Get-Content "${letter}:\sources\lang.ini" -ErrorAction Stop
        $i = [array]::IndexOf($ini, ($ini | Where-Object { $_ -match 'Available UI Languages' } | Select-Object -First 1))
        if ($i -ge 0 -and $ini[$i + 1] -match '^\s*([a-z]{2}-[A-Z]{2})') { $Language = $Matches[1] }
    } catch { }
    finally { if ($img) { Dismount-DiskImage -ImagePath (Resolve-Path $IsoPath).Path | Out-Null } }
}
if (-not $Language) {
    $n = if ($IsoPath) { [IO.Path]::GetFileName($IsoPath) } else { '' }
    if ($n -match 'Bulgarian') { $Language = 'bg-BG' }
    elseif ($n -match 'EnglishInternational') { $Language = 'en-GB' }
    else { $Language = 'en-US' }
}
Write-Host "Език на Windows: $Language"

# --- AppGuard трябва да е компилиран
$build = Join-Path $root 'build'
if (-not (Test-Path (Join-Path $build 'AppGuardService.exe'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
}

if (Test-Path (Join-Path $VmDir '*.vmx')) { throw "В $VmDir вече има виртуална машина. Изтрийте я или изберете друга папка с -VmDir." }
New-Item -ItemType Directory -Force $VmDir | Out-Null

# --- Тестови пароли (записват се в ПАРОЛИ.txt до машината)
function New-TestPassword([string]$prefix) {
    $rng = New-Object Security.Cryptography.RNGCryptoServiceProvider
    $b = New-Object byte[] 4; $rng.GetBytes($b)
    return $prefix + '-' + ([BitConverter]::ToUInt32($b, 0) % 9000 + 1000)
}
$pwAdmin = New-TestPassword 'Admin'
$pwStudent = New-TestPassword 'Uchenik'
$pwTeacher = New-TestPassword 'Uchitel'

function X([string]$s) { [Security.SecurityElement]::Escape($s) }

# Общ ключ на Microsoft за ИЗБОР на издание Pro при инсталация (не активира Windows).
$genericProKey = 'VK7JG-NPHTM-C97JM-9MPGT-3V66T'

$unattend = @"
<?xml version="1.0" encoding="utf-8"?>
<unattend xmlns="urn:schemas-microsoft-com:unattend" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State">
  <settings pass="windowsPE">
    <component name="Microsoft-Windows-International-Core-WinPE" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <SetupUILanguage><UILanguage>$Language</UILanguage></SetupUILanguage>
      <InputLocale>0402:00040402;0409:00000409</InputLocale>
      <SystemLocale>bg-BG</SystemLocale>
      <UILanguage>$Language</UILanguage>
      <UserLocale>bg-BG</UserLocale>
    </component>
    <component name="Microsoft-Windows-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <DiskConfiguration>
        <Disk wcm:action="add">
          <DiskID>0</DiskID>
          <WillWipeDisk>true</WillWipeDisk>
          <CreatePartitions>
            <CreatePartition wcm:action="add"><Order>1</Order><Type>Primary</Type><Size>500</Size></CreatePartition>
            <CreatePartition wcm:action="add"><Order>2</Order><Type>Primary</Type><Extend>true</Extend></CreatePartition>
          </CreatePartitions>
          <ModifyPartitions>
            <ModifyPartition wcm:action="add"><Order>1</Order><PartitionID>1</PartitionID><Format>NTFS</Format><Label>System</Label><Active>true</Active></ModifyPartition>
            <ModifyPartition wcm:action="add"><Order>2</Order><PartitionID>2</PartitionID><Format>NTFS</Format><Label>Windows</Label><Letter>C</Letter></ModifyPartition>
          </ModifyPartitions>
        </Disk>
      </DiskConfiguration>
      <ImageInstall>
        <OSImage>
          <InstallTo><DiskID>0</DiskID><PartitionID>2</PartitionID></InstallTo>
        </OSImage>
      </ImageInstall>
      <UserData>
        <ProductKey><Key>$genericProKey</Key><WillShowUI>OnError</WillShowUI></ProductKey>
        <AcceptEula>true</AcceptEula>
      </UserData>
    </component>
  </settings>
  <settings pass="specialize">
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <ComputerName>AG-TEST-PC</ComputerName>
      <TimeZone>FLE Standard Time</TimeZone>
    </component>
    <component name="Microsoft-Windows-Deployment" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <RunSynchronous>
        <RunSynchronousCommand wcm:action="add">
          <Order>1</Order>
          <Path>cmd /c for %d in (D E F G H I J) do @if exist %d:\create-users.ps1 powershell -NoProfile -ExecutionPolicy Bypass -File %d:\create-users.ps1</Path>
          <Description>Create test accounts</Description>
        </RunSynchronousCommand>
      </RunSynchronous>
    </component>
  </settings>
  <settings pass="oobeSystem">
    <component name="Microsoft-Windows-International-Core" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <InputLocale>0402:00040402;0409:00000409</InputLocale>
      <SystemLocale>bg-BG</SystemLocale>
      <UILanguage>$Language</UILanguage>
      <UserLocale>bg-BG</UserLocale>
    </component>
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <OOBE>
        <HideEULAPage>true</HideEULAPage>
        <HideOEMRegistrationScreen>true</HideOEMRegistrationScreen>
        <HideOnlineAccountScreens>true</HideOnlineAccountScreens>
        <HideLocalAccountScreen>true</HideLocalAccountScreen>
        <HideWirelessSetupInOOBE>true</HideWirelessSetupInOOBE>
        <NetworkLocation>Work</NetworkLocation>
        <ProtectYourPC>3</ProtectYourPC>
      </OOBE>
      <AutoLogon>
        <Enabled>true</Enabled><LogonCount>1</LogonCount><Username>ITAdmin</Username>
        <Password><Value>$(X $pwAdmin)</Value><PlainText>true</PlainText></Password>
      </AutoLogon>
      <FirstLogonCommands>
        <SynchronousCommand wcm:action="add">
          <Order>1</Order>
          <CommandLine>cmd /c for %d in (D E F G H I J) do @if exist %d:\setup-appguard.ps1 powershell -NoProfile -ExecutionPolicy Bypass -File %d:\setup-appguard.ps1</CommandLine>
          <Description>Install AppGuard</Description>
        </SynchronousCommand>
      </FirstLogonCommands>
    </component>
  </settings>
</unattend>
"@

# --- Втори CD образ: autounattend.xml + AppGuard + скрипт за инсталиране
$stage = Join-Path $env:TEMP ('appguard-vm-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force (Join-Path $stage 'AppGuard') | Out-Null
[IO.File]::WriteAllText((Join-Path $stage 'autounattend.xml'), $unattend, (New-Object Text.UTF8Encoding($false)))
Copy-Item (Join-Path $root 'tools\vm\setup-appguard.ps1') $stage
# Акаунтите се създават по SID на групите, защото имената им зависят от езика на Windows.
$createUsers = @"
`$ErrorActionPreference = 'Continue'
Start-Transcript -Path C:\Windows\Temp\appguard-create-users.log | Out-Null
`$adm = (New-Object Security.Principal.SecurityIdentifier 'S-1-5-32-544').Translate([Security.Principal.NTAccount]).Value.Split('\')[-1]
`$usr = (New-Object Security.Principal.SecurityIdentifier 'S-1-5-32-545').Translate([Security.Principal.NTAccount]).Value.Split('\')[-1]
net accounts /maxpwage:unlimited
net user ITAdmin '$pwAdmin' /add /fullname:"IT Admin" /expires:never
net localgroup "`$adm" ITAdmin /add
net user Uchenik '$pwStudent' /add /fullname:"Ученик" /expires:never
net localgroup "`$usr" Uchenik /add
net user Uchitel '$pwTeacher' /add /fullname:"Учител" /expires:never
net localgroup "`$usr" Uchitel /add
Stop-Transcript | Out-Null
"@
[IO.File]::WriteAllText((Join-Path $stage 'create-users.ps1'), $createUsers, (New-Object Text.UTF8Encoding($true)))
Get-ChildItem $build -File | Copy-Item -Destination (Join-Path $stage 'AppGuard')

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class AgIsoWriter {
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
$fsi.FileSystemsToCreate = 7   # ISO9660 + Joliet + UDF
$fsi.VolumeName = 'APPGUARD'
$fsi.Root.AddTree($stage, $false)
$setupIso = Join-Path $VmDir 'appguard-setup.iso'
[AgIsoWriter]::Save($fsi.CreateResultImage().ImageStream, $setupIso)
Remove-Item $stage -Recurse -Force
Write-Host "OK  $setupIso"

# --- Виртуален диск (расте според нуждата)
$vmdk = Join-Path $VmDir 'AppGuard-Win10.vmdk'
& $vdisk -c -s "${DiskGB}GB" -a ide -t 0 $vmdk | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Неуспешно създаване на виртуален диск.' }
Write-Host "OK  $vmdk"

# --- Конфигурация на машината
$isoLine = if ($IsoPath) { (Resolve-Path $IsoPath).Path } else { '' }
$vmx = @"
.encoding = "UTF-8"
config.version = "8"
virtualHW.version = "20"
displayName = "AppGuard Test - Windows 10"
guestOS = "windows9-64"
firmware = "bios"
memsize = "$MemoryMB"
numvcpus = "2"
cpuid.coresPerSocket = "2"
sata0.present = "TRUE"
sata0:0.present = "TRUE"
sata0:0.fileName = "AppGuard-Win10.vmdk"
sata0:1.present = "TRUE"
sata0:1.deviceType = "cdrom-image"
sata0:1.fileName = "$isoLine"
sata0:1.startConnected = "TRUE"
sata0:2.present = "TRUE"
sata0:2.deviceType = "cdrom-image"
sata0:2.fileName = "appguard-setup.iso"
sata0:2.startConnected = "TRUE"
ethernet0.present = "TRUE"
ethernet0.connectionType = "nat"
ethernet0.virtualDev = "e1000e"
ethernet0.addressType = "generated"
usb.present = "TRUE"
ehci.present = "TRUE"
usb_xhci.present = "TRUE"
sound.present = "FALSE"
floppy0.present = "FALSE"
svga.graphicsMemoryKB = "262144"
mks.enable3d = "FALSE"
tools.syncTime = "TRUE"
bios.bootOrder = "hdd,cdrom"
"@
$vmxPath = Join-Path $VmDir 'AppGuard-Win10.vmx'
[IO.File]::WriteAllText($vmxPath, $vmx, (New-Object Text.UTF8Encoding($false)))
Write-Host "OK  $vmxPath"

$pwFile = Join-Path $VmDir 'ПАРОЛИ.txt'
@"
Тестова виртуална машина AppGuard - акаунти
============================================
ITAdmin  (администратор, без ограничения) : $pwAdmin
Uchenik  (ученик - профил "Ученици")      : $pwStudent
Uchitel  (учител - профил "Персонал")     : $pwTeacher

Паролата за панела AppGuard Admin се задава при първото му отваряне.
"@ | Set-Content -Path $pwFile -Encoding UTF8
Write-Host "Паролите са записани в: $pwFile" -ForegroundColor Yellow

if ($IsoPath -and -not $NoStart) {
    & $vmrun -T ws start $vmxPath gui
    Write-Host 'Машината стартира. Инсталацията на Windows е автоматична (около 20-40 минути).' -ForegroundColor Green
} elseif (-not $IsoPath) {
    Write-Host 'Не е зададен ISO образ - машината е създадена, но не е стартирана.' -ForegroundColor Yellow
}
