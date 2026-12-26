@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0"
set "GRIDIRONARR_REVISION=29a993933328b59c24df1be1b8b58730e9c8e79e"
set "Sonarr__Server__BindAddress=localhost"
set "Sonarr__Log__AnalyticsEnabled=false"
set "Sonarr__Auth__Method=Forms"
set "Sonarr__Auth__Required=Enabled"
set "Sonarr__Update__Automatically=false"

rem Give each numbered preview its own profile. Relaunches reuse only that preview.
set "GRIDIRONARR_PREVIEW=6"
set "GRIDIRONARR_DATA=%LOCALAPPDATA%\GridironarrPreview-%GRIDIRONARR_PREVIEW%"
set "GRIDIRONARR_API_KEY_FILE=%GRIDIRONARR_DATA%\nflmeta-api-key"

if not exist "%GRIDIRONARR_DATA%" mkdir "%GRIDIRONARR_DATA%"

echo Starting Gridironarr Preview...
echo Your preview settings are stored in:
echo "%GRIDIRONARR_DATA%"
echo.
echo Choose your web port in the Gridironarr window.

start "Gridironarr Preview" "%~dp0Gridironarr.exe" /data="%GRIDIRONARR_DATA%"

endlocal
