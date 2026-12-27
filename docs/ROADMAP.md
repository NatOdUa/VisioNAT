# Roadmap

## 2.4.1–2.4.2 Opt-in DDC/CI brightness+contrast, wheel gestures & first-run polish
- `HardwareBrightnessEnabled` & `AudioFeedbackEnabled` OFF by default (`0%` conflict with Twinkle Tray, silent hotkeys).
- Hardware DDC/CI Contrast + Twinkle-style wheel gestures inside Tray Quick-Flyout (Wheel = Brightness `±5%`, `Ctrl+Wheel` = Contrast `±5%`, zero global hooks).
- Fixed legacy percentage gamma migration (`30..300 → /100.0`), `GameScanner` `.exe` deduplication & junk filtering.
- System UI language auto-detection (12 locales), **Tokyo Night** default theme, gentle **`Day`** default preset on auto-scan, `⚠` missing/unbound `.exe` warnings.
- Website `#scenarios` (dark games incl. *Escape from Tarkov*, aging-lamp projectors, older monitors, night work), `nat.od.ua` + `info@nat.od.ua` footer, full 7-width (`280–1280 px`) layout verification.

## 2.4.0 Hardware DDC/CI brightness, Sleep/Win+L resilience & Scoop bucket
- Pure on-demand `dxva2.dll` DDC/CI + laptop WMI hardware monitor brightness inside Tray Quick-Flyout (`±5%` mouse wheel, `0%` idle CPU, works in HDR/ACM).
- `WM_POWERBROADCAST` + `WM_WTSSESSION_CHANGE` (`Win+L`) auto-reapply via `GammaEngine.OnOsPowerOrSessionResume()`.
- `Display (HDR)` quick button (`ms-settings:display`) and localized HDR/ACM guidance.
- PNG-compressed multi-size icons (`~40%` smaller EXE), SDK-style `VisioNAT.csproj`, cleaner user-facing packages, live `NatOdUa/scoop-bucket`, refreshed 2× DPR screenshots & `v2.4.0` promo videos.

## 2.3.1 Native C# updater, rollback hardening & resilient update checks
- Replaced PowerShell updater helper with native C# `--apply-update` + pure-C# PKZIP extractor (`DeflateStream` + CRC-32 + allowlist).
- Preserved `MasterEnabled` across updates, true `.prev` rollback on any premature exit (`0` or non-zero), TLS 1.2 + GitHub fallback, read-only install folder fallback.

## 2.3.0 Watchdog, 1-click updater, tray flyout, Night Shield schedule & Liquid Glass
- Lazy external Watchdog (`--watchdog <pid>`) + CLI (`--restore`, `--try <sec>`).
- Opt-in 1-click Self-Updater with strict GitHub HTTPS allowlist, `SHA-256` verification, `.prev` backup, and auto-rollback.
- Tray Quick-Flyout, middle-click Master toggle, Pause 1 hour, Night Shield schedule, Color-Accurate Auto-Pause.
- 7th theme: Liquid Glass (Win11 DWM Mica) with Win10 fallback.
- Two-way `GCC:P:` preset export in website `#compare` simulator and measured resource benchmarks.

## 2.2.1 Safety, UI, lifecycle & open-source release
VisioNAT branding with preserved v2.2.0 schema and legacy compatibility aliases; ownership enforcement, strict configuration transactions, compact/full UI, DPI-aware dialogs, offline Support dialog, accessibility and lifecycle improvements; Portable ZIP + Inno Setup installer; static 12-language website generator. External acceptance remains open for Windows 10 22H2, mixed-DPI multi-monitor, physical HDR/clone transitions, and live Narrator.

## Next Windows release
P1: read-only support bundle exporter with redaction, verified per-app profiles and clear hardware capabilities, CLI through single owner, DDC/CI separate opt-in (physical brightness, not LUT). Better presets, schedule and hotkeys as requested. Signed builds when available. No unannounced background downloads or server requirement.

## Platform prototypes
Linux X11 read-only first, then reversible GDI-equivalent backend; one supported Wayland compositor at a time. Steam Deck Desktop before Game Mode. macOS read-only CoreGraphics/identity; Intel and Apple Silicon test machines; native menubar or cross-platform host, signed/notarized DMG. Do not advertise builds until testable. No console-wide modification project. Mobile remote optional, only if desktop API exists.
