@echo off
rem Kyze - GTX 16 / DXR 1.0 (Xbox Series S)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0bin\launch-kyze.ps1" -SeriesS %*
pause
