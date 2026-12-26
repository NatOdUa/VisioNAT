# Roadmap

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
