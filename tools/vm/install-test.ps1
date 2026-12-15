# Пуска се във виртуалната машина (от диска APPGUARD) с администраторски права.
# 1) създава тестовите акаунти Uchenik (ученик) и Uchitel (учител);
# 2) инсталира AppGuard в режим "само наблюдение" и дава на учителя профил "Персонал".
$ErrorActionPreference = 'Continue'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$cfg = Get-Content (Join-Path $src 'accounts.json') -Raw -Encoding UTF8 | ConvertFrom-Json

# Имената на групите зависят от езика на Windows - търсим ги по SID.
$usr = (New-Object Security.Principal.SecurityIdentifier 'S-1-5-32-545').Translate([Security.Principal.NTAccount]).Value.Split('\')[-1]
net accounts /maxpwage:unlimited | Out-Null
foreach ($a in @(@{ n = 'Uchenik'; f = 'Ученик'; p = $cfg.Student }, @{ n = 'Uchitel'; f = 'Учител'; p = $cfg.Teacher })) {
    net user $a.n *> $null
    if ($LASTEXITCODE -ne 0) {
        net user $a.n $a.p /add /fullname:"$($a.f)" /expires:never | Out-Null
        net localgroup "$usr" $a.n /add | Out-Null
        Write-Host "Създаден акаунт $($a.n)" -ForegroundColor Green
    } else { Write-Host "Акаунтът $($a.n) вече съществува" }
}

# Сертификатът на тестовата конзола (самоподписан) - за да има доверие в HTTPS връзката
$cer = Join-Path $src 'console.cer'
if (Test-Path $cer) {
    Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
    Write-Host 'Сертификатът на конзолата е добавен.' -ForegroundColor Green
}

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $src 'setup-appguard.ps1')

# Свързване с конзолата
$srvFile = Join-Path $src 'server.json'
if (Test-Path $srvFile) {
    $srv = Get-Content $srvFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $pf = 'C:\ProgramData\AppGuard\policy.json'
    Start-Sleep -Seconds 2
    $j = Get-Content $pf -Raw -Encoding UTF8 | ConvertFrom-Json
    $s = [pscustomobject]@{ Enabled = $true; Url = $srv.Url; EnrollmentKey = $srv.EnrollmentKey; SyncIntervalSeconds = 300; Group = $srv.Group }
    $j | Add-Member -NotePropertyName Server -NotePropertyValue $s -Force
    [IO.File]::WriteAllText($pf, ($j | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding($false)))
    Write-Host "Свързан с конзолата $($srv.Url) (група $($srv.Group))" -ForegroundColor Green
}
Write-Host ''
Write-Host 'Готово. Излезте и влезте като Uchenik, за да тествате.' -ForegroundColor Green
Read-Host 'Натиснете Enter за затваряне'
