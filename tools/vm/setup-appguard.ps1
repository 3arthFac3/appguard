# Изпълнява се автоматично при първото влизане на ITAdmin във виртуалната машина.
# Инсталира AppGuard в режим "само наблюдение" и задава профил "Персонал" на учителя.
$ErrorActionPreference = 'Continue'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$work = 'C:\AppGuardSetup'
New-Item -ItemType Directory -Force $work | Out-Null
Start-Transcript -Path (Join-Path $work 'setup.log') -Append | Out-Null

Copy-Item (Join-Path $src 'AppGuard\*') $work -Recurse -Force
Set-Location $work
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $work 'install.ps1')

# Учителят -> профил "Персонал"; ученикът остава в профила по подразбиране ("Ученици").
Start-Sleep -Seconds 3
$pf = 'C:\ProgramData\AppGuard\policy.json'
try {
    $sid = (New-Object Security.Principal.NTAccount("$env:COMPUTERNAME\Uchitel")).Translate([Security.Principal.SecurityIdentifier]).Value
    $j = Get-Content $pf -Raw -Encoding UTF8 | ConvertFrom-Json
    $j.Assignments = @([pscustomobject]@{ Sid = $sid; Account = "$env:COMPUTERNAME\Uchitel"; IsGroup = $false; ProfileId = 'staff' })
    [IO.File]::WriteAllText($pf, ($j | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding($false)))
    Write-Host 'Uchitel -> staff'
} catch { Write-Host "Профил за учителя: $_" }

# Пряк път към панела на работния плот на администратора
$sh = New-Object -ComObject WScript.Shell
$lnk = $sh.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'AppGuard Admin.lnk'))
$lnk.TargetPath = 'C:\Program Files\AppGuard\AppGuardAdmin.exe'
$lnk.Save()

Stop-Transcript | Out-Null
