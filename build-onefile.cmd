@echo off
rem One file he can send to anyone: dist\IMenuInventory-OneFile\IMenuInventory-OneFile.exe
rem It carries the program, every library it uses, and the native SQLite driver for 32- and 64-bit
rem Windows - nothing else has to travel with it, no install, no admin.
rem Runs on Windows 7 SP1 and up, which needs .NET Framework 4.8 once (any Windows 7 that has had
rem Windows Update has it; Windows 10 1903 and later ship with it).
rem build-windows.cmd is untouched in what it produces - this is a second target, not a replacement.
rem
rem This script is deterministic on purpose. A one-file exe that quietly carries yesterday's code is
rem the one failure nobody can see from the outside, so: every folder it writes to is emptied first,
rem the project is rebuilt rather than trusted, it packs from a folder of its own (never the folder
rem build-windows.cmd writes to), every dotnet call is checked for an exact zero exit code, and the
rem last line states the commit, the size and the time so the exe on disk can be checked against the
rem code it was built from.
setlocal enabledelayedexpansion
set "ROOT=%~dp0"
set "SRC=%ROOT%dist\_onefile_src"
set "STAGE=%ROOT%dist\_onefile_stage"
set "ONE=%ROOT%dist\IMenuInventory-OneFile"
set "EXE=%ONE%\IMenuInventory-OneFile.exe"
set "APP=%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj"
set "CHECK=%ROOT%tools\BundleCheck\BundleCheck.csproj"

if not exist "%ROOT%find-sdk.cmd" (
  echo.
  echo ONE-FILE BUILD FAILED ^| find-sdk.cmd is missing from %ROOT% - the folder is incomplete
  exit /b 1
)
call "%ROOT%find-sdk.cmd"
if not "%errorlevel%"=="0" exit /b 1
echo  using .NET SDK: %SDKVER%
echo  dotnet: %DOTNET%

echo  [1/6] emptying every folder this build writes to...
call :wipe "%SRC%"
call :wipe "%STAGE%"
call :wipe "%ONE%"
call :wipe "%ROOT%src\IMenu.Inventory.App\bin\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.App\obj\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.Core\bin\Release\net48"
call :wipe "%ROOT%src\IMenu.Inventory.Core\obj\Release\net48"

echo  [2/6] rebuilding, then publishing into this build's own folder...
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
"%DOTNET%" publish "%APP%" -f net48 -c Release --no-build -o "%SRC%" --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
if not exist "%SRC%\x86\SQLite.Interop.dll" goto :nointerop
if not exist "%SRC%\x64\SQLite.Interop.dll" goto :nointerop

echo  [3/6] packing that folder into one exe...
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild -p:Bundle=true -p:BundleSource="%SRC%" -o "%STAGE%" --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail
if not exist "%STAGE%\IMenuInventory.exe" goto :nopack
mkdir "%ONE%"
copy /y "%STAGE%\IMenuInventory.exe" "%EXE%" >nul
if not "%errorlevel%"=="0" goto :fail

echo  [4/6] checking the exe carries every file, and that it is newer than the sources...
"%DOTNET%" run --project "%CHECK%" -c Release -- "%EXE%" "%SRC%" "%ROOT%."
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :bundlebad

echo  [5/6] putting the intermediate build back to a plain compile...
rem Both passes share obj\Release\net48, and MSBuild's up-to-date check looks at timestamps, not at
rem properties: a folder build after this one could otherwise reuse an assembly that still has the
rem payload packed into it. One more rebuild leaves a plain compile behind, so build-windows.cmd after
rem this file is correct too.
call :wipe "%SRC%"
call :wipe "%STAGE%"
"%DOTNET%" build "%APP%" -f net48 -c Release -t:Rebuild --nologo
set "RC=%errorlevel%"
if not "%RC%"=="0" goto :fail

echo  [6/6] reading the stamp off the exe...
set "SHA=unknown"
for /f "delims=" %%s in ('git -C "%ROOT%." rev-parse --short HEAD 2^>nul') do set "SHA=%%s"
set "DIRTY="
for /f "delims=" %%d in ('git -C "%ROOT%." status --porcelain 2^>nul') do set "DIRTY=+uncommitted"
set "SIZE=?"
set "STAMP=?"
for %%f in ("%EXE%") do set "SIZE=%%~zf"
for %%f in ("%EXE%") do set "STAMP=%%~tf"
echo.
echo  That one file is the whole program - send it on its own, nothing else goes with it.
echo.
echo ONE-FILE BUILD OK ^| sha=%SHA%%DIRTY% ^| %SIZE% bytes ^| exe %STAMP% ^| %EXE%
exit /b 0

:wipe
if exist "%~1" rd /s /q "%~1"
goto :eof

:nointerop
echo.
echo ONE-FILE BUILD FAILED ^| SQLite.Interop.dll is missing from the publish folder - run:  dotnet nuget locals all --clear  and run this file again
exit /b 1

:nopack
echo.
echo ONE-FILE BUILD FAILED ^| the packing step produced no exe
exit /b 1

:bundlebad
echo.
echo ONE-FILE BUILD FAILED ^| the exe is missing part of the program, or it is older than the sources - the lines above say which
exit /b 1

:fail
echo.
echo ONE-FILE BUILD FAILED ^| a dotnet step above returned %RC% - the lines above say why
exit /b 1
