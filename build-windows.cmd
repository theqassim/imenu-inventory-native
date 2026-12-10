@echo off
rem Builds the native inventory app for Windows 7 and up (32-bit image).
rem Needs the .NET SDK 8 or newer - Visual Studio is not required.
setlocal
set "ROOT=%~dp0"
set "OUT=%ROOT%dist\IMenuInventory"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo  .NET SDK not found. Install it once with:  winget install Microsoft.DotNet.SDK.8
  goto :eof
)
echo  building I-Menu Inventory - .NET Framework 4.8, 32-bit...
dotnet publish "%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj" -f net48 -c Release -o "%OUT%"
if errorlevel 1 (
  echo  build failed - the lines above say why.
  goto :eof
)

rem the native SQLite driver has to sit beside the exe, in x86\ (and x64\) -
rem without it the pull from the cashier dies with "module could not be found"
if not exist "%OUT%\x86\SQLite.Interop.dll" goto :nointerop
if not exist "%OUT%\x64\SQLite.Interop.dll" goto :nointerop

echo.
echo  Done. In %OUT% you should see:
echo    IMenuInventory.exe        the program itself
echo    x86\SQLite.Interop.dll    the 32-bit database driver - the one it loads
echo    x64\SQLite.Interop.dll    the 64-bit one
echo    System.Data.SQLite.dll    the managed driver
for %%f in ("%OUT%\IMenuInventory.exe") do echo.
for %%f in ("%OUT%\IMenuInventory.exe") do echo  built: %%~ff  (%%~tf)
echo.
echo  Run it from:  %OUT%\IMenuInventory.exe

rem desktop shortcut: create it, and point an old one at the exe we just built
powershell -NoProfile -ExecutionPolicy Bypass -Command "$exe=(Resolve-Path '%OUT%\IMenuInventory.exe').Path; $l=Join-Path ([Environment]::GetFolderPath('Desktop')) 'IMenu Inventory.lnk'; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($l); $s.TargetPath=$exe; $s.WorkingDirectory=Split-Path $exe; $s.IconLocation=$exe+',0'; $s.Description='I-Menu Inventory'; $s.Save(); 'shortcut -> ' + $exe"
goto :eof

:nointerop
echo.
echo  BUILD PROBLEM: the SQLite driver is missing from
echo    %OUT%
echo  expected: %OUT%\x86\SQLite.Interop.dll
echo  expected: %OUT%\x64\SQLite.Interop.dll
echo  Without it the pull from the cashier cannot work.
echo  Try:  dotnet nuget locals all --clear   and run this file again.
goto :eof
