@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
set "RUN=dev_build\tests\stage3_%RANDOM%_%RANDOM%"
mkdir "%RUN%" || exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /target:exe /out:"%RUN%\Stage3LifecycleTests.exe" /main:VisioNAT.Tests.Stage3LifecycleTests /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\Stage3LifecycleTests.cs
if errorlevel 1 exit /b 1
"%RUN%\Stage3LifecycleTests.exe"
exit /b %errorlevel%
