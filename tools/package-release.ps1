param(
    [Parameter(Mandatory = $true)][string]$Dll,
    [string]$Manual = "",
    [string]$Readme = "",
    [string]$ChangeLog = "",
    [string]$Version = "1.0.0",
    [string]$OutDir = "dist"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent $root

if (-not (Test-Path -LiteralPath $Dll)) { throw "DLL not found: $Dll" }
if (-not $Readme) { $Readme = Join-Path $repo 'README.md' }
if (-not $ChangeLog) { $ChangeLog = Join-Path $repo 'CHANGELOG.md' }

$stage = Join-Path $repo 'dist\_stage'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$pluginDir = Join-Path $stage 'BepInEx\plugins'
New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item -LiteralPath $Dll -Destination (Join-Path $pluginDir (Split-Path $Dll -Leaf)) -Force
if ($Readme -and (Test-Path -LiteralPath $Readme)) { Copy-Item -LiteralPath $Readme -Destination (Join-Path $stage 'README.md') -Force }
if ($ChangeLog -and (Test-Path -LiteralPath $ChangeLog)) { Copy-Item -LiteralPath $ChangeLog -Destination (Join-Path $stage 'CHANGELOG.md') -Force }
if ($Manual -and (Test-Path -LiteralPath $Manual)) { Copy-Item -LiteralPath $Manual -Destination (Join-Path $stage (Split-Path $Manual -Leaf)) -Force }

$outDirAbs = Join-Path $repo $OutDir
New-Item -ItemType Directory -Force -Path $outDirAbs | Out-Null
$zip = Join-Path $outDirAbs ("ChenQianyu.NRWeather-v" + $Version + ".zip")
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

Write-Host ("built: {0} ({1} bytes)" -f $zip, (Get-Item $zip).Length)
