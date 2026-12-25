# Build from source

Windows: use .NET Framework 4.8/4.8.1 and the C# compiler located in the Windows Framework64 or Framework directory. Existing implementation: C# 5 / WinForms / Win32 GDI; `anycpu` is a CLR build setting, not a cross-platform build. Use an isolated checkout with writable output.

```bat
build_windows.bat
tests\run_v22_dev_tests.bat
tests\run_v220_rc_tests.bat
tests\run_project_info_tests.bat
```

Production builds go to `rc_build/VisioNAT.exe`, plus internal compatibility copies `NatVision.exe` and `GameColorControl.exe`; these are identical binaries kept for legacy shortcuts/scripts. Pass `--public-approved` (`build_windows.bat --public-approved`) to enable official website/repository/update endpoints. DEV uses `dev_build/VisioNAT_DEV.exe` with separate profile/log/journal paths and shared mutex. Build scripts do not start the GUI, touch production folders, or code-sign executables.

Release packaging: `powershell -NoProfile -File packaging\windows\Package-Portable.ps1 -OutputDirectory <staging directory>` after compilation. The Windows installer requires Inno Setup 6 (`packaging\windows\VisioNAT.iss`). Test sources live in `tests/`, synthetic configs in `tests/fixtures/`. `tests\build_v22_diagnostics_tools.bat` compiles `LiveHardwareVerification.exe`; live GDI requires explicit `--live-gdi`, a supervised physical display, no concurrent instance, and baseline restore checks. Never run live GDI from CI or automatically after installation.

CI: GitHub Actions runs Windows builds and all offline test suites on pushes/PRs and builds release artifacts on `v*` tags (with `--public-approved`). Always inspect output and SHA-256 checksums before publishing.
