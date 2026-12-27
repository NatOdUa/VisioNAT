@echo off
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
echo ==============================================
echo Compiling and Running VisioNAT Test Suite...
echo ==============================================
"%CSC%" /codepage:65001 /out:tests\TestRunner.exe /target:exe /main:VisioNAT.Tests.TestRunner /r:System.Windows.Forms.dll /r:Accessibility.dll /r:System.Drawing.dll src\*.cs tests\TestRunner.cs
if errorlevel 1 (
    echo [ERROR] Test suite compilation failed!
    exit /b 1
)
tests\TestRunner.exe
