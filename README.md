# Today's Files for PowerToys Command Palette (`TodayFilesCmdPal`)

A fast, lightweight `.NET 10` extension for **Microsoft PowerToys Command Palette (`CmdPal`)** that shows the newest **PDFs, images, and videos** from the last 24 hours across your real work folders—filtering out browser caches, build artifacts, and temp junk—and opens them in one keystroke.

![Today's Files Demo](docs/demo.gif)

*[Watch full-resolution MP4 (1200×720)](docs/todaysfiles.mp4)*

## Features
- **Instant 24-hour file feed** powered by [Voidtools Everything](https://www.voidtools.com/) HTTP Server (default port `7999`, configurable in Settings).
- **Smart viewer routing:**
  - **PDFs & Images** (`.pdf`, `.png`, `.jpg`, `.jpeg`, `.webp`, `.svg`) → opens in **Google Chrome** (or System Default App in Settings).
  - **Videos** (`.mp4`, `.mkv`, `.mov`, `.webm`, `.avi`) → opens in **VLC** (or System Default App in Settings).
- **Zero temp/cache clutter:** Automatically strips `AppData`, `Windows`, `ProgramData`, `obj`, `bin`, `node_modules`, `.git`, `temp`, `scratch`, and `*.tmp.*`.
- **Built-in CmdPal Settings Page:** Customize watched folders/drives, Everything HTTP port, default time window (`Last 24 Hours`, `Today`, `Last 3 Days`, `Last 7 Days`), and preferred viewers right inside PowerToys Command Palette Settings.
- **Quick context actions (`Ctrl+K`):** Open Containing Folder, Copy Full Path, or Open in Default App.

## Prerequisites
1. Windows 11 with **PowerToys Command Palette** enabled and **Developer Mode** enabled (`Settings -> System -> For developers`).
2. **[Voidtools Everything](https://www.voidtools.com/)** running with its built-in HTTP Server enabled:
   - Open Everything → `Tools -> Options -> HTTP Server`
   - Check **Enable HTTP server**
   - Set **Listen on port** to `7999` (or keep `80` and set the port in CmdPal's Today's Files settings)
   - Set **Bind to interfaces** to `127.0.0.1` (local machine only)

## Install from GitHub Release (No .NET SDK Required)
1. Download the latest `TodayFilesCmdPal_*_x64_dev.zip` from the [Releases](https://github.com/yavru421/TodayFilesCmdPal/releases) page and extract it to a permanent folder (e.g., `C:\Tools\TodayFilesCmdPal`).
2. Run:
   ```pwsh
   pwsh -NoProfile -File .\install-unpacked.ps1
   ```
3. Press `Win+Alt+Space` to open Command Palette and type **Today's Files**.

## Build & Install from Source
Requires the **.NET 10 SDK**:
```pwsh
pwsh -NoProfile -File .\register.ps1
```

## Package MSIX + Release Zip
```pwsh
pwsh -NoProfile -File .\package.ps1
```

## Run Unit Tests
```pwsh
dotnet test .\TodayFilesCmdPal.Tests\TodayFilesCmdPal.Tests.csproj
```

## License
MIT
