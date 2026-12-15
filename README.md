# Screen Awake

A lightweight, standalone Windows keep-awake utility with a **40% transparent overlay**, **corner ice-frost effect**, and a **retro 7-segment LCD HUD** so your PC stays awake during multi-hour downloads, renders, or builds while keeping your progress visible.

---

## Features

- **Native Sleep Prevention:** Uses Windows' `SetThreadExecutionState` API (`ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`)—no fake keystrokes or mouse jiggling. Automatically restores normal sleep behavior on exit.
- **40% Transparent Multi-Monitor Overlay:** Spans all connected monitors (`VirtualScreen`) so you can watch download bars, terminals, or renders underneath.
- **Adjustable Transparency Slider:** Live transparency slider (`10%`–`90%`, default `40%`) in the bottom-right controls card.
- **Procedural Corner & Edge Frost:** Renders icy mist, pixel-level snow/ice stipple grain, and crisscrossing crystalline needles concentrated in the screen corners and extending lightly along all four edges.
- **Retro 7-Segment LCD HUD:** Custom vector 7-segment digital watch display in bright neon green (`#39FF14`) showing:
  - Elapsed time (`HH:MM:SS`) and remaining countdown (`REM HH:MM:SS`)
  - Power status (`AC` / `BAT %`) and live `CPU %`
  - Hooded green eye status logo
- **Shield Mode vs. Click-Through:**
  - **Shield Mode (ON by default):** Blocks accidental clicks and keystrokes from interrupting long-running tasks.
  - **Click-Through (OFF):** Sets `WS_EX_TRANSPARENT` so mouse input passes through to windows underneath.
- **Smart Safeguards:**
  - **Duration Presets:** `Indefinite`, `2h`, `4h`, or `8h` timer.
  - **Allow Display Sleep (OLED):** Keeps CPU and network awake while letting the monitor dim/sleep.
  - **Battery Fail-Safe (15%):** Automatically releases the sleep lock if unplugged and battery drops to 15% or below.
- **Background / System Tray Mode:** Click **Run in Background**, hold `Esc`, press **`Ctrl + Alt + U`**, or launch with `--background` (or the **Screen Awake (Background)** Start Menu shortcut) to keep your PC awake silently from the system tray without covering your screen. Left-click the tray icon anytime to toggle the overlay, or right-click to **Pause/Resume Keep-Awake**.

---

## Installation

Download **`ScreenAwakeSetup.exe`** from the [Releases](../../releases) page and run it:
- Installs to `C:\Program Files\Screen Awake` (prompts for administrator permission via UAC).
- Optional **Desktop shortcut** and **Start Menu shortcuts** (**Screen Awake** and **Screen Awake (Background)**).
- Optional **Launch automatically when Windows starts**, with a **Start in background (system tray only) at startup** sub-option.
- Registers in **Windows Settings → Apps → Installed apps** (`HKLM`) for clean uninstallation (`Uninstall.exe` / `/uninstall`).
- Supports `/silent` and `/uninstall` command-line flags.

---

## Usage & Controls

| Action | How |
| :--- | :--- |
| **Start with Glass Overlay** | Run `ScreenAwake.exe` or use the **Screen Awake** shortcut |
| **Start in Background (Tray Only)** | Run `ScreenAwake.exe --background` (also `/background`, `--tray`, `/tray`) or use **Screen Awake (Background)** |
| **Toggle Overlay Anytime** | Press **`Ctrl + Alt + U`** or **left-click** the green eye tray icon |
| **Send Overlay to Background** | Click **Run in Background** or hold **`Esc`** for 1 second |
| **Pause / Resume Keep-Awake** | **Right-click** the system tray icon → **Pause Keep-Awake** |
| **Adjust Glass Transparency** | Drag the **Transparency** slider (`10%`–`90%`) in the bottom-right panel |
| **Exit & Restore Normal Sleep** | Click **Exit App** or right-click tray icon → **Exit Screen Awake** |

---

## Build from Source

Requires only **Windows 10/11** (uses the built-in .NET Framework 4.0 `csc.exe` compiler—no Visual Studio or external SDKs needed):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles both `ScreenAwake.exe` and `ScreenAwakeSetup.exe` (with `ScreenAwake.exe` and `ScreenAwake.ico` embedded).

---

## Project Structure

- `Program.cs` — Single-instance entry point (`Mutex`) and WPF application startup
- `MainOverlayWindow.cs` — Full-screen overlay, HUD, controls, tray icon, and hotkey handling
- `SevenSegmentDisplay.cs` — Custom WPF 7-segment digital LCD watch renderer
- `FrostRenderer.cs` — Procedural corner frost mist, stipple grain, and crystalline needles
- `NativeMethods.cs` — Win32 P/Invoke (`SetThreadExecutionState`, `RegisterHotKey`, `SetWindowLong`)
- `Installer.cs` — Self-contained WPF installer & uninstaller (`ScreenAwakeSetup.exe`)
- `ScreenAwake.ico` — Multi-resolution (`16`, `32`, `48`, `256`) hooded green eye icon
- `build.ps1` — PowerShell build script
