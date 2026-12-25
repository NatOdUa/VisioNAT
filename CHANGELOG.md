# Changelog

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
