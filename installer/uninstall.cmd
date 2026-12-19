@echo off
setlocal EnableExtensions
title MailbirdTweaks uninstaller
set "DEST=%LOCALAPPDATA%\MailbirdTweaks"
set "LNKNAME=Mailbird (Tweaked).lnk"

echo.
echo  MailbirdTweaks uninstaller
echo  --------------------------
echo  Mailbird itself is not touched; afterwards just start Mailbird normally.
echo.

tasklist /FI "IMAGENAME eq Mailbird.exe" 2>nul | find /I "Mailbird.exe" >nul
if not errorlevel 1 (
  echo  Mailbird is running. Quit it completely ^(tray icon ^> Exit^), then press any key.
  pause >nul
)

echo  Removing shortcuts
for %%F in (Desktop Programs Startup) do call :removeShortcut %%F

set "DELETEALL="
choice /C YN /N /M " Keep your settings file (mailbird-tweaks.json) for a later reinstall? [Y/N] "
if errorlevel 2 (
  set "DELETEALL=1"
) else (
  for %%X in ("MailbirdTweaks.dll" "Launch Mailbird Tweaked.cmd" "mailbird-tweaks.default.json" "log.txt" "tree.txt") do (
    if exist "%DEST%\%%~X" del /q "%DEST%\%%~X"
  )
  echo  Kept %DEST%\mailbird-tweaks.json
)

echo.
echo  MailbirdTweaks removed.
pause
rem This script may live inside the folder being removed, so delete it after we exit,
rem from a helper whose working directory is elsewhere.
if defined DELETEALL start "" /min /d "%TEMP%" cmd /c "timeout /t 2 /nobreak >nul & rmdir /s /q "%DEST%""
exit /b 0

:removeShortcut
set "MBT_FOLDER=%~1"
set "MBT_NAME=%LNKNAME%"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$p = Join-Path ([Environment]::GetFolderPath($env:MBT_FOLDER)) $env:MBT_NAME; if (Test-Path $p) { Remove-Item $p }"
exit /b 0
