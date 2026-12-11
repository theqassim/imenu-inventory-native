@echo off
rem Builds the native inventory app for Windows 7 and up (32-bit image).
rem Needs the .NET SDK 8 or newer - Visual Studio is not required.
rem
rem Two rules this file keeps, both learned from a build that lied:
rem  - the SDK is found and proved, not taken from PATH (find-sdk.cmd), and
rem  - every dotnet call is checked for an exact zero exit code. `if errorlevel 1` is not
rem    enough: a .NET host that dies with an unhandled exception exits with a huge negative
rem    number, which reads as "less than 1", so the script walked on and printed Done over a
rem    failed publish and an exe from an hour earlier.
rem The output folder is emptied before the build, so there is never an old exe to mistake
rem for a new one, and the last lines print the exe's real time, size and commit.
setlocal
set "ROOT=%~dp0"
set "OUT=%ROOT%dist\IMenuInventory"
set "APP=%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj"

if not exist "%ROOT%find-sdk.cmd" (
  echo.
  echo  BUILD FAILED ^| find-sdk.cmd is missing from %ROOT% - the folder is incomplete
  exit /b 1
)
call "%ROOT%find-sdk.cmd"
if not "%errorlevel%"=="0" exit /b 1
echo  using .NET SDK: %SDKVER%
echo  dotnet: %DOTNET%

echo  [1/4] emptying the folder this build writes to...
if exist "%OUT%" rd /s /q "%OUT%"

echo  [2/4] rebuilding I-Menu Inventory - .NET Framework 4.8, 32-bit...
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :buildfailed

echo  [3/4] publishing...
"%DOTNET%" publish "%APP%" -f net48 -c Release --no-build -o "%OUT%" --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :buildfailed
if not exist "%OUT%\IMenuInventory.exe" goto :noexe

rem the native SQLite driver has to sit beside the exe, in x86\ (and x64\) -
rem without it the pull from the cashier dies with "module could not be found"
if not exist "%OUT%\x86\SQLite.Interop.dll" goto :nointerop
if not exist "%OUT%\x64\SQLite.Interop.dll" goto :nointerop

echo  [4/4] desktop shortcut...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$exe=(Resolve-Path '%OUT%\IMenuInventory.exe').Path; $l=Join-Path ([Environment]::GetFolderPath('Desktop')) 'I-Menu Inventory.lnk'; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($l); $s.TargetPath=$exe; $s.WorkingDirectory=Split-Path $exe; $s.IconLocation=$exe+',0'; $s.Description='I-Menu Inventory'; $s.Save(); 'shortcut -> ' + $exe"
if not "%errorlevel%"=="0" echo  note: the desktop shortcut was not updated. The build itself is fine.

set "SHA=unknown"
for /f "delims=" %%s in ('git -C "%ROOT%." rev-parse --short HEAD 2^>nul') do set "SHA=%%s"
set "SIZE=?"
set "STAMP=?"
for %%f in ("%OUT%\IMenuInventory.exe") do set "SIZE=%%~zf"
for %%f in ("%OUT%\IMenuInventory.exe") do set "STAMP=%%~tf"

echo.
echo  Done. In %OUT% you should see:
echo    IMenuInventory.exe        the program itself
echo    x86\SQLite.Interop.dll    the 32-bit database driver - the one it loads
echo    x64\SQLite.Interop.dll    the 64-bit one
echo    System.Data.SQLite.dll    the managed driver
echo.
echo  Run it from:  %OUT%\IMenuInventory.exe
echo.
echo FOLDER BUILD OK ^| sha=%SHA% ^| %SIZE% bytes ^| exe %STAMP% ^| %OUT%\IMenuInventory.exe
exit /b 0

:buildfailed
echo.
echo  BUILD FAILED ^| a dotnet step above returned %RC%
echo  Nothing was written to %OUT%: the folder was emptied first, so there is no old exe left to open by mistake.
echo  The lines above say why.
exit /b 1

:noexe
echo.
echo  BUILD FAILED ^| the build reported success but wrote no IMenuInventory.exe to
echo    %OUT%
exit /b 1

:nointerop
echo.
echo  BUILD FAILED ^| the SQLite driver is missing from
echo    %OUT%
echo  expected: %OUT%\x86\SQLite.Interop.dll
echo  expected: %OUT%\x64\SQLite.Interop.dll
echo  Without it the pull from the cashier cannot work.
echo  Try:  dotnet nuget locals all --clear   and run this file again.
exit /b 1
