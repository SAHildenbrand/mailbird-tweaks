@echo off
rem Starts Mailbird with MailbirdTweaks loaded. Only processes started from here get the hook;
rem nothing in Mailbird's own files is changed.
set "MB=%LOCALAPPDATA%\MailbirdForWindows\Mailbird.exe"

rem Apply a pending update (MailbirdTweaks.new.dll) while Mailbird isn't running to lock the DLL.
if exist "%~dp0MailbirdTweaks.new.dll" (
  tasklist /FI "IMAGENAME eq Mailbird.exe" 2>nul | find /I "Mailbird.exe" >nul || move /y "%~dp0MailbirdTweaks.new.dll" "%~dp0MailbirdTweaks.dll" >nul
)

if exist "%~dp0MailbirdTweaks.dll" set "DOTNET_STARTUP_HOOKS=%~dp0MailbirdTweaks.dll"
start "" "%MB%" %*
