@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
rem Unique directories and fake hardware. Never pass a personal config or launch real GDI.
set "RUN=dev_build\tests\stage3b_%RANDOM%_%RANDOM%"
mkdir "%RUN%" || exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /out:"%RUN%\Stage3BDpiTests.exe" /target:exe /main:VisioNAT.Tests.Stage3BDpiTests /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\TestRunner.cs tests\Stage3BDpiTests.cs
if errorlevel 1 exit /b 1
"%RUN%\Stage3BDpiTests.exe"
exit /b %errorlevel%
