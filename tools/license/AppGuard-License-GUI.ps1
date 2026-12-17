<#
  AppGuard – издаване на лиценз с един бутон (прозорец).

  Работи само на компютъра с тайния ключ (%USERPROFILE%\AppGuard-keys). Ключът НЕ напуска компютъра:
  лицензът се подписва тук и в конзолата се изпраща само готовият подписан текст – точно както при
  ръчното «Постави лиценз". Пази се и копие .lic + запис в issued.csv (същият формат като AppGuard-License.ps1).

  Стартиране:  powershell -ExecutionPolicy Bypass -File .\AppGuard-License-GUI.ps1
  Пряк път на работния плот:  .\AppGuard-License-GUI.ps1 -CreateShortcut
#>
param(
    [string] $KeyDir = (Join-Path $env:USERPROFILE 'AppGuard-keys'),
    [switch] $CreateShortcut
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding $false

if ($CreateShortcut) {
    $lnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'AppGuard - Лицензи.lnk'
    $sh = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
    $sh.TargetPath = "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe"
    $sh.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$PSCommandPath`""
    $sh.WorkingDirectory = $PSScriptRoot
    $sh.IconLocation = "$env:WINDIR\System32\shell32.dll,47"
    $sh.Save()
    Write-Host "Създаден е пряк път: $lnk" -ForegroundColor Green
    return
}

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$privFile = Join-Path $KeyDir 'appguard-license-private.xml'
$settingsFile = Join-Path $KeyDir 'gui-settings.json'
if (-not (Test-Path $privFile)) {
    [Windows.Forms.MessageBox]::Show("Няма таен ключ в $KeyDir.`nЛицензи се издават само от компютъра с ключа.", 'AppGuard', 'OK', 'Error') | Out-Null
    return
}

# ------------------------------------------------------------------ помощни
function ConvertTo-B64Url([byte[]] $b) { [Convert]::ToBase64String($b).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

function Invoke-Api([string] $method, [string] $path, $body) {
    # WebClient с изрично UTF-8 - Invoke-RestMethod в PowerShell 5.1 чупи кирилицата в отговорите
    $wc = New-Object System.Net.WebClient
    $wc.Encoding = [Text.Encoding]::UTF8
    $wc.Headers['Content-Type'] = 'application/json; charset=utf-8'
    if ($script:token) { $wc.Headers['Authorization'] = "Bearer $script:token" }
    $url = $script:server.TrimEnd('/') + $path
    try {
        if ($method -eq 'GET') { $raw = $wc.DownloadString($url) }
        else { $raw = $wc.UploadString($url, $method, ($body | ConvertTo-Json -Compress -Depth 5)) }
    } catch [System.Net.WebException] {
        $msg = $_.Exception.Message
        if ($_.Exception.Response) {
            $sr = New-Object IO.StreamReader($_.Exception.Response.GetResponseStream(), [Text.Encoding]::UTF8)
            $txt = $sr.ReadToEnd()
            try { $d = ($txt | ConvertFrom-Json).detail; $msg = $(if ($d -is [string]) { $d } else { $d | ConvertTo-Json -Compress -Depth 4 }) } catch { $msg = $txt }
        }
        throw $msg
    }
    # ConvertFrom-Json в 5.1 връща масива като един обект - разпъваме го
    if ($raw) { $raw | ConvertFrom-Json | ForEach-Object { $_ } }
}

function New-License([string] $customer, [int] $maxDevices, [string] $expires, [string] $serverHost) {
    $licDir = Join-Path $KeyDir 'licenses'
    New-Item -ItemType Directory -Force $licDir | Out-Null
    $ledger = Join-Path $KeyDir 'issued.csv'
    $year = (Get-Date).Year
    $n = 1
    if (Test-Path $ledger) { $n = @(Import-Csv $ledger | Where-Object { $_.Id -like "AGP-$year-*" }).Count + 1 }
    $id = 'AGP-{0}-{1:D4}' -f $year, $n
    $payload = [ordered]@{ Id = $id; Customer = $customer.Trim(); MaxDevices = $maxDevices; Issued = (Get-Date -Format 'yyyy-MM-dd'); Expires = $expires; Server = $serverHost.ToLower() }
    $body = 'AGL1.' + (ConvertTo-B64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
    $rsa.PersistKeyInCsp = $false
    try {
        $rsa.FromXmlString([IO.File]::ReadAllText($privFile))
        $license = $body + '.' + (ConvertTo-B64Url $rsa.SignData([Text.Encoding]::ASCII.GetBytes($body), 'SHA256'))
    } finally { $rsa.Dispose() }
    $safe = ($customer -replace '[\\/:*?"<>|]', '_').Trim()
    $file = Join-Path $licDir "$id $safe.lic"
    [IO.File]::WriteAllText($file, $license, $utf8)
    [pscustomobject]@{ Id = $id; Customer = $payload.Customer; MaxDevices = $maxDevices; Issued = $payload.Issued; Expires = $expires; File = $file } |
        Export-Csv $ledger -Append -NoTypeInformation -Encoding UTF8
    [pscustomobject]@{ Id = $id; Text = $license; File = $file }
}

# ------------------------------------------------------------------ прозорец
$settings = @{ server = 'https://appguard.vision-grid.eu'; user = '' }
if (Test-Path $settingsFile) { try { $s = Get-Content $settingsFile -Raw | ConvertFrom-Json; $settings.server = $s.server; $settings.user = $s.user } catch {} }

$font = New-Object Drawing.Font('Segoe UI', 10)
$form = New-Object Windows.Forms.Form -Property @{
    Text = 'AppGuard – Лицензи'; ClientSize = New-Object Drawing.Size(480, 560); StartPosition = 'CenterScreen'
    FormBorderStyle = 'FixedDialog'; MaximizeBox = $false; Font = $font; BackColor = [Drawing.Color]::White
}
$y = 16
function Add-Label([string] $text, [int] $top, [bool] $bold = $false) {
    $l = New-Object Windows.Forms.Label -Property @{ Text = $text; Left = 20; Top = $top; Width = 440; Height = 22 }
    if ($bold) { $l.Font = New-Object Drawing.Font('Segoe UI', 11, [Drawing.FontStyle]::Bold) }
    $form.Controls.Add($l); $l
}
function Add-Box([int] $top, [string] $value = '', [bool] $password = $false) {
    $b = New-Object Windows.Forms.TextBox -Property @{ Left = 20; Top = $top; Width = 440; Text = $value; UseSystemPasswordChar = $password }
    $form.Controls.Add($b); $b
}

Add-Label '1. Вход в конзолата' $y $true | Out-Null; $y += 28
Add-Label 'Адрес' $y | Out-Null; $y += 22
$tbServer = Add-Box $y $settings.server; $y += 32
Add-Label 'Потребител' $y | Out-Null
$lblPw = Add-Label 'Парола' $y; $lblPw.Left = 245; $lblPw.Width = 215; $y += 22
$tbUser = Add-Box $y $settings.user; $tbUser.Width = 215
$tbPass = Add-Box $y '' $true; $tbPass.Left = 245; $tbPass.Width = 215; $y += 34
$btnLogin = New-Object Windows.Forms.Button -Property @{ Text = 'Влез и зареди училищата'; Left = 20; Top = $y; Width = 440; Height = 32 }
$form.Controls.Add($btnLogin); $y += 48

Add-Label '2. Лиценз' $y $true | Out-Null; $y += 28
Add-Label 'Училище' $y | Out-Null; $y += 22
$cbSchool = New-Object Windows.Forms.ComboBox -Property @{ Left = 20; Top = $y; Width = 440; DropDownStyle = 'DropDownList'; Enabled = $false }
$form.Controls.Add($cbSchool); $y += 32
$lblCur = Add-Label '' $y; $lblCur.ForeColor = [Drawing.Color]::DimGray; $y += 28
Add-Label 'Брой компютри (0 = без ограничение)' $y | Out-Null; $y += 22
$nuMax = New-Object Windows.Forms.NumericUpDown -Property @{ Left = 20; Top = $y; Width = 120; Minimum = 0; Maximum = 100000; Value = 30 }
$form.Controls.Add($nuMax); $y += 36
$chkNoExp = New-Object Windows.Forms.CheckBox -Property @{ Text = 'Безсрочен'; Left = 20; Top = $y; Width = 120 }
$dtExp = New-Object Windows.Forms.DateTimePicker -Property @{ Left = 150; Top = $y - 2; Width = 180; Format = 'Custom'; CustomFormat = 'dd.MM.yyyy'
    MinDate = (Get-Date).Date.AddDays(1); Value = (Get-Date -Month 8 -Day 31).AddYears($(if ((Get-Date).Month -gt 8) { 1 } else { 0 })) }
$chkNoExp.Add_CheckedChanged({ $dtExp.Enabled = -not $chkNoExp.Checked })
$form.Controls.AddRange(@($chkNoExp, $dtExp)); $y += 40

$btnIssue = New-Object Windows.Forms.Button -Property @{ Text = 'Издай и инсталирай в училището'; Left = 20; Top = $y; Width = 440; Height = 40; Enabled = $false
    BackColor = [Drawing.Color]::FromArgb(47, 107, 237); ForeColor = [Drawing.Color]::White; FlatStyle = 'Flat' }
$btnIssue.Font = New-Object Drawing.Font('Segoe UI', 10.5, [Drawing.FontStyle]::Bold)
$btnIssue.Add_EnabledChanged({ $btnIssue.BackColor = $(if ($btnIssue.Enabled) { [Drawing.Color]::FromArgb(47, 107, 237) } else { [Drawing.Color]::Gainsboro }) })
$btnIssue.BackColor = [Drawing.Color]::Gainsboro
$form.Controls.Add($btnIssue); $y += 52
$status = New-Object Windows.Forms.TextBox -Property @{ Left = 20; Top = $y; Width = 440; Height = 70; Multiline = $true; ReadOnly = $true; BorderStyle = 'None'; BackColor = [Drawing.Color]::White }
$form.Controls.Add($status)
$form.AcceptButton = $btnLogin

function Set-Status([string] $text, [bool] $err = $false) {
    $status.Text = $text
    $status.ForeColor = $(if ($err) { [Drawing.Color]::Firebrick } else { [Drawing.Color]::DarkGreen })
}

$script:schools = @()
function Show-Current {
    $c = $script:schools | Where-Object { $_.id -eq $cbSchool.SelectedItem.Id } | Select-Object -First 1
    if (-not $c) { $lblCur.Text = ''; return }
    $l = $c.license
    $cur = if ($l -and $l.valid) { "Сега: $($l.Id), $(if ($l.MaxDevices) { "$($l.MaxDevices) компютъра" } else { 'без ограничение' }), до $(if ($l.Expires) { $l.Expires } else { 'безсрочен' })" } else { 'Сега: няма лиценз (пробен период)' }
    $lblCur.Text = "$cur · компютри: $($c.device_count)"
    if ($nuMax.Value -lt $c.device_count) { $nuMax.Value = $c.device_count }
}
$cbSchool.Add_SelectedIndexChanged({ Show-Current })

$btnLogin.Add_Click({
    $script:server = $tbServer.Text.Trim(); $script:token = $null
    try {
        $form.Cursor = 'WaitCursor'
        $r = Invoke-Api 'POST' '/api/admin/login' @{ username = $tbUser.Text.Trim(); password = $tbPass.Text }
        $script:token = $r.token
        $tbPass.Text = ''
        $script:schools = @(Invoke-Api 'GET' '/api/admin/clients')
        $cbSchool.Items.Clear()
        foreach ($c in $script:schools) { [void]$cbSchool.Items.Add([pscustomobject]@{ Id = $c.id; Name = $c.name }) }
        $cbSchool.DisplayMember = 'Name'
        $has = $cbSchool.Items.Count -gt 0
        $cbSchool.Enabled = $has; $btnIssue.Enabled = $has
        if ($cbSchool.Items.Count) { $cbSchool.SelectedIndex = 0 }
        @{ server = $script:server; user = $tbUser.Text.Trim() } | ConvertTo-Json | Set-Content $settingsFile -Encoding UTF8
        Set-Status "Влязохте. Училища: $($cbSchool.Items.Count)."
        $form.AcceptButton = $btnIssue
    } catch { Set-Status "Входът не успя: $_" $true }
    finally { $form.Cursor = 'Default' }
})

$btnIssue.Add_Click({
    $sel = $cbSchool.SelectedItem
    if (-not $sel) { return }
    $expires = if ($chkNoExp.Checked) { '' } else { $dtExp.Value.ToString('yyyy-MM-dd') }
    $max = [int]$nuMax.Value
    $q = "Издаване на лиценз за «$($sel.Name)»:`n`nКомпютри: $(if ($max) { $max } else { 'без ограничение' })`nВалиден до: $(if ($expires) { $dtExp.Value.ToString('dd.MM.yyyy') } else { 'безсрочен' })`n`nЛицензът ще замени сегашния на училището. Продължаване?"
    if ([Windows.Forms.MessageBox]::Show($q, 'AppGuard', 'YesNo', 'Question') -ne 'Yes') { return }
    $lic = $null
    try {
        $form.Cursor = 'WaitCursor'
        $lic = New-License $sel.Name $max $expires ([Uri]$script:server).Host
        $r = Invoke-Api 'PUT' "/api/admin/clients/$($sel.Id)/license" @{ License = $lic.Text }
        $script:schools = @(Invoke-Api 'GET' '/api/admin/clients'); Show-Current
        Set-Status "Готово: $($lic.Id) е инсталиран в «$($sel.Name)». Компютрите го получават до минута.`r`nФайл: $($lic.File)"
    } catch {
        $extra = if ($lic) { "`r`nЛицензът е записан във файл: $($lic.File) – може да се постави и ръчно." } else { '' }
        Set-Status "Грешка: $_$extra" $true
    } finally { $form.Cursor = 'Default' }
})

$form.Add_FormClosing({ if ($script:token) { try { Invoke-Api 'POST' '/api/admin/logout' @{} | Out-Null } catch {} } })
$form.Add_Shown({ if ($tbUser.Text) { $tbPass.Focus() } else { $tbUser.Focus() } })
[void]$form.ShowDialog()
