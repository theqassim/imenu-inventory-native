@echo off
rem Finds a .NET SDK and leaves the command to use in DOTNET and the version in SDKVER.
rem Exits 1 with a clear line when there is none, so a caller can stop instead of half building.
rem
rem A dotnet on PATH is not proof of an SDK: a machine can have the host in Program Files and no
rem SDK at all, and then every command answers "No .NET SDKs were found". That is exactly what
rem happened here. So each candidate has to prove itself with --list-sdks, and a candidate that
rem cannot list an SDK is skipped, not accepted because the file exists. That also means the order
rem below does not matter much: a runtime-only copy in Program Files is passed over and the real SDK
rem is found wherever it landed - including a per-user install from the dotnet-install script, which
rem puts it in %LOCALAPPDATA%\Microsoft\dotnet.
rem The chosen dotnet is always called by full path, so nothing has to be added to PATH.
rem
rem The failure lines below are Arabic and this file is UTF-8, so the console has to be told:
rem without this the Arabic prints as rubbish on a Windows whose console code page is 1256.
chcp 65001 >nul 2>nul

set "DOTNET="
set "SDKVER="

call :try "dotnet"
if not defined DOTNET if defined DOTNET_ROOT call :try "%DOTNET_ROOT%\dotnet.exe"
if not defined DOTNET call :try "%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET call :try "%ProgramW6432%\dotnet\dotnet.exe"
if not defined DOTNET call :try "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
if not defined DOTNET call :try "%USERPROFILE%\.dotnet\dotnet.exe"
if not defined DOTNET call :try "%ProgramFiles(x86)%\dotnet\dotnet.exe"
if defined DOTNET exit /b 0

echo.
echo  مفيش .NET SDK على الجهاز: اللي موجود dotnet بيعرف يشغّل برامج بس، مش يبنيها.
echo  نصّبه بأمر واحد في PowerShell:   winget install Microsoft.DotNet.SDK.8
echo  أو لو مفيش winget: سكربت dotnet-install من https://dot.net/download
echo  (بيتثبت في %LOCALAPPDATA%\Microsoft\dotnet، والملف ده بيلاقيه لوحده - مش محتاج تضيف حاجة للـ PATH)
echo  مفيش بناء حصل في المرة دي: أي exe في مجلد dist هو من بناء قديم، متجربهوش على إنه الجديد.
echo.
echo  NO .NET SDK FOUND - the dotnet on this machine is a runtime host, it cannot build.
echo  Install it with:  winget install Microsoft.DotNet.SDK.8
echo  No winget? Use the dotnet-install script from https://dot.net/download
echo  (it lands in %LOCALAPPDATA%\Microsoft\dotnet and this script finds it there - nothing to add to PATH)
echo  Nothing was built: any exe in dist is from an earlier build.
exit /b 1

:try
rem %~1 is either the word dotnet (look on PATH) or a full path to dotnet.exe
if defined DOTNET goto :eof
set "CAND=%~1"
if /i "%CAND%"=="dotnet" (
  where dotnet >nul 2>nul
  if errorlevel 1 goto :eof
) else (
  if not exist "%CAND%" goto :eof
)
for /f "usebackq delims=" %%v in (`"%CAND%" --list-sdks 2^>nul`) do (
  if not defined DOTNET (
    set "DOTNET=%CAND%"
    set "SDKVER=%%v"
  )
)
goto :eof
