@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist rc_build\tests mkdir rc_build\tests
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /target:exe /main:VisioNAT.Tests.V220ReleaseTests /out:rc_build\tests\ReleaseTests_DEV.exe /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\V220ReleaseTests.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /target:exe /main:VisioNAT.Tests.V220ReleaseTests /out:rc_build\tests\ReleaseTests_PROD.exe /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\V220ReleaseTests.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /target:exe /main:VisioNAT.Tests.RcLutProbe /out:rc_build\tests\RcLutProbe.exe /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\RcLutProbe.cs
if errorlevel 1 exit /b 1
rc_build\tests\ReleaseTests_DEV.exe "%~dp0fixtures"
if errorlevel 1 exit /b 1
rc_build\tests\ReleaseTests_PROD.exe "%~dp0fixtures"
if errorlevel 1 exit /b 1
exit /b 0
