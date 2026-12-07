@echo off
setlocal
title Build IDM Pro Tool (WPF Single-File)

set "NO_PAUSE=0"
if /i "%~1"=="--nopause" set "NO_PAUSE=1"
if /i "%~1"=="-nopause" set "NO_PAUSE=1"

cd /d "%~dp0"

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "FW=C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
set "WPF=%FW%\WPF"

echo ========================================================
echo        Building IDM Pro Tool (WPF Single-File)
echo ========================================================
echo.

if not exist "%CSC%" (
    echo [ERROR] .NET Framework 64-bit compiler not found: %CSC%
    if "%NO_PAUSE%"=="0" pause
    exit /b 1
)

echo [1/2] Compiling src\*.cs with embedded app_icon.png ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:x64 /codepage:65001 ^
    /lib:"%WPF%" ^
    /r:System.dll /r:System.Core.dll /r:Microsoft.CSharp.dll /r:System.Xaml.dll ^
    /r:System.Web.Extensions.dll ^
    /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll ^
    /win32icon:src\app.ico ^
    /win32manifest:src\app.manifest ^
    /resource:src\app_icon.png,app_icon.png ^
    /out:IDM_Pro_Tool.exe src\*.cs

if not %ERRORLEVEL% equ 0 (
    echo.
    echo [ERROR] Build failed. See errors above.
    if "%NO_PAUSE%"=="0" pause
    exit /b 1
)

echo [2/2] Build complete: IDM_Pro_Tool.exe (single-file, app_icon.png embedded)
echo.
if "%NO_PAUSE%"=="0" pause
exit /b 0
