# Changelog

## 2.4.2 — 2026-12-27

- **Polished First-Run Defaults:** auto-detects Windows UI language across the 12 supported locales (fallback `EN`), sets default theme to **Tokyo Night** (matching website/docs), and makes `GameScanner` select gentle **`Day`** (`1.05–1.10`) instead of `Night` (`1.60–1.80`) on auto-discovered games.
- **Broken / Unbound Profile Warnings:** profiles with empty `ExePath` or full paths missing on disk are visibly flagged with `⚠` in game dropdowns and an amber warning in the Target caption (without altering INI profile names or flagging bare `.exe` basenames).
- **Twinkle-Style Wheel Gestures (Zero Hooks):** inside the open Tray Quick-Flyout (when DDC/CI is enabled), scrolling the mouse wheel anywhere adjusts hardware **Brightness `±5%`**, and **`Ctrl` + wheel** adjusts hardware **Contrast `±5%`** — strictly inside the flyout with zero global mouse hooks (`WH_MOUSE_LL`).

## 2.4.1 — 2026-12-27

- **Opt-In Hardware Monitor Brightness & Contrast (DDC/CI):** added `HardwareBrightnessEnabled` (OFF by default) in Settings → Display so VisioNAT never touches `dxva2.dll` / WMI unless enabled — zero conflict with Twinkle Tray or similar tools. When enabled, the Tray Quick-Flyout exposes both hardware Brightness and Contrast sliders with `±5%` mouse-wheel stepping (still zero global mouse hooks).
- **Fixed Legacy Integer-Percentage Gamma Migration:** pre-2.2.0 presets stored as `30..300` (e.g. `129`, `140`, `185`, `102`) are now divided by `100.0` (`1.29`, `1.40`, `1.85`, `1.02`) instead of clamping to `2.50`.
- **Cleaner Auto-Scan & Deduplication:** `GameScanner` now skips creating duplicate profiles for already-configured `.exe` basenames (e.g. `EscapeFromTarkov.exe`) and filters out Steam redistributables, runtimes, soundtracks, SDKs, dedicated servers, and benchmarks.
- **Quieter Defaults:** `AudioFeedbackEnabled` now defaults to `false` (opt-in) so hotkeys stay silent in games until explicitly enabled.
- **Studio Contact & Website Upgrade:** added `https://nat.od.ua/` studio allowlist and subtle footer link alongside `info@nat.od.ua`; upgraded `visionat.nat.od.ua` with a Use Cases section (dark tactical/survival games incl. Escape from Tarkov, dim/aging-lamp projectors, older monitors, night editing), localized support modal, 1-click Scoop copy, fixed `1024px` header & mobile compare-badge wrapping, and eager-loaded first gallery tab.

## 2.4.0 — 2026-12-26

- **Hardware Monitor Brightness (DDC/CI + Laptop WMI):** pure on-demand `dxva2.dll` DDC/CI + late-bound WMI backlight control integrated directly inside the Tray Quick-Flyout with mouse-wheel `±5%` stepping (`0.0%` idle CPU, zero background polling, works even under HDR and Win11 Auto Color Management).
- **Sleep/Wake & `Win+L` Session Unlock Recovery:** added `WM_POWERBROADCAST` and `WTSRegisterSessionNotification` (`WM_WTSSESSION_CHANGE`) handling plus `GammaEngine.OnOsPowerOrSessionResume()` to safely re-apply the active profile if Windows DWM resets the ramp to baseline/linear during sleep or lock — without ever clobbering a foreign calibration.
- **HDR / ACM UX & Quick Windows Display Settings:** added `Display (HDR)` button (`ms-settings:display`) next to Diagnostics in Settings → System and clearer localized guidance when HDR or Win11 ACM blocks SDR LUT writes.
- **Binary Size Reduction (`~40%` smaller EXE):** compressed `app_icon.ico` (`419 KB → 35 KB`) and `tray_icon.ico` (`419 KB → 31 KB`) with PNG-encoded multi-size frames (`16..256 px`).
- **Cleaner Packaging & SDK Project:** removed internal maintainer docs (`CONTRIBUTING.md`, `SECURITY.md`, `BUILD.md`, etc.) from Setup/Portable distributions, added SDK-style `VisioNAT.csproj` (`net48`) for Visual Studio / Rider / VS Code, and launched the official Scoop bucket (`NatOdUa/scoop-bucket`).
- **Website & Media Refresh:** updated `visionat.nat.od.ua` gallery with **Liquid Glass (Win11)** and **Tray Flyout (DDC/CI)** 2× DPR screenshots, refreshed `v2.4.0` promo videos, and synced all 12 languages + GitHub metadata (`7 themes`).

## 2.3.1 — 2026-12-26

