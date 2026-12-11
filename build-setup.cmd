@echo off
rem One Setup file he can send to a client: dist\IMenuInventory-Setup\IMenuInventory-Setup.exe
rem Double-click it and the program installs for whoever ran it - desktop and Start menu shortcuts,
rem an entry in Add/Remove Programs, no administrator prompt, no internet. It installs under
rem %LOCALAPPDATA%\Programs\IMenuInventory and writes only HKCU, which is what keeps Windows 7 quiet.
rem The program's data in %APPDATA%\IMenuInventory is never touched, so reinstalling over an old
rem version keeps every count.
rem
rem No packaging tool: Inno Setup, NSIS and 7-Zip are all things he would have to install, and his
rem machine has the .NET SDK and nothing else. So the Setup is a second small .NET project
rem (tools\Setup) built by the SDK he already has, with the finished program embedded inside it as
rem resources - the same shape as the one-file build, and checked the same way.
rem
rem build-windows.cmd and build-onefile.cmd are untouched in what they produce: this is a third
rem target, not a replacement. Every folder this script writes to is emptied first, the project is
rem rebuilt rather than trusted, every dotnet call is checked for an exact zero exit code, and the
rem last line states the name, the version, the size and the commit so the file on disk can be
rem checked against the code it was built from.
setlocal enabledelayedexpansion
set "ROOT=%~dp0"
set "SRC=%ROOT%dist\_setup_src"
set "STAGE=%ROOT%dist\_setup_stage"
set "OUT=%ROOT%dist\IMenuInventory-Setup"
set "EXE=%OUT%\IMenuInventory-Setup.exe"
set "APP=%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj"
set "SETUP=%ROOT%tools\Setup\IMenu.Inventory.Setup.csproj"
set "CHECK=%ROOT%tools\SetupCheck\SetupCheck.csproj"

if not exist "%ROOT%find-sdk.cmd" (
  echo.
  echo  SETUP BUILD FAILED ^| find-sdk.cmd is missing from %ROOT% - the folder is incomplete
  exit /b 1
)
call "%ROOT%find-sdk.cmd"
if not "%errorlevel%"=="0" exit /b 1
echo  using .NET SDK: %SDKVER%
echo  dotnet: %DOTNET%

set "SHA=unknown"
for /f "delims=" %%s in ('git -C "%ROOT%." rev-parse --short HEAD 2^>nul') do set "SHA=%%s"
set "COUNT=0"
for /f "delims=" %%c in ('git -C "%ROOT%." rev-list --count HEAD 2^>nul') do set "COUNT=%%c"
set "VER=1.0.%COUNT%"
set "DIRTY="
for /f "delims=" %%d in ('git -C "%ROOT%." status --porcelain 2^>nul') do set "DIRTY=+uncommitted"

echo  [1/6] emptying every folder this build writes to...
call :wipe "%SRC%"
call :wipe "%STAGE%"
call :wipe "%OUT%"
call :wipe "%ROOT%tools\Setup\bin"
call :wipe "%ROOT%tools\Setup\obj"
call :wipe "%ROOT%tools\SetupCheck\bin"
call :wipe "%ROOT%tools\SetupCheck\obj"
call :wipe "%ROOT%src\IMenu.Inventory.App\bin\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.App\obj\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.Core\bin\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.Core\obj\Release\net48"

echo  [2/6] rebuilding the program, then publishing it into this build's own folder...
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
"%DOTNET%" publish "%APP%" -f net48 -c Release --no-build -o "%SRC%" --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
if not exist "%SRC%\IMenuInventory.exe" goto :noprogram
if not exist "%SRC%\x86\SQLite.Interop.dll" goto :nointerop
if not exist "%SRC%\x64\SQLite.Interop.dll" goto :nointerop

echo  [3/6] building the Setup with that folder inside it...
"%DOTNET%" build "%SETUP%" -c Release -t:Rebuild -p:PayloadSource="%SRC%" -p:SetupVersion="%VER%" -p:BuildSha="%SHA%" -o "%STAGE%" --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
if not exist "%STAGE%\IMenuInventory-Setup.exe" goto :nosetup
mkdir "%OUT%"
copy /y "%STAGE%\IMenuInventory-Setup.exe" "%EXE%" >nul
if not "%errorlevel%"=="0" goto :fail

echo  [4/6] checking the Setup carries every file, byte for byte, and is newer than the sources...
"%DOTNET%" run --project "%CHECK%" -c Release -- "%EXE%" "%SRC%" "%ROOT%."
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :payloadbad

echo  [5/6] putting the intermediate build back to a plain compile...
rem The Setup build leaves the app's own publish folder and obj in place; one more plain rebuild means
rem build-windows.cmd or build-onefile.cmd run after this file still start from a clean, normal build.
call :wipe "%SRC%"
call :wipe "%STAGE%"
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail

echo  [6/6] reading the stamp off the Setup...
set "SIZE=?"
set "STAMP=?"
for %%f in ("%EXE%") do set "SIZE=%%~zf"
for %%f in ("%EXE%") do set "STAMP=%%~tf"

echo.
echo  That one file is the installer: send it on its own, double-click it, done.
echo  It installs to:  %%LOCALAPPDATA%%\Programs\IMenuInventory
echo  Shortcuts:       desktop + Start menu.  Removal: Add/Remove Programs, "I-Menu Inventory".
echo  His data stays in:  %%APPDATA%%\IMenuInventory - reinstalling does not touch it.
echo.
echo SETUP BUILD OK ^| sha=%SHA%%DIRTY% ^| IMenuInventory-Setup.exe ^| %SIZE% bytes ^| version %VER% ^| exe %STAMP% ^| %EXE%
exit /b 0

:wipe
if exist "%~1" rd /s /q "%~1"
goto :eof

:noprogram
echo.
echo SETUP BUILD FAILED ^| the build reported success but wrote no IMenuInventory.exe to
echo   %SRC%
exit /b 1

:nointerop
echo.
echo SETUP BUILD FAILED ^| SQLite.Interop.dll is missing from the publish folder - run:  dotnet nuget locals all --clear  and run this file again
exit /b 1

:nosetup
echo.
echo SETUP BUILD FAILED ^| the Setup step produced no IMenuInventory-Setup.exe
exit /b 1

:payloadbad
echo.
echo SETUP BUILD FAILED ^| the Setup is missing part of the program, or it is older than the sources - the lines above say which
exit /b 1

:fail
echo.
echo SETUP BUILD FAILED ^| a dotnet step above returned %RC% - the lines above say why
exit /b 1
