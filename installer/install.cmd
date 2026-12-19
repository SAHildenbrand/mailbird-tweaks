@echo off
setlocal EnableExtensions
title MailbirdTweaks installer
set "SRC=%~dp0"
set "DEST=%LOCALAPPDATA%\MailbirdTweaks"
set "MB=%LOCALAPPDATA%\MailbirdForWindows\Mailbird.exe"
set "LNKNAME=Mailbird (Tweaked).lnk"

echo.
echo  MailbirdTweaks installer
echo  ------------------------
echo.

if not exist "%MB%" (
  echo  Mailbird 4 for Windows was not found at:
  echo    %MB%
  echo  MailbirdTweaks only works with Mailbird 4 ^(the per-user Windows install^).
  echo.
  pause
  exit /b 1
)
if not exist "%SRC%MailbirdTweaks.dll" (
  echo  MailbirdTweaks.dll is missing next to this script.
  echo  Extract the whole zip first, then run install.cmd from the extracted folder.
  echo.
  pause
  exit /b 1
)

call :waitForMailbirdClosed || exit /b 1

echo  Installing to %DEST%
if not exist "%DEST%" mkdir "%DEST%"
copy /y "%SRC%MailbirdTweaks.dll" "%DEST%\" >nul || goto :copyFailed
copy /y "%SRC%Launch Mailbird Tweaked.cmd" "%DEST%\" >nul || goto :copyFailed
copy /y "%SRC%uninstall.cmd" "%DEST%\" >nul
copy /y "%SRC%mailbird-tweaks.json" "%DEST%\mailbird-tweaks.default.json" >nul
if exist "%DEST%\mailbird-tweaks.json" (
  echo  Keeping your existing settings ^(mailbird-tweaks.json^).
) else (
  copy /y "%SRC%mailbird-tweaks.json" "%DEST%\" >nul
)

echo  Creating "Mailbird (Tweaked)" shortcuts on the Desktop and Start menu
call :shortcut Desktop
call :shortcut Programs

echo.
choice /C YN /N /M " Start Mailbird with tweaks when Windows starts? [Y/N] "
if errorlevel 2 (
  call :removeShortcut Startup
) else (
  call :shortcut Startup
  echo.
  echo  Also turn OFF Mailbird's own "start with Windows" option, otherwise Windows
  echo  opens a copy of Mailbird without the tweaks first.
)

echo.
echo  Done. Start Mailbird with the "Mailbird (Tweaked)" shortcut.
echo    Settings: %DEST%\mailbird-tweaks.json  ^(edit while Mailbird runs^)
echo    Log:      %DEST%\log.txt
echo    Remove:   %DEST%\uninstall.cmd
echo.
pause
exit /b 0

:waitForMailbirdClosed
tasklist /FI "IMAGENAME eq Mailbird.exe" 2>nul | find /I "Mailbird.exe" >nul
if errorlevel 1 exit /b 0
echo  Mailbird is running. Quit it completely ^(right-click the tray icon ^> Exit^),
echo  then press any key to continue.
pause >nul
tasklist /FI "IMAGENAME eq Mailbird.exe" 2>nul | find /I "Mailbird.exe" >nul
if errorlevel 1 exit /b 0
echo  Mailbird is still running - install cancelled.
pause
exit /b 1

:shortcut
set "MBT_FOLDER=%~1"
set "MBT_NAME=%LNKNAME%"
set "MBT_TARGET=%DEST%\Launch Mailbird Tweaked.cmd"
set "MBT_DIR=%DEST%"
set "MBT_ICON=%MB%,0"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$p = Join-Path ([Environment]::GetFolderPath($env:MBT_FOLDER)) $env:MBT_NAME;" ^
  "$s = (New-Object -ComObject WScript.Shell).CreateShortcut($p);" ^
  "$s.TargetPath = $env:MBT_TARGET; $s.WorkingDirectory = $env:MBT_DIR; $s.IconLocation = $env:MBT_ICON;" ^
  "$s.WindowStyle = 7; $s.Description = 'Mailbird with MailbirdTweaks'; $s.Save()"
exit /b 0

:removeShortcut
set "MBT_FOLDER=%~1"
set "MBT_NAME=%LNKNAME%"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$p = Join-Path ([Environment]::GetFolderPath($env:MBT_FOLDER)) $env:MBT_NAME; if (Test-Path $p) { Remove-Item $p }"
exit /b 0

:copyFailed
echo  Copying files failed. Make sure Mailbird is fully closed and try again.
pause
exit /b 1
