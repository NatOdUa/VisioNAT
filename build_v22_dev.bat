@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist dev_build mkdir dev_build
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /target:winexe /out:dev_build\VisioNAT_DEV.exe /platform:anycpu /optimize+ /win32icon:app_icon.ico /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 exit /b 1
copy /y app_icon.ico dev_build\ >nul
copy /y tray_icon.ico dev_build\ >nul
echo [SUCCESS] DEV build only. No stable executable or INI copied.
