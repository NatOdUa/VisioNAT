<div align="center">

<img src="app_icon.png" alt="VisioNAT Logo" width="96" height="96" />

# VisioNAT

**Display & color control for gaming and everyday use on Windows 10 / Windows 11**

[![Release](https://img.shields.io/github/v/release/NatOdUa/VisioNAT?label=Release)](https://github.com/NatOdUa/VisioNAT/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?logo=windows11&logoColor=white)](#installation)

*Lightweight tray utility for SDR gamma, software brightness, contrast, Dark Boost, Night Shield, per-app presets, and safe LUT restoration — completely free and open source by **NAT**.*

[🌐 Website](https://visionat.nat.od.ua/) •
[Features](#features) •
[Screenshots](#screenshots) •
[Installation](#installation) •
[Docs](docs/USER_GUIDE.md) •
[RU](README.ru.md) •
[🇺🇦 Українська](README.uk.md)

</div>

---

## Screenshots

| **Compact Mode** | **Full Mode** |
| :---: | :---: |
| ![Compact mode (demo profiles)](docs/images/compact.png) | ![Full mode (demo profiles)](docs/images/full.png) |

> Demo profiles shown. Seven themes (including Win11 Liquid Glass), 12 interface languages, and Compact/Full switching without losing adjustments.

---

## Features

- Global hotkeys, per-game/app profiles, tray quick-flyout, middle-click Master toggle, Pause 1h, and background tray operation.
- Gamma, software brightness and contrast; linear or S-curve; Dark Boost, Night Shield schedule (auto-pauses in games), Color-Accurate Auto-Pause for creative apps (Photoshop, Lightroom, Resolve, Blender...), Smooth Apply and Calibration Aware.
- **Opt-in hardware monitor brightness & contrast (DDC/CI + laptop WMI):** disabled by default for zero conflict with Twinkle Tray; when enabled in Settings → Display, the Tray Quick-Flyout shows hardware Brightness & Contrast (`±5%` mouse-wheel step, works even under HDR / Win11 ACM, `0%` idle CPU, zero global hooks).
- **Great for dark games & aging projectors:** per-`.exe` auto-profiles for dark tactical/survival/horror games (e.g. *Escape from Tarkov*, *DayZ*, *Rust*, *Hunt: Showdown 1896*, *S.T.A.L.K.E.R. 2*, *ARC Raiders*, *Bodycam*, *Phasmophobia*), plus quick contrast/gamma lift for projectors with dim aging lamps and tired laptop/desktop panels.
- Temporary hardware A/B preview, actual RGB LUT readback, CSV diagnostics, and 1-click Windows **Display (HDR)** shortcut.
- Per-display ownership, SDR guard (HDR writes blocked), Sleep/Wake & `Win+L` unlock auto-reapply, lazy external Watchdog (`0%` CPU, restores colors even on force-kill), CLI flags (`--restore`, `--try <sec>`), and silent WAL startup crash recovery.
- Safe opt-in 1-click native C# self-updater (`--apply-update`, zero PowerShell) with strict GitHub HTTPS allowlist, `SHA-256` verification, `.prev` backup, automatic rollback on any premature exit, and TLS 1.2 + GitHub Releases fallback.
- 12 interface languages, 7 themes (incl. Win11 DWM Mica **Liquid Glass**), configurable audio feedback, optional OSD, local backup/restore and preset sharing (`GCC:P:...` from website simulator).

## Resource Footprint & Benchmarks (v2.4.1)

Measured locally on Windows 11 x64 (`rc_build/VisioNAT.exe`, isolated clean config, 5 s idle sample):

| Metric | Measured Value |
| :--- | :--- |
| Single-file executable | `~660 KB` *(optimized PNG-compressed ICO)* |
| Cold startup to ready window | `~330 ms` median |
| Tray idle RAM | `~29 MB` Private |
| Idle CPU usage | **`0.0%`** (`0.0 ms` over 5 s) |

## CLI Flags

```powershell
VisioNAT.exe -minimized                          # Start quietly in system tray
VisioNAT.exe --restore                           # Recover WAL & restore neutral SDR colors
VisioNAT.exe --try 10 --gamma 1.35               # Bounded 10s preview with guaranteed revert
```

## Installation

### Option 1 — Windows Installer *(Recommended)*
Download **`VisioNAT-2.4.1-windows-setup.exe`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (per-user Inno Setup, no admin required).

### Option 2 — Portable ZIP *(Zero Installation)*
Download **`VisioNAT-2.4.1-windows-portable.zip`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), extract into a writable folder, and run **`VisioNAT.exe`**.

### Option 3 — Scoop *(Live Official Bucket)*
```powershell
scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket
scoop install natodua/visionat
```
*(WinGet manifest is ready in [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml); `microsoft/winget-pkgs` submission is pending.)*

Verify downloaded binaries anytime against `SHA256SUMS_v2.4.1.txt` on the release page:
```powershell
Get-FileHash .\VisioNAT-2.4.1-windows-setup.exe -Algorithm SHA256
```

.NET Framework 4.8 or 4.8.1 required (built into modern Windows 10/11). No native Linux/macOS builds yet. See [installation](docs/INSTALL.md), [compatibility](docs/COMPATIBILITY.md), [troubleshooting](docs/TROUBLESHOOTING.md), and [build](https://github.com/NatOdUa/VisioNAT/blob/main/docs/BUILD.md).

## Safety & Privacy

No process injection or graphics API hooking; game rules and anti-cheat acceptance are not guaranteed. GDI changes the entire selected display, not a game texture; HDR and unknown-owner writes are blocked. Use Master OFF and tray Exit to restore calibration. No mandatory online account or telemetry; see [PRIVACY.md](PRIVACY.md).

## Contact & Support

Developed by **NAT (`nertyog`)** • [nat.od.ua](https://nat.od.ua/) • Contact: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](https://github.com/NatOdUa/VisioNAT/blob/main/SECURITY.md) • [CONTRIBUTING.md](https://github.com/NatOdUa/VisioNAT/blob/main/CONTRIBUTING.md).  
Voluntary support options (14 channels: Binance Pay + 13 crypto networks) are available offline inside the app (**Info → Offline support details**) and in [SUPPORT.md](SUPPORT.md).

## License

Released under the [MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
