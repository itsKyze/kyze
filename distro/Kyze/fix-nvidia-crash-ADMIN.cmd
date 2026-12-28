@echo off
rem Fix 0x887A0005 (Device Removed): sets NVIDIA shader heap to 1024 MiB. Run once as Administrator.
net session >nul 2>&1
if errorlevel 1 (
    echo Right-click this file and select "Run as administrator".
    pause
    exit /b 1
)
set "KYZE_EXE=%~dp0engine\kyze.exe"
if not exist "%KYZE_EXE%" set "KYZE_EXE=%~dp0bin\kyze.exe"
"%KYZE_EXE%" nvprofile
echo.
echo Current NVIDIA shader heap profile:
"%KYZE_EXE%" nvprofile
echo.
echo Done. You can now launch KyzeLauncher.exe or kyze.cmd normally.
pause
