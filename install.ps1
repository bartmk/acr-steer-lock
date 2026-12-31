# Finds the base, SimHub and the game, then installs the plugin and the mod. Never writes to the base.
param(
    [switch]$CheckOnly,     # look, change nothing
    [string]$SimHub,        # folder with SimHubWPF.exe, if it isn't found
    [string]$Game           # folder with acr.exe, if it isn't found
)
$ErrorActionPreference = 'Stop'
$ue4ssUrl = 'https://github.com/UE4SS-RE/RE-UE4SS/releases/download/v4.0.0/UE4SS_v4.0.0.zip'
$ue4ssHash = '251AD0D1381A241750E036F5918CBF2B5D7EC58EBC608CB2DD09D459D0C81E45'

function Write-Ok($text) { Write-Host "  OK    $text" -ForegroundColor Green }
function Write-Note($text) { Write-Host "  NOTE  $text" -ForegroundColor Yellow }
function Stop-Install($text) { Write-Host "  STOP  $text" -ForegroundColor Red; exit 1 }
function Confirm-Step($question) { (Read-Host "  $question [Y/n]") -notmatch '^\s*n' }

function Find-SimHub {
    $keys = 'HKLM:\SOFTWARE\WOW6432Node', 'HKLM:\SOFTWARE', 'HKCU:\SOFTWARE' | ForEach-Object { "$_\Microsoft\Windows\CurrentVersion\Uninstall\*" }
    $found = @(Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.InstallLocation -and $_.DisplayName -like 'SimHub*' } | ForEach-Object { $_.InstallLocation })
    $found + "${env:ProgramFiles(x86)}\SimHub" | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'SimHubWPF.exe') } | Select-Object -First 1
}

function Find-Game {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return }
    $libraries = @($steam)
    $list = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $list) {
        $libraries += [regex]::Matches((Get-Content -LiteralPath $list -Raw -Encoding UTF8), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value -replace '\\\\', '\' }
    }
    # a library on a drive that isn't there now must not end the search
    $libraries | ForEach-Object { "$_\steamapps\common\Assetto Corsa Rally\acr\Binaries\Win64" } |
        Where-Object { Test-Path -LiteralPath "$_\acr.exe" } | Select-Object -First 1
}

