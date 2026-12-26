@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist rc_build mkdir rc_build
rem Build only; never launch or copy into stable. No DEV define.
set "RELEASE_DEFINES="
:args
if "%~1"=="" goto do_build
if /i "%~1"=="--pmv2-approved" (
  set "RELEASE_DEFINES=%RELEASE_DEFINES% /define:VISIONAT_PMV2_RELEASE"
  shift
  goto args
)
if /i "%~1"=="--public-approved" (
  set "RELEASE_DEFINES=%RELEASE_DEFINES% /define:VISIONAT_PUBLIC_RELEASE"
  shift
  goto args
)
echo Unknown build argument: %~1
exit /b 2
:do_build
"%CSC%" /nologo /codepage:65001 /langversion:5 %RELEASE_DEFINES% /target:winexe /out:rc_build\VisioNAT.exe /platform:anycpu /optimize+ /win32icon:app_icon.ico /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 exit /b 1
copy /y rc_build\VisioNAT.exe rc_build\GameColorControl.exe >nul || exit /b 1
copy /y rc_build\VisioNAT.exe rc_build\NatVision.exe >nul || exit /b 1
copy /y app_icon.ico rc_build\ >nul || exit /b 1
copy /y tray_icon.ico rc_build\ >nul || exit /b 1
echo [SUCCESS] Production-mode RC built in rc_build; no launch or stable changes.
exit /b 0
