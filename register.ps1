$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$assetsDir = Join-Path $root 'Assets'
if (-not (Test-Path $assetsDir)) {
    New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
}

Add-Type -AssemblyName System.Drawing

function New-BadgePng([string]$Path, [int]$Size) {
    if (Test-Path $Path) { return }
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::FromArgb(255, 22, 33, 62))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), [Math]::Max(2, [int]($Size / 16)))
    $pad = [int]($Size * 0.16)
    $g.DrawRectangle($pen, $pad, $pad, $Size - 2 * $pad, $Size - 2 * $pad)
    $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $font = New-Object System.Drawing.Font('Segoe UI', [float]($Size * 0.28), [System.Drawing.FontStyle]::Bold)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $g.DrawString('24h', $font, $brush, [System.Drawing.RectangleF]::new(0, 0, $Size, $Size), $sf)
    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose(); $pen.Dispose(); $brush.Dispose(); $font.Dispose()
}

New-BadgePng (Join-Path $assetsDir 'StoreLogo.png') 50
New-BadgePng (Join-Path $assetsDir 'Square44x44Logo.png') 44
New-BadgePng (Join-Path $assetsDir 'Square150x150Logo.png') 150

Write-Host "Stopping any running TodayFilesCmdPal instance..."
Stop-Process -Name 'TodayFilesCmdPal' -Force -ErrorAction SilentlyContinue

Write-Host "Building TodayFilesCmdPal (Release x64)..."
& dotnet build (Join-Path $root 'TodayFilesCmdPal.csproj') -c Release -p:Platform=x64 --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$outDir = Join-Path $root 'bin\x64\Release\net10.0-windows10.0.26100.0\win-x64'
$manifest = Join-Path $outDir 'AppxManifest.xml'
if (-not (Test-Path $manifest)) {
    throw "AppxManifest.xml not found at $manifest"
}

Write-Host "Registering unpacked MSIX package from $manifest..."
Get-AppxPackage -Name 'JohnDondlinger.TodayFilesCmdPal' | Remove-AppxPackage -ErrorAction SilentlyContinue
Add-AppxPackage -Register $manifest -ForceApplicationShutdown

Write-Host "Reloading PowerToys Command Palette so it picks up the fresh COM server..."
Stop-Process -Name 'TodayFilesCmdPal' -Force -ErrorAction SilentlyContinue
Stop-Process -Name 'Microsoft.CmdPal.UI' -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 400
Start-Process explorer.exe 'shell:AppsFolder\Microsoft.CommandPalette_8wekyb3d8bbwe!App'

$pkg = Get-AppxPackage -Name '*TodayFilesCmdPal*'
Write-Host "Registered: $($pkg.PackageFullName)"
