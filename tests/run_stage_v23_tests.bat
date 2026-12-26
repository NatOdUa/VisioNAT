@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
set "RUN=dev_build\tests\v23_%RANDOM%_%RANDOM%"
mkdir "%RUN%" || exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /out:"%RUN%\StageV23Tests.exe" /target:exe /main:VisioNAT.Tests.StageV23Tests /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Accessibility.dll src\*.cs tests\StageV23Tests.cs
if errorlevel 1 exit /b 1
"%RUN%\StageV23Tests.exe"
exit /b %errorlevel%
