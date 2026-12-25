# Third-Party Notices & Intellectual Property Review

## 1. Overview
This document records the intellectual property and third-party dependency review for VisioNAT v2.2.1.
The review was completed in preparation for open-source distribution under the MIT License.

Status: **CLOSED / VERIFIED CLEAN**

## 2. Core Application & Sources
- **Source Code**: All C# application logic, GDI gamma calibration algorithms (S-Curve, Dark Boost, Night Shield, Calibration-Aware, Smooth Transitions), WAL crash-recovery journal, and INI configuration management are original works authored by NAT (nertyog).
- **Dependencies**: No external commercial, copyleft (GPL/LGPL/AGPL), or proprietary binary libraries are bundled in the application. VisioNAT links solely against standard Windows OS APIs (`gdi32.dll`, `user32.dll`, `kernel32.dll`) and standard Microsoft .NET Framework 4.8 runtime assemblies.
- **Competitor Code**: No competitor code or proprietary third-party shaders are present.

## 3. Visual Assets & Branding
- **Logo & Icons**: The VisioNAT application icon (`app_icon.ico`, `tray_icon.ico`) and website logo (`assets/logo.svg`) are unique original designs created specifically for the project, featuring clean geometric monitor-and-eye motif rendered in 20 standard ICO frame sizes (16x16 to 256x256 in 32-bit DIB/PNG format).
- **Fonts**: The application interface relies on Microsoft Windows system fonts (`Segoe UI`). No copyrighted font binaries are bundled or redistributed.

## 4. Build Tooling & Installer
- **Windows Installer**: Built using Inno Setup 6 (developed by Jordan Russell and Martijn Laan). Inno Setup is free software with a permissive BSD-like license that expressly permits distribution of installers for open-source and commercial applications.
- **Static Site Tools**: Static website generator scripts use Python standard libraries and permissive open-source packages (`qrcode`, `pillow`, `beautifulsoup4`) solely as build-time dependencies; none are redistributed with the client application.

## 5. Licensing Compatibility
The codebase has been verified clean of license conflicts and is fully compatible with the permissive MIT License terms set forth in [LICENSE](LICENSE).
