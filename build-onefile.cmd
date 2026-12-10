@echo off
rem One file he can send to anyone: dist\IMenuInventory-OneFile\IMenuInventory-OneFile.exe
rem It carries the program, every library it uses, and the native SQLite driver for 32- and 64-bit
rem Windows - nothing else has to travel with it, no install, no admin.
rem Runs on Windows 7 SP1 and up, which needs .NET Framework 4.8 once (any Windows 7 that has had
rem Windows Update has it; Windows 10 1903 and later ship with it).
rem build-windows.cmd is untouched - this is a second target, not a replacement.
setlocal
set "ROOT=%~dp0"
set "FOLDER=%ROOT%dist\IMenuInventory"
set "STAGE=%ROOT%dist\_onefile"
set "ONE=%ROOT%dist\IMenuInventory-OneFile"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo  .NET SDK not found. Install it once with:  winget install Microsoft.DotNet.SDK.8
  goto :eof
)

echo  [1/3] building the normal folder build...
dotnet publish "%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj" -f net48 -c Release -o "%FOLDER%"
if errorlevel 1 goto :fail
if not exist "%FOLDER%\x86\SQLite.Interop.dll" goto :nointerop
if not exist "%FOLDER%\x64\SQLite.Interop.dll" goto :nointerop

echo  [2/3] packing that folder into one exe...
if exist "%STAGE%" rd /s /q "%STAGE%"
dotnet build "%ROOT%src\IMenu.Inventory.App\IMenu.Inventory.App.csproj" -f net48 -c Release -t:Rebuild -p:Bundle=true -p:BundleSource="%FOLDER%" -o "%STAGE%"
if errorlevel 1 goto :fail
if exist "%ONE%" rd /s /q "%ONE%"
mkdir "%ONE%"
copy /y "%STAGE%\IMenuInventory.exe" "%ONE%\IMenuInventory-OneFile.exe" >nul
if errorlevel 1 goto :fail
rd /s /q "%STAGE%"

echo  [3/3] checking the exe really carries everything...
dotnet run --project "%ROOT%tools\BundleCheck\BundleCheck.csproj" -c Release -- "%ONE%\IMenuInventory-OneFile.exe" "%FOLDER%"
if errorlevel 1 goto :bundlebad

echo.
for %%f in ("%ONE%\IMenuInventory-OneFile.exe") do echo  Done: %%~ff  (%%~zf bytes)
echo  That one file is the whole program - send it on its own, nothing else goes with it.
goto :eof

:nointerop
echo.
echo  BUILD PROBLEM: the SQLite driver is missing from %FOLDER%
echo  Try:  dotnet nuget locals all --clear   and run this file again.
goto :eof

:bundlebad
echo.
echo  BUILD PROBLEM: the exe is missing part of the program - the lines above say which file.
goto :eof

:fail
echo.
echo  build failed - the lines above say why.
