# Troubleshooting
- Colors unchanged: inspect Master toggle, active profile vs editor, selected monitor, HDR / unknown display ID, pending journal, driver readback. Do not force an unsupported write. Check other color utilities, Night Light, GPU control panels and ICC loaders.
- Washed out / clipping: Master OFF, start from neutral, lower gamma/contrast/brightness, use calibration-aware and adjust conservatively. Verify monitor settings. LUT is not hardware backlight.
- Game switches slowly: use diagnostics for native call latency; lower/disable transition. Driver calls cannot be forcibly interrupted safely.
- Colors remain after crash: restart the same build/store, inspect recovery, consent only for matching physical SDR owner. If deferred, reconnect same display or resolve OS/driver calibration. Never delete journals to bypass safety.
- App already running: open tray; exit previous aliases. Do not kill while boost active unless troubleshooting a stuck process with a supervised recovery plan.
- Hotkeys missing: check conflicts, correct focus, global registration and accessibility; keep OSD optional.
- Old icon: verify actual EXE embedding and external compatible ICO, then refresh the specific shortcut; no broad system cleanup needed.
- Bug report: include OS/build, arch, GPU/driver, SDR/HDR, monitor count, exact build hash, expected/actual steps. Redact personal paths, addresses, logs, configuration, serials, tokens and recovery evidence. Never upload full audit archives.