- **Native C# Self-Updater (`--apply-update`, zero PowerShell):** replaced the generated `apply_update.ps1` script with an internal pure-C# PKZIP extractor (`DeflateStream` + IEEE CRC-32 + strict root allowlist) and native rollback helper.
- **Real Auto-Rollback on Any Premature Exit:** `Application.ThreadException`, mutex failure, and fatal `Main()` paths now set `Environment.ExitCode = 1`, and `--apply-update` rolls back `.prev` if the updated process exits during startup stabilization regardless of exit code (`0` or non-zero).
- **Preserve Master State Across Updates:** removed `DisableMasterAndPersist()` before launching the updater so `MasterEnabled=true` is kept across upgrades while hardware LUT is still cleanly restored on exit.
- **Resilient Update Checks (TLS 1.2 + GitHub Fallback):** enabled TLS 1.2 in `UpdateCheck.Fetch()` and added a strict HTTPS redirect fallback to `github.com/NatOdUa/VisioNAT/releases/latest` if `visionat.nat.od.ua/updates/stable.txt` is unreachable or compressed.
- **Read-Only Install Folder Fallback & Temp Cleanup:** `Program.StorageDirectory` falls back to `%LOCALAPPDATA%\VisioNAT` when `BaseDirectory` is read-only (e.g. `Program Files`), and startup cleans stale `%TEMP%\VisioNAT_upd_*` folders.
- **Cleaner Packaging & Assets:** removed duplicate `website/assets/screenshots/` copies from Setup and Portable ZIP, removed duplicate `run_v22_dev_tests` step in `Run-FinalChecks.ps1`, and shrunk `website/assets/favicon.ico` from `419 KB` to multi-size `< 15 KB`.
- **Docs Hygiene:** replaced Russian flag emoji in README files with `RU`.

## 2.3.0 — 2026-12-25

- **Lazy external Watchdog (`--watchdog <pid>`) + CLI (`--restore`, `--try <sec>`):** spawned only while LUT boost is active, waits on Win32 `WaitForSingleObject(SYNCHRONIZE)` (`0.0%` CPU), and automatically restores baseline calibration via WAL if the parent process is force-killed.
- **Safe opt-in 1-click Self-Updater:** strict GitHub HTTPS allowlist (`github.com/NatOdUa/VisioNAT/releases/download/v*`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`), `SHA-256` verification against `SHA256SUMS_v<ver>.txt`, `.prev` executable backup, and automatic rollback if the updated build fails to start (installed & portable layouts).
- **Tray Quick-Flyout + Middle-Click Master Toggle + Pause 1 hour:** compact native popup above the taskbar tray with active game presets, gamma slider, `Pause 1h`, `Restore colors`, and `Open window`; middle-click toggles Master with zero global mouse hooks.
- **Night Shield Schedule + Color-Accurate Auto-Pause:** opt-in time-based warmth ramp (auto-pauses when a bound game is focused) and automatic neutral pause for color-critical creative apps (Photoshop, Lightroom, Premiere, After Effects, DaVinci Resolve, Blender, Illustrator, GIMP, Krita, Affinity, Capture One).
- **7th Theme — Liquid Glass (Win11):** native `DwmSetWindowAttribute` (`DWMWA_SYSTEMBACKDROP_TYPE` Mica) on Windows 11 22H2+ with clean Windows 10 fallback.
- **Website & Preset Sharing:** added two-way `GCC:P:WebPreset:...` copy button in `#compare` simulator and honest measured resource benchmarks across docs and `visionat.nat.od.ua`.
- **UI Fix:** fixed preset toolbar `+ New` / `Delete` button overlap on hidden-ancestor layout passes (`LayoutPresetPillsContainer`).
- External acceptance still pending for Windows 10 22H2, mixed-DPI multi-monitor, physical HDR/clone transitions, and live Narrator.

## 2.2.1 — 2026-12-22

- Product rebrand to VisioNAT with preserved v2.2.0 configuration schema, legacy mutex, recovery path, and CLI/executable compatibility aliases.
- Compact and Full modes with custom dark/light titlebars across all dialogs, per-slider reset buttons, zero unnecessary scrollbars across 12 languages, and DPI-aware dialog/OSD layouts.
- Ownership-aware restore, CCD/HDR topology checks, transactional config imports, bounded exit, and preserved WAL recovery evidence.
- Strict full-path executable matching, hotkey conflict detection without silent fallbacks, single-instance activation acknowledgement, and installer downgrade guard.
- Offline in-app Support dialog synced with `tools/support_destinations.json` (14 destinations) and static 12-language website generator.
- Cancellable opt-in update checks with exact official routes (disabled by default; no automatic downloads).
- Open-source documentation, MIT license, GitHub CI/Release workflows, and WinGet manifest templates.
- External acceptance pending for Windows 10 22H2, mixed-DPI multi-monitor, physical HDR/clone transitions, and live Narrator.

## 2.2.0 — NatVision
- Async hardware lane, Smooth Apply, Dark Boost, Night Shield, Calibration Aware, hardware A/B, diagnostic readback, crash recovery and legacy migration. Known limitations: HDR writes unsupported, no guarantee of universal anti-cheat or blocked-driver recovery.
