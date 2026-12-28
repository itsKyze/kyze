@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\check-requirements.ps1"
pause
