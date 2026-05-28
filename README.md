# Paste_AL

> **[中文](README.zh-CN.md)** · [English](README.md)

**Keyboard-first clipboard manager and text snippet launcher for Windows.**

Hit **Alt+V** anywhere — an overlay panel appears near your cursor. Press a number (1–9) or letter (a–z) to paste the corresponding entry into the previously focused window.

![Paste_AL icon](Paste_AL/app.ico)

---

## Features

- **Alt+V global hotkey** — open the paste panel from any application
- **One-key paste** — 1–9 and a–z shortcuts for instant paste
- **System tray integration** — hidden until you need it, quick access from the tray icon
- **Create / edit / delete entries** — simple dialog for managing your snippets
- **Custom accent color** — pick from built-in presets or any hex color
- **Auto-start** — optionally launch with Windows via Startup folder shortcut
- **Acrylic backdrop** — modern translucent UI via DWM APIs
- **Persistent storage** — all entries and settings saved as JSON in `%LOCALAPPDATA%\Paste_AL\`
- **Zero external dependencies** — pure .NET 9, no NuGet packages required

---

## Getting Started

### Prerequisites

- **Windows 10 or later** (64-bit)
- [.NET 9 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)

### Install

Download the latest MSI from the [Releases](https://github.com/Archibald-Lewis/Paste_AL/releases) page, or build from source (see below).

### Usage

1. Launch **Paste_AL**. It sits in the system tray — no window appears.
2. Press **Alt+V** in any application. A floating panel opens near your cursor.
3. Press the number or letter key shown next to the entry you want to paste.
4. The text is pasted into the application you were using.

Right-click the tray icon to open **Settings** or **Exit**.

---

## Building from Source

```powershell
# Clone the repo
git clone https://github.com/Archibald-Lewis/Paste_AL.git
cd Paste_AL

# Build the main application
dotnet build Paste_AL/Paste_AL.csproj -c Release

# (Optional) Build the MSI installer
dotnet build Setup/Setup.csproj -c Release
```

The built binary is at `Paste_AL/bin/x64/Release/net9.0-windows/Paste_AL.exe`.

### Project Structure

```
Paste_AL/                  Main WPF application
├── App.xaml / .cs         Application entry point
├── MainWindow.xaml / .cs  Overlay panel (shown on Alt+V)
├── Models/
│   ├── AppSettings.cs     Accent color, auto-start, etc.
│   └── ClipboardEntry.cs  Snippet entry model
├── Services/
│   ├── ClipboardService.cs  Set text + simulate paste (Ctrl+V)
│   ├── HotkeyService.cs     Low-level keyboard hook (WH_KEYBOARD_LL)
│   ├── StorageService.cs    JSON persistence
│   └── TrayService.cs       NotifyIcon + context menu
├── Helpers/
│   └── NativeMethods.cs     P/Invoke declarations
├── Dialogs/
│   └── EntryDialog.xaml / .cs  Create / edit entry dialog
└── Views/
    └── SettingsWindow.xaml / .cs  Settings dialog
Setup/                     WiX installer project
├── Setup.csproj
└── Program.cs
publish/                   Published MSI installer
├── Package.wxs
└── Paste_AL.msi
```

---

## Tech Stack

| Component | Technology |
|---|---|
| Language | C# 12 (.NET 9) |
| UI Framework | WPF + WinForms interop (NotifyIcon) |
| Persistence | System.Text.Json (file-based) |
| Hotkey | Win32 low-level keyboard hook (`WH_KEYBOARD_LL`) |
| Installer | WiX Toolset v4 (MSI) |
| Dependencies | **Zero NuGet packages** — pure .NET built-in libraries |


