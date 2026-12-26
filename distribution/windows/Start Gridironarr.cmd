@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0"
set "GRIDIRONARR_REVISION=29a993933328b59c24df1be1b8b58730e9c8e79e"
set "Sonarr__Server__BindAddress=localhost"
set "Sonarr__Log__AnalyticsEnabled=false"
set "Sonarr__Auth__Method=Forms"
set "Sonarr__Auth__Required=Enabled"
set "Sonarr__Update__Automatically=false"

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
