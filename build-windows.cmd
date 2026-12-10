@echo off
rem Builds the native inventory app for Windows 7 and up (32-bit image).
rem Needs the .NET SDK 8 or newer - Visual Studio is not required.
setlocal
set "ROOT=%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo  .NET SDK not found. Install it once with:  winget install Microsoft.DotNet.SDK.8
  goto :eof
)
echo  building I-Menu Inventory - .NET Framework 4.8, 32-bit...
dotnet publish "%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj" -f net48 -c Release -o "%ROOT%dist\IMenuInventory"
if errorlevel 1 (
  echo  build failed - the lines above say why.
  goto :eof
)
echo.
echo  Done. Run it from:
echo    %ROOT%dist\IMenuInventory\IMenuInventory.exe

rem desktop shortcut, only if it is not there yet (per-user desktop, no admin)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$l=Join-Path ([Environment]::GetFolderPath('Desktop')) 'IMenu Inventory.lnk'; if(-not (Test-Path $l)){ $e=(Resolve-Path '%ROOT%dist\IMenuInventory\IMenuInventory.exe').Path; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($l); $s.TargetPath=$e; $s.WorkingDirectory=Split-Path $e; $s.IconLocation=$e+',0'; $s.Save(); 'shortcut created on the desktop' } else { 'shortcut already on the desktop' }"
