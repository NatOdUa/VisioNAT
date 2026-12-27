@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
set "RUN=dev_build\tests\final_%RANDOM%_%RANDOM%"
mkdir "%RUN%" || exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /out:"%RUN%\StageFinalTests.exe" /target:exe /main:VisioNAT.Tests.StageFinalTests /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Accessibility.dll src\*.cs tests\StageFinalTests.cs
if errorlevel 1 exit /b 1
"%RUN%\StageFinalTests.exe"
exit /b %errorlevel%
