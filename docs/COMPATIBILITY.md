# Compatibility matrix (evidence, not marketing)

| Platform | Status | Required gate |
|---|---|---|
| Windows 11 x64, SDR | Verified on 1- and 2-display SDR setups (100% DPI); mixed-DPI/PMv2 external gate pending | Real display, tray, profiles, hotkeys, A/B, crash recovery |
| Windows 10 22H2 x64 | Expected feasible; final native Windows 10 test pending | Native installation with .NET 4.8, GPU/driver, HDR detection fail-closed, legacy themes/tray |
| Windows x86 / ARM64 | Not verified | PE/CLR architecture & actual native ABI, structure layout, hotkeys and hardware; no claim based on AnyCPU alone |
| Windows 7/8.1 | Not supported | EOL, not a priority |
| Linux X11 | Planned research | XRandR read/write gamma per CRTC, owner and topology, XDG paths |
| Wayland wlroots | Planned research | wlr-gamma-control, exclusive ownership, no baseline read unless available; compositor restore behavior |
| KDE/GNOME Wayland | Planned research | separate supported compositor/ICC/DBus APIs; no blanket Wayland support |
| Steam Deck | Research desktop mode first | Gamescope gaming mode separate; test real SteamOS hardware |
| macOS Intel / ARM | Research | CoreGraphics gamma table, display-specific limitations, Intel and Apple Silicon tests, native packaging |
| Android / iOS / consoles | Not supported | possible future remote control for desktop only; no global color modification promise |

Win10 general 22H2 support ended 2025-10-14, with separate ESU/LTSC terms. App compatibility does not change OS security status. Virtual machines useful for UI/builds, not proof of hardware LUT or HDR behavior. Test discrete NVIDIA, AMD and Intel, laptop hybrid graphics, external displays, RDP, suspend/resume, hotplug, scaling and conflicting calibration owners. Do not bypass unknown HDR/ID for compatibility. Windows 11 HDR remains intentionally unsupported for writes.
