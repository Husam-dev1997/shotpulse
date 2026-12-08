<#
.SYNOPSIS  Copies the Game State Integration config into your CS2 cfg folder.
.PARAMETER Remove   Deletes the config again (uninstall).
.PARAMETER DryRun   Shows what would happen without touching anything.
#>
param([switch]$Remove, [switch]$DryRun)

$cfgName = 'gamestate_integration_haptics.cfg'
$source  = Join-Path $PSScriptRoot 'gamestate_integration_haptics.cfg'

# Find Steam, then every Steam library, then the CS2 install inside them.
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
if (-not $steam) { $steam = "${env:ProgramFiles(x86)}\Steam" }
$libs = @($steam)
$vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
if (Test-Path $vdf) {
    $libs += Select-String -Path $vdf -Pattern '"path"\s+"([^"]+)"' |
             ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\','\' }
}
$cfgDir = $libs | ForEach-Object { Join-Path $_ 'steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg' } |
          Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $cfgDir) { Write-Error 'Could not find your CS2 install. Copy the .cfg file into game\csgo\cfg manually.'; exit 1 }
$target = Join-Path $cfgDir $cfgName

if ($Remove) {
    if ($DryRun) { "Would delete $target"; exit 0 }
    Remove-Item $target -ErrorAction SilentlyContinue; "Removed $target"; exit 0
}
if ($DryRun) { "Would copy $source -> $target"; exit 0 }
Copy-Item $source $target -Force
"Installed $target`nRestart CS2 so it picks the file up."
