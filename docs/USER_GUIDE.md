# User guide / Настройка VisioNAT

## First run & modes
Start in Simple mode; select the display or automatic game screen, select a game and preset, adjust the three sliders. Master OFF shows a preview only. Enable only on a supported, verified SDR display; if the status indicates pending recovery, resolve it first. Restore colors stays accessible in the compact footer. Full mode exposes the LUT graph, advanced preset editor, complete settings, profile paths and hotkeys. Switching modes does not change color settings. The Info tab contains version, license, support links and sanitized diagnostic text; review the text before sharing. Close other gamma/ICC/Night Light controllers during diagnosis and keep desktop boost and OSD off initially.

For the advanced Preserve calibration option, enable it if the original display ramp should be composed with the requested adjustments. Existing profiles keep their original option; restoring the captured original ramp is a separate operation. HDR and ambiguous cloned outputs are intentionally blocked, not silently supported. On DPI changes during physical A/B preview, the preview is cancelled for safety. Use keyboard Tab/Shift+Tab, arrows on sliders and Space on custom toggles; Enter/Esc confirm/dismiss input dialogs. Real screen-reader verification is part of the native release gate.

## Profiles & automation
Choose a game or application from the dropdown. `+ Active` selects the next foreground app; `+ File (.exe)` adds an executable; Auto-Scan detects known installed games. The desktop profile is protected. Choose an existing preset or New, edit and Save Preset. Reset 1.0 returns editor controls to neutral; Master OFF requests actual original calibration. Auto-switch applies the focused matched app profile. Auto-restore restores normal desktop colors on leaving; leave enabled. Allow desktop boost enables deliberate desktop effects; off is safest. Monitor Target: Game Screen Only (Auto) or All Displays. Game-screen selection follows the window; no promise of per-window filtering when on same monitor. All-screen mode is subject to confirmed identity/SDR on each output.

## Main controls
| Setting | Meaning / recommended starting point |
|---|---|
| Gamma | 0.50–2.50 in UI, 1.00 neutral. Higher typically lifts midtones; start around 1.10–1.20 and adjust gradually. |
| Brightness | 0–100, 50 neutral. Software offset, not physical backlight. Extreme settings lose detail. |
| Contrast | 0–100, 50 neutral. Too high/low can clip or flatten details. |
| Linear | Classical contrast applied to gamma curve. |
| S-Curve | Symmetric nonlinear contrast; not a magic night-vision filter. |
| LUT graph | Shows mathematical output, not a measured display appearance. |

## Advanced preset (`...` / Advanced)
Dark Boost strength 0–100%, cutoff 25–50%; strength 0 is neutral, cutoff default 40. Lifts part of the low tonal range. Night Shield relative Kelvin 4500–6500; 6500 neutral, lower warms the image, not a calibrated absolute white point. Smooth Apply 0–500 ms: 0 off; e.g. 150–300 ms, measured driver timing may vary. Calibration Aware combines requested correction with the captured monitor baseline; it is not complete ICC management. Neutral defaults preserve legacy behavior. Parameters belong to each preset, not Settings global keys. Save commits editor values; Cancel leaves old preset. Software A/B graph is not a hardware screenshot.

## Hardware A/B
A requests the original baseline; B applies a temporary test on the editor monitor. Lease 8 s; changing settings, losing focus or moving monitor cancels it. Save is separate. A blocked driver may delay physical restore. If restoration unverified, stop new operations and check recovery. HDR and unknown identity are rejected. Do not force hardware if unavailable.

## Hotkeys (defaults, configurable)
| Shortcut | Action |
|---|---|
| Ctrl+F10 | Master toggle |
| Ctrl+Shift+F10 | Next preset |
| Ctrl+F11 / F12 | Gamma down/up |
| Ctrl+Shift+F11 / F12 | Contrast down/up |
| Ctrl+Alt+Shift+F11 / F12 | Brightness down/up |

Assign in Settings, Esc cancels. Resolve collisions with games/other apps. GammaStep default 0.02. Hotkey behavior is driven by active profile, not arbitrary editor state. Optional in-game OSD is a separate overlay; keep off unless desired and allowed by the game. Audio feedback and volume are local, optional. Themes/opacity (30–100%) and language are UI controls, not color correction. Start with Windows adds a current-user autostart command, disabled by default. `-minimized` starts to tray.

## Diagnostics (read-only)
Open Hardware diagnostics in Settings. Select output, refresh actual ramp, inspect SDR/HDR, ownership/availability, latency, baseline/requested/observed RGB. Historical last boost is a cached snapshot, not live readback. CSV has 256 sample rows + header; still inspect exports before sharing. Readback does not prove actual emitted light or visual color accuracy. Software screenshots often omit hardware LUT effects.

## Recovery and exit
Master OFF restores captured calibration without smooth animation. Tray Exit performs restore and reports failure if unverified. Startup journal under `%LOCALAPPDATA%\GameColorControl\recovery`; DEV separate. On matching pending evidence choose Restore colors or Keep current. Restore revalidates owner/SDR/readback. Missing/HDR monitor defers; externally changed colors are not overwritten. Unresolved evidence blocks further boost. Do not manually delete or move journals. For hardware failure use OS/driver calibration recovery and seek support.

## Profiles backup, sharing and format
Use Backup/Restore in Settings. Share copies a preset code; import reads the clipboard; check values before applying. Legacy code prefix `GCC:P:` preserved. Keep original INI separately. Four fields `gamma,brightness,contrast,curveMode`; optional five-field suffix `shadowStrength,shadowCutoff,kelvin,transitionMs,preserve(0/1)`. No hand editing while the app is running. Donation fields in old INI are legacy personal values, not authoritative project payment details in v2.2.1.

## Updates and links
In Settings → Updates the version is shown. Automatic checking is optional and off by default. “Check now” works independently of the toggle; a new stable release enables the download button. It opens the official localized download page; no unattended install. Close the running version normally before installing a newer one; back up profiles and do not overwrite an unresolved recovery journal. See [Updates](UPDATES.md).

## Support
The Info tab in either mode contains project information and support, including website, source, issue reporting, documentation and offline project support details. The support page is localized; financial support is optional.
