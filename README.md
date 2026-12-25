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
[🇷🇺 Русская версия](README.ru.md) •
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
- Temporary hardware A/B preview, actual RGB LUT readback and CSV diagnostics.
- Per-display ownership, SDR guard (HDR writes blocked), lazy external Watchdog (`0%` CPU, restores colors even on force-kill), CLI flags (`--restore`, `--try <sec>`), and silent WAL startup crash recovery.
- Safe opt-in 1-click self-updater with strict GitHub HTTPS allowlist, `SHA-256` verification, `.prev` backup, and automatic rollback.
- 12 interface languages, 7 themes (incl. Win11 DWM Mica **Liquid Glass**), configurable audio feedback, optional OSD, local backup/restore and preset sharing (`GCC:P:...` from website simulator).

## Resource Footprint & Benchmarks (v2.3.0)

Measured locally on Windows 11 x64 (`rc_build/VisioNAT.exe`, isolated clean config, 5 s idle sample):

| Metric | Measured Value |
| :--- | :--- |
| Single-file executable | `1,047,040 B` (`~1.0 MB` / `1022.5 KB`) |
| Cold startup to ready window | `329 ms` median (`641 / 329 / 293 ms`) |
| Tray idle RAM | `28.6 MB` Private / `41.8 MB` Working Set |
| Window open RAM | `29.4 MB` Private / `46.0 MB` Working Set |
| Idle CPU usage | **`0.0%`** (`0.0 ms` over 5 s) |

## CLI Flags

```powershell
VisioNAT.exe -minimized                          # Start quietly in system tray
VisioNAT.exe --restore                           # Recover WAL & restore neutral SDR colors
VisioNAT.exe --try 10 --gamma 1.35               # Bounded 10s preview with guaranteed revert
```

## Installation

### Option 1 — Windows Installer *(Recommended)*
Download **`VisioNAT-2.3.0-windows-setup.exe`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (per-user Inno Setup, no admin required).

### Option 2 — Portable ZIP *(Zero Installation)*
Download **`VisioNAT-2.3.0-windows-portable.zip`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), extract into a writable folder, and run **`VisioNAT.exe`**.

### Option 3 — Package Managers *(Manifests Included)*
Manifests for WinGet (`NatOdUa.VisioNAT`) and Scoop live in [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml) and [`packaging/scoop/visionat.json`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/scoop/visionat.json).

Verify downloaded binaries anytime against `SHA256SUMS_v2.3.0.txt` on the release page:
```powershell
Get-FileHash .\VisioNAT-2.3.0-windows-setup.exe -Algorithm SHA256
```

.NET Framework 4.8 or 4.8.1 required (built into modern Windows 10/11). No native Linux/macOS builds yet. See [installation](docs/INSTALL.md), [compatibility](docs/COMPATIBILITY.md), [troubleshooting](docs/TROUBLESHOOTING.md), and [build](docs/BUILD.md).

## Safety & Privacy

No process injection or graphics API hooking; game rules and anti-cheat acceptance are not guaranteed. GDI changes the entire selected display, not a game texture; HDR and unknown-owner writes are blocked. Use Master OFF and tray Exit to restore calibration. No mandatory online account or telemetry; see [PRIVACY.md](PRIVACY.md).

## Contact & Support

Developed by **NAT (`nertyog`)** • Contact: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](SECURITY.md) • [CONTRIBUTING.md](CONTRIBUTING.md).  
Voluntary support options (14 channels: Binance Pay + 13 crypto networks) are available offline inside the app (**Info → Offline support details**) and in [SUPPORT.md](SUPPORT.md).

## License

Released under the [MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
