# Update checks

Settings → Updates shows the current version, an explicit auto-check opt-in, a manual Check now button, a Get update button when a newer stable version is reported, and website/source links. The Info tab provides the website, repository, Issues, documentation, and offline support details. The UI is localized in all 12 product languages. Ukrainian UI code `UA` selects website `/uk/`.

- Default: no network check. Consent is stored separately from the game profiles, in `profiles.ini.updates` beside the portable/installed app (DEV: `profiles.dev.ini.updates`). Importing an INI cannot enable it. The file can be backed up alongside settings if desired; do not distribute it in release archives. A settings write failure disables auto checks for the current run and displays a warning; verify the toggle after restart if persistence was unsuccessful.
- If enabled, first check approximately 30 s after application Show; later checks no more often than every 24 h during that process (the cadence is per session, not persisted across restarts). Enabling in an already running session schedules a check shortly thereafter. Manual checks remain available when auto checks are off. Only one check runs at a time; turning off cancels the active request and discards its result (already transmitted bytes cannot be recalled). No automatic retry storm; manually retry if unavailable.
- An update notification is non-modal and offered when the main application is foreground, no advanced preview or recovery UI active. Settings always show the last available result during the run. Never steal game focus or touch LUT/restore state. There is no silent install, direct binary retrieval or process launch assigned by the server. The user presses Get update to open the fixed, language-matched official download page in the default browser.
- Network: a GET to the fixed configured HTTPS update endpoint, no redirects, no credentials, no POST, no telemetry identifiers or local profiles. A generic User-Agent identifies the update protocol, not a device or user. Normal web server access logs may contain IP/request time. Platform TLS validation remains enabled. The response uses `text/plain` and at most 256 ASCII bytes; request/read timeouts plus a 12 s abort watchdog. The updater does not modify global certificate or TLS configuration. TLS/DNS/proxy failures are shown as check failure, not as “up to date”.
- New version is compared numerically, strictly three non-negative decimal components (up to five digits each, no leading zero). Only stable versions; no prerelease, downgrade, URL, command, JSON/HTML or arbitrary file name. An unpublished manifest returns “Unavailable”. `PublicEndpointsEnabled` is enabled in official release builds compiled with `--public-approved` (`build_windows.bat --public-approved`); default local dev builds keep it disabled until explicitly opted in. Automatic checking always defaults to OFF.

## Official endpoints

- Official website: `https://visionat.nat.od.ua/`
- Repository: `https://github.com/NatOdUa/VisioNAT`
- Releases & Downloads: `https://github.com/NatOdUa/VisioNAT/releases`
- Issues: `https://github.com/NatOdUa/VisioNAT/issues`
- Update manifest: `https://visionat.nat.od.ua/updates/stable.txt`

Manifest (ASCII, no BOM):

```text
VISIONAT-UPDATE-1
stable=none
```

Only after a verified approved stable version is actually available, replace `none` with its exact version (e.g. `2.4.0`). The manifest does not contain a URL, hash or command. The site shows SHA-256 for verified public artifacts. Update checks are informational; users choose and verify the download. Do not use a checksum from the same server as a substitute for a code signature.

## Opt-in 1-click self-updater (v2.3.1+ native C#)

When a newer stable version is detected, Settings → System → Updates offers an explicit **Update Now** button (opt-in user click only). It fetches `SHA256SUMS_v<ver>.txt` and the matching asset strictly from allowlisted GitHub HTTPS hosts (`github.com/NatOdUa/VisioNAT/releases/download/v*`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`), verifies `SHA-256`, uses a pure-C# native `--apply-update` helper (zero PowerShell), creates a `.prev` backup, applies the update (installed or portable layout without overwriting `profiles.ini`), preserves `MasterEnabled` across upgrades, and automatically rolls back if the new binary exits prematurely (code `0` or non-zero). Update checks enable TLS 1.2 and fall back strictly to `github.com/NatOdUa/VisioNAT/releases/latest` if the primary manifest is unreachable. No unattended background downloads occur.
