@echo off
title MacBook Touch Bar - Installation Tool
setlocal EnableExtensions
chcp 65001 >nul 2>&1

cd /d "%~dp0"

:: Determine the root folder (where TouchBar.exe should be)
set "ROOT_DIR=%~dp0"

:: Check for TouchBar.exe in root
if not exist "%ROOT_DIR%TouchBar.exe" (
    echo [!] TouchBar.exe not found in the installation folder.
    echo [!] Please run this script from the extracted TouchBar-Windows-v*-win64 folder.
    pause
    exit /b 1
)

:: Handle command-line arguments
if "%~1"=="" goto :interactive

:: Command-line mode
if /i "%~1"=="install" goto :install
if /i "%~1"=="repair" goto :install
if /i "%~1"=="fix" goto :install
if /i "%~1"=="uninstall" goto :uninstall
if /i "%~1"=="status" goto :status
if /i "%~1"=="start" goto :start
if /i "%~1"=="restart" goto :restart
if /i "%~1"=="settings" goto :settings

echo [!] Unknown command: %~1
echo Usage: TouchBar.bat [install^|uninstall^|status^|start^|restart^|settings^|autostart]
exit /b 1

:: ============================================================
:: INSTALLATION
:install
echo.
echo [*] Installing/updating TouchBar driver...
echo.

:: Run the PowerShell installer
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%Driver\Manager.ps1" install
goto :eof

:: ============================================================
:: UNINSTALL
:uninstall
echo.
echo [*] Uninstalling TouchBar...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%Driver\Manager.ps1" uninstall
goto :eof

:: ============================================================
:: STATUS CHECK
:status
echo.
echo [*] Checking TouchBar system status...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%Driver\Manager.ps1" status
goto :eof

:: ============================================================
:: START TOUCHBAR
:start
echo.
echo [*] Starting TouchBar...
echo.

:: Stop any existing processes first (to release handles)
tasklist /FI "IMAGENAME eq TouchBar.exe" 2>NUL | find /I "TouchBar.exe" >NUL
if %ERRORLEVEL%==0 (
    taskkill /F /IM TouchBar.exe >NUL 2>&1
    taskkill /F /IM TouchBarSettings.exe >NUL 2>&1
    taskkill /F /IM DFRContentHost.exe >NUL 2>&1
    echo [*] Stopped existing TouchBar processes.
)

:: Start TouchBar.exe
echo [*] Launching TouchBar.exe...
start "" "%ROOT_DIR%TouchBar.exe"

:: Wait 2 seconds and verify
timeout /t 2 >NUL

echo.
echo [*] Verifying TouchBar.exe is running...
tasklist /FI "IMAGENAME eq TouchBar.exe" 2>NUL | find /I "TouchBar.exe" >NUL
if %ERRORLEVEL%==0 (
    echo [OK] TouchBar.exe is running successfully!
) else (
    echo [ERROR] TouchBar.exe failed to start or crashed immediately!
    if exist "%ROOT_DIR%crash.log" (
        echo.
        echo Crash log contents:
        type "%ROOT_DIR%crash.log"
    )
    if exist "%LOCALAPPDATA%\TouchBar\crash.log" (
        echo.
        echo Crash log contents (from %%LOCALAPPDATA%%\TouchBar):
        type "%LOCALAPPDATA%\TouchBar\crash.log"
    )
)

echo.
pause
goto :eof

:: ============================================================
:: RESTART TOUCHBAR
:restart
call :start
goto :eof

:: ============================================================
:: OPEN SETTINGS
:settings
echo.
echo [*] Opening TouchBar Control Center...
echo.
start "" "%ROOT_DIR%TouchBar.exe"
goto :eof

:: ============================================================
:: TOGGLE AUTOSTART
:autostart
echo.
echo [*] Toggling autostart...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%Driver\Manager.ps1" autostart
goto :eof

:: ============================================================
:: INTERACTIVE MENU
:interactive
:menu
cls
echo.
echo ====================================================================
echo                   MacBook Touch Bar Installer v1.0.3
echo ====================================================================
echo.

:: Run diagnostics
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%Driver\Manager.ps1" status

echo.
echo ============================================================
echo  Available Actions:
echo ============================================================
echo   [I] Install / Repair and Start
echo   [S] Start / Restart Touch Bar
echo   [C] Open Control Center (Settings)
echo   [A] Toggle autostart on logon
echo   [U] Uninstall TouchBar completely
echo   [X] Exit
echo.
set /p "choice=Your choice: "

if /i "%choice%"=="i" goto :install
if /i "%choice%"=="s" goto :restart
if /i "%choice%"=="c" goto :settings
if /i "%choice%"=="a" goto :autostart
if /i "%choice%"=="u" goto :uninstall
if /i "%choice%"=="x" echo Goodbye! & exit /b 0

echo Invalid choice. Please try again.
timeout /t 2 >NUL
goto :menu