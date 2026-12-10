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
