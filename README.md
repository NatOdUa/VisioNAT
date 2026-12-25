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

> Demo profiles shown. Six themes, 12 interface languages, and Compact/Full switching without losing adjustments.

---

## Features

- Global hotkeys, per-game/app profiles, manual selection, background tray operation.
- Gamma, software brightness and contrast; linear or S-curve; Dark Boost, relative Night Shield, Smooth Apply and Calibration Aware.
- Temporary hardware A/B preview, actual RGB LUT readback and CSV diagnostics.
- Per-display ownership, SDR guard (HDR writes blocked), verified restore and silent WAL startup crash recovery.
- 12 interface languages, six themes, configurable audio feedback, optional OSD, local backup/restore and preset sharing.

## Installation

### Option 1 — Windows Installer *(Recommended)*
Download **`VisioNAT-2.2.1-windows-setup.exe`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (per-user Inno Setup, no admin required).

### Option 2 — Portable ZIP *(Zero Installation)*
Download **`VisioNAT-2.2.1-windows-portable.zip`** from [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), extract into a writable folder, and run **`VisioNAT.exe`**.

### Option 3 — Package Managers *(Manifests Included)*
Manifests for WinGet (`NatOdUa.VisioNAT`) and Scoop live in [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml) and [`packaging/scoop/visionat.json`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/scoop/visionat.json).

Verify downloaded binaries anytime against `SHA256SUMS_v2.2.1.txt` on the release page:
```powershell
Get-FileHash .\VisioNAT-2.2.1-windows-setup.exe -Algorithm SHA256
```

.NET Framework 4.8 or 4.8.1 required (built into modern Windows 10/11). No native Linux/macOS builds yet. See [installation](docs/INSTALL.md), [compatibility](docs/COMPATIBILITY.md), [troubleshooting](docs/TROUBLESHOOTING.md), and [build](docs/BUILD.md).

## Safety & Privacy

No process injection or graphics API hooking; game rules and anti-cheat acceptance are not guaranteed. GDI changes the entire selected display, not a game texture; HDR and unknown-owner writes are blocked. Use Master OFF and tray Exit to restore calibration. No mandatory online account or telemetry; see [PRIVACY.md](PRIVACY.md).

## Contact & Support

Developed by **NAT (`nertyog`)** • Contact: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](SECURITY.md) • [CONTRIBUTING.md](CONTRIBUTING.md).  
Voluntary support options (14 channels: Binance Pay + 13 crypto networks) are available offline inside the app (**Info → Offline support details**) and in [SUPPORT.md](SUPPORT.md).

## License

Released under the [MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
