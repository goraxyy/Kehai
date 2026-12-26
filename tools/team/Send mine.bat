@echo off
rem Double-click me (tools/team/README.md).
cd /d "%~dp0..\.."
where py >nul 2>nul
if errorlevel 1 (python -I tools\team\team.py send) else (py -3 -I tools\team\team.py send)
echo.
pause
