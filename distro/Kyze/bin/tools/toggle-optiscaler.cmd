@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\toggle-feature.ps1" optiscaler
pause
