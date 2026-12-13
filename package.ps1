param(
    [string]$GameDir = "D:\steam\steamapps\common\Disco Elysium",
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$distDir = Join-Path $root "dist"
$stageDir = Join-Path $distDir "_stage"
$csproj = Join-Path $root "DiscoVoiceReplay.csproj"
$dllOut = Join-Path $root "bin\Release\net6.0\DiscoVoiceReplay.dll"
$bepCache = Join-Path $root ".cache\BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755.zip"

if (-not (Test-Path $bepCache)) {
    throw "Cached BepInEx archive not found: $bepCache"
}

Write-Host "[1/3] Building Release DLL (CopyToGame=false)..."
& dotnet build $csproj -c Release -p:CopyToGame=false -p:GameDir="$GameDir" -p:Version="$Version"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }
if (-not (Test-Path $dllOut)) { throw "Built DLL not found: $dllOut" }

$bytes = [System.IO.File]::ReadAllBytes($dllOut)
$ascii = [System.Text.Encoding]::ASCII.GetString($bytes)
if ($ascii -match 'C:\\Users\\|D:\\AI') {
    throw "Local path detected inside compiled DLL! Aborting package."
}

if (Test-Path $distDir) { Remove-Item $distDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

Write-Host "[2/3] Packaging single all-in-one zip (DiscoVoiceReplay-v$Version.zip)..."
Expand-Archive -Path $bepCache -DestinationPath $stageDir -Force

$pluginFolder = Join-Path $stageDir "BepInEx\plugins\DiscoVoiceReplay"
$configFolder = Join-Path $stageDir "BepInEx\config"
New-Item -ItemType Directory -Force -Path $pluginFolder, $configFolder | Out-Null

Copy-Item $dllOut -Destination $pluginFolder
Copy-Item (Join-Path $root "README.md") -Destination $pluginFolder
Copy-Item (Join-Path $root "LICENSE") -Destination $pluginFolder
Copy-Item (Join-Path $root "NOTICE") -Destination $pluginFolder
Copy-Item (Join-Path $root "CHANGELOG.md") -Destination $pluginFolder
Copy-Item (Join-Path $root "packaging\BepInEx.cfg") -Destination $configFolder
Copy-Item (Join-Path $root "安装教程-零基础懒人版.md") -Destination $stageDir

$zipOut = Join-Path $distDir "DiscoVoiceReplay-v$Version.zip"
Compress-Archive -Path (Join-Path $stageDir "*") -DestinationPath $zipOut -CompressionLevel Optimal

Write-Host "[3/3] Cleaning staging directory..."
Remove-Item $stageDir -Recurse -Force
Write-Host "Done! Created: $zipOut ($((Get-Item $zipOut).Length) bytes)"
