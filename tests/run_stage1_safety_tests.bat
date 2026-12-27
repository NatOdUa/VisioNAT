@echo off
setlocal
cd /d "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist dev_build\tests mkdir dev_build\tests
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:NATVISION_DEV /out:dev_build\tests\Stage1SafetyTests.exe /target:exe /main:VisioNAT.Tests.Stage1SafetyTests /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\TestRunner.cs tests\Stage1SafetyTests.cs
if errorlevel 1 exit /b 1
dev_build\tests\Stage1SafetyTests.exe
exit /b %errorlevel%
