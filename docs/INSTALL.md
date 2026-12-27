# Installation, upgrade, removal / Установка

## Windows portable ZIP
1. Obtain ZIP from the official Releases page (`https://github.com/NatOdUa/VisioNAT/releases`); verify its SHA-256 against `SHA256SUMS_v2.4.0.txt`. PowerShell: `Get-FileHash -Algorithm SHA256 -LiteralPath .\VisioNAT-2.4.0-windows-portable.zip`.
2. Exit all NatVision / GameColorControl / VisioNAT instances via tray Exit; wait for restore. If pending recovery exists, resolve it first.
3. Extract to a writable, dedicated folder (e.g. a folder under your user profile, not Program Files). Keep the old directory as rollback. Never overlay the tagged archive.
4. First launch can create `profiles.ini` in the executable directory. .NET Framework 4.8/4.8.1 is required. Do not disable Windows security warnings or install from unofficial mirrors. Unsigned binaries may trigger reputation warnings; verify publisher/hash or build yourself.
5. Launch `VisioNAT.exe`; for minimize on launch use `-minimized`. Only one instance across legacy and new names. No mandatory admin step for normal use; display drivers can reject operations.
6. For uninstall, turn Master OFF, Exit, ensure original calibration, disable Start with Windows via Settings, then remove only the program directory if desired. Retain a backup of profiles; never delete unresolved recovery evidence.

## Existing NatVision v2.0–2.2.0
Copy only your valid `profiles.ini` and optional known-good `.bak` from old folder to the new writable folder while both are closed. For old schemas first successful save preserves exact `.pre-v220`. VisioNAT v2.4.0 keeps the schema at 2.2.0; old names are accepted as compatibility aliases, and shared mutex, startup registry value, broadcast and recovery paths remain unchanged. Keep old program, config and original archive. Do not use newly migrated profiles in pre-2.2 versions. Avoid parallel autostart shortcuts. No public archive includes personal config.

## Installation options
- Native Windows portable ZIP and per-user Setup EXE (`VisioNAT-2.4.0-windows-setup.exe`).
- Scoop live bucket: `scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket` then `scoop install natodua/visionat` (`checkver: "github"`, `autoupdate`).
- WinGet singleton manifest (`NatOdUa.VisioNAT`, ManifestVersion 1.6.0) is ready in `packaging/winget/NatOdUa.VisioNAT.yaml` (submission to `microsoft/winget-pkgs` pending).
- Chocolatey/Microsoft Store: optional future options. Opt-in 1-click native C# updater (`--apply-update`) is available inside Settings → System → Updates.


## Upgrade and rollback

Close VisioNAT via Exit and wait for confirmed color restoration. Back up the profile INI and keep recovery records in place. Do not install over a different portable folder. Setup refuses a higher existing PE version or an unreadable existing executable. Optional desktop shortcut is unchecked; setup does not launch the app. Uninstall preserves profiles and recovery evidence and deletes only a matching autostart entry. For rollback after a release, use a separate backed-up directory and restore its matching configuration only after safe exit; do not force an in-place downgrade.

Release binaries are currently unsigned. Verify the SHA-256 checksum on the official release page, report unexpected warnings, and do not disable Windows security. A genuine Authenticode certificate is needed before claiming a signed build.
