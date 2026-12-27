# Today's Files for PowerToys Command Palette (`TodayFilesCmdPal`)

A fast, lightweight `.NET 10` extension for **Microsoft PowerToys Command Palette (`CmdPal`)** that shows the newest **PDFs, images, and videos** from the last 24 hours across your real work folders—filtering out browser caches, build artifacts, and temp junk—and opens them in one keystroke.

## Features
- **Instant 24-hour file feed** powered by [Voidtools Everything](https://www.voidtools.com/) HTTP Server (default port `7999`).
- **Smart viewer routing:**
  - **PDFs & Images** (`.pdf`, `.png`, `.jpg`, `.jpeg`, `.webp`, `.svg`) → opens in **Google Chrome** (or System Default App in Settings).
  - **Videos** (`.mp4`, `.mkv`, `.mov`, `.webm`, `.avi`) → opens in **VLC** (or System Default App in Settings).
- **Zero temp/cache clutter:** Automatically strips `AppData`, `\obj\`, `\bin\`, `\node_modules\`, `\.git\`, `\temp\`, `\scratch\`, and `*.tmp.*`.
- **Built-in CmdPal Settings Page:** Customize watched folders, Everything HTTP port, default time window (`Last 24 Hours`, `Today`, `Last 3 Days`, `Last 7 Days`), and preferred viewers right inside PowerToys Command Palette Settings.
- **Quick context actions (`Ctrl+K`):** Open Containing Folder, Copy Full Path, or Open in Default App.

## Prerequisites
1. Windows 11 with **PowerToys Command Palette** enabled.
2. **Everything** running with its built-in HTTP server enabled (`Tools → Options → HTTP Server`, port `7999`, bound to `127.0.0.1`).
3. **.NET 10 SDK** (for building from source) and Windows **Developer Mode** enabled (for local unpacked registration).

## Build & Install Locally
```pwsh
pwsh -NoProfile -File .\register.ps1
```

## Run Unit Tests
```pwsh
dotnet test .\TodayFilesCmdPal.Tests\TodayFilesCmdPal.Tests.csproj
```

## License
MIT
