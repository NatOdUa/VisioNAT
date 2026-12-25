# Windows package manager plan
After public repo (`https://github.com/NatOdUa/VisioNAT`), verified stable HTTPS assets and SHA-256:
- **WinGet:** Singleton manifest (`ManifestVersion: 1.6.0`) is maintained in `packaging/winget/NatOdUa.VisioNAT.yaml` (`InstallerSha256` UPPERCASE). Validate with `winget validate` and submit a PR to `microsoft/winget-pkgs` when ready.
- **Scoop:** Manifest is maintained in `packaging/scoop/visionat.json` (SHA-256 lowercase, `checkver: "github"`, `autoupdate`, `homepage` points to the GitHub repository URL).
Test setup silent install, upgrade/uninstall preserves user profiles and no launch/hardware writes. Do not claim x86/ARM support solely from AnyCPU. Avoid homegrown unsigned auto-update.
