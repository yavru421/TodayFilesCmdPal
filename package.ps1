$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$version = '1.0.0.0'
$distDir = Join-Path $root 'dist'
$stageDir = Join-Path $distDir 'stage'
$msixPath = Join-Path $distDir "TodayFilesCmdPal_${version}_x64.msix"
$zipPath = Join-Path $distDir "TodayFilesCmdPal_${version}_x64_dev.zip"

if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

Write-Host "Publishing TodayFilesCmdPal (Release win-x64 self-contained)..." -ForegroundColor Cyan
dotnet publish .\TodayFilesCmdPal.csproj -c Release -r win-x64 --self-contained true -o $stageDir --nologo

$makeAppx = 'C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\makeappx.exe'
if (-not (Test-Path $makeAppx)) {
    throw "makeappx.exe not found at $makeAppx. Install Windows 10/11 SDK."
}

Write-Host "Packing MSIX -> $msixPath" -ForegroundColor Cyan
& $makeAppx pack /d $stageDir /p $msixPath /o
if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed with exit code $LASTEXITCODE" }

# Include a zero-SDK unpacked registration script in the dev zip
$installScript = @'
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
Stop-Process -Name 'TodayFilesCmdPal' -Force -ErrorAction SilentlyContinue
Get-AppxPackage -Name 'JohnDondlinger.TodayFilesCmdPal' | Remove-AppxPackage -ErrorAction SilentlyContinue
Add-AppxPackage -Register (Join-Path $dir 'AppxManifest.xml') -ForceApplicationShutdown
Stop-Process -Name 'Microsoft.CmdPal.UI' -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 400
Start-Process explorer.exe 'shell:AppsFolder\Microsoft.CommandPalette_8wekyb3d8bbwe!App'
Write-Host "Registered Today's Files and reloaded PowerToys Command Palette!" -ForegroundColor Green
'@
Set-Content -Path (Join-Path $stageDir 'install-unpacked.ps1') -Value $installScript -Encoding UTF8

if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
Write-Host "Creating dev zip -> $zipPath" -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $stageDir '*') -DestinationPath $zipPath -CompressionLevel Optimal

Write-Host "Done!" -ForegroundColor Green
Write-Host "  MSIX (Store-ready): $msixPath"
Write-Host "  Dev ZIP (GitHub):   $zipPath"
