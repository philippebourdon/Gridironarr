@echo off
setlocal

set "GRIDIRONARR_DATA=%LOCALAPPDATA%\GridironarrPreview"
set "GRIDIRONARR_API_KEY_FILE=%GRIDIRONARR_DATA%\nflmeta-api-key"

if not exist "%GRIDIRONARR_DATA%" mkdir "%GRIDIRONARR_DATA%"

echo Starting Gridironarr Preview...
echo Your preview settings are stored in:
echo %GRIDIRONARR_DATA%
echo.
echo Gridironarr will open http://localhost:9191 in your browser.

start "Gridironarr Preview" "%~dp0Gridironarr.exe" /data="%GRIDIRONARR_DATA%"

endlocal