try {
    Write-Host "`nACR Steer Lock for Simagic Alpha EVO`n"
    $dll = "$PSScriptRoot\AcrSteerLock.dll", "$PSScriptRoot\dist\AcrSteerLock.dll" | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    $mod = "$PSScriptRoot\mod\AcrSteerLock"
    if (-not $dll -or -not (Test-Path -LiteralPath "$mod\Scripts\main.lua")) { Stop-Install 'Files are missing. Extract the whole zip first, then run Install.cmd from the extracted folder.' }

    Write-Host 'Wheel base'
    $ids = @(Get-CimInstance Win32_PnPEntity -Filter "DeviceID LIKE 'USB\\VID_3670&PID_050%'" | ForEach-Object { if ($_.DeviceID -match 'PID_(050[0-9A-F])') { $Matches[1] } } | Sort-Object -Unique)
    $baseOk = $false
    if ($ids -contains '0500') {
        try {
            # the plugin's own code, loaded from memory so the file stays free
            $base = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll)).CreateInstance('AcrSteerLock.SimagicAlphaEvo')
            $now = $base.Read()
            $baseOk = $true
            Write-Ok "$($base.Name) (3670:0500): hard stop $($now.Angle), rotation $($now.MaxAngle), firmness $($base.FirmnessLevels[$now.Firmness])"
            Write-Host '        Compare these with SimPro. If they differ, do not use the plugin.'
            if ($now.MaxAngle -lt 1200) { Write-Note "Rotation is $($now.MaxAngle). Cars that turn further are limited to that. 1440 in SimPro fits every car seen so far." }
        }
        catch { Write-Note "Found the base (3670:0500), but could not read it: $($_.Exception.GetBaseException().Message)" }
    }
    elseif ($ids) { Write-Note "Found a Simagic device with USB ID 3670:$($ids -join ', 3670:'). Only 3670:0500 is supported, so the plugin will not use it." }
    else { Write-Note 'No Simagic Alpha EVO found. Is it switched on and connected by USB?' }

    Write-Host 'SimHub'
    if (-not $SimHub) { $SimHub = Find-SimHub }
    if (-not $SimHub -or -not (Test-Path -LiteralPath "$SimHub\SimHubWPF.exe")) { Stop-Install 'SimHub not found. Install it from https://www.simhubdash.com/ or run: Install.cmd -SimHub "<its folder>"' }
    $SimHub = $SimHub.TrimEnd('\') -replace '/', '\'
    Write-Ok $SimHub

    Write-Host 'Assetto Corsa Rally'
    if (-not $Game) { $Game = Find-Game }
    if (-not $Game -or -not (Test-Path -LiteralPath "$Game\acr.exe")) { Stop-Install 'Game not found. Run: Install.cmd -Game "<folder with acr.exe>"' }
    $Game = $Game.TrimEnd('\') -replace '/', '\'
    Write-Ok $Game

    Write-Host 'UE4SS'
    $needUe4ss = $false
    if (Test-Path -LiteralPath "$Game\ue4ss\UE4SS.dll") { $mods = "$Game\ue4ss\Mods"; Write-Ok 'Already installed, left as it is' }
    elseif (Test-Path -LiteralPath "$Game\UE4SS.dll") { $mods = "$Game\Mods"; Write-Ok 'Already installed (older layout), left as it is' }
    elseif (Test-Path -LiteralPath "$Game\dwmapi.dll") { Stop-Install 'Another mod already uses dwmapi.dll in the game folder. Install UE4SS by hand, then run this again.' }
    else { $mods = "$Game\ue4ss\Mods"; $needUe4ss = $true; Write-Note 'Not installed. The game mod needs it.' }

    if ($CheckOnly) { Write-Host "`nCheck finished. Nothing was changed."; exit 0 }

    if (-not $baseOk -and -not (Confirm-Step 'The base was not confirmed. Install anyway?')) { Stop-Install 'Nothing was changed.' }
    if ($needUe4ss -and -not (Confirm-Step 'Download UE4SS v4.0.0 from its GitHub page and install it?')) { Stop-Install 'Nothing was changed.' }
    while ($open = @(Get-Process SimHubWPF, acr -ErrorAction SilentlyContinue)) {
        [void](Read-Host "  Close $(($open.ProcessName | Sort-Object -Unique | ForEach-Object { if ($_ -eq 'acr') { 'the game' } else { 'SimHub' } }) -join ' and '), then press Enter")
    }

    Write-Host 'Installing'
    if ($needUe4ss) {
        $temp = Join-Path ([IO.Path]::GetTempPath()) ('AcrSteerLock-' + [guid]::NewGuid())
        [void](New-Item -ItemType Directory $temp)
        try {
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            $ProgressPreference = 'SilentlyContinue'
            Invoke-WebRequest $ue4ssUrl -OutFile "$temp\ue4ss.zip" -UseBasicParsing
            if ((Get-FileHash -LiteralPath "$temp\ue4ss.zip").Hash -ne $ue4ssHash) { Stop-Install 'The UE4SS download is not the expected file. Nothing was installed.' }
            Expand-Archive -LiteralPath "$temp\ue4ss.zip" -DestinationPath $Game
        }
        finally { Remove-Item -LiteralPath $temp -Recurse -Force }
        Write-Ok 'UE4SS v4.0.0'
    }
    [void](New-Item -ItemType Directory -Force "$mods\AcrSteerLock\Scripts", "$env:LOCALAPPDATA\AcrSteerLock")
    $copies = @(
        @($dll, "$SimHub\AcrSteerLock.dll"),
        @("$mod\Scripts\main.lua", "$mods\AcrSteerLock\Scripts\main.lua"),
        @("$mod\enabled.txt", "$mods\AcrSteerLock\enabled.txt"))
    foreach ($copy in $copies) {
        Copy-Item -LiteralPath $copy[0] -Destination $copy[1] -Force
        Unblock-File -LiteralPath $copy[1]
        if ((Get-FileHash -LiteralPath $copy[0]).Hash -ne (Get-FileHash -LiteralPath $copy[1]).Hash) { Stop-Install "$($copy[1]) was not copied correctly. Run this again." }
        Write-Ok $copy[1]
    }

    Write-Host "`nInstalled. Three things are left:" -ForegroundColor Green
    Write-Host '  1. Start SimHub and enable "ACR Steer Lock" when it reports a new plugin.'
    Write-Host '  2. Set the same rotation, such as 1440, in SimPro and in the game.'
    Write-Host '  3. In the game, turn soft lock off.'
}
catch [UnauthorizedAccessException] { Stop-Install "No permission: $($_.Exception.Message) Right-click Install.cmd > Run as administrator." }
catch { Stop-Install $_.Exception.Message }
