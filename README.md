# I-Menu Inventory (native)

Native Windows app (C# / WPF, .NET Framework 4.8, 32-bit image, Windows 7 SP1 and up) for the
inventory system linked to the offline cashier. No WebView anywhere.

- `src/IMenu.Inventory.Core` - the model: materials, units, recipes, two stores, movements,
  sales-driven consumption, daily stocktake, loss %, waste, monthly close, and the read-only
  cashier database reader (copies the DB before opening it, so the cashier is never locked).
- `src/IMenu.Inventory.App` - the WPF shell and screens, built in code (no XAML views).

## Build on Windows

    .\build-windows.cmd

That publishes to `dist\IMenuInventory\IMenuInventory.exe`. It needs the .NET SDK 8
(`winget install Microsoft.DotNet.SDK.8`); Visual Studio is not needed because the project pulls
`Microsoft.NETFramework.ReferenceAssemblies`.

Both build scripts find the SDK themselves through `find-sdk.cmd`, which tries `PATH`, then
`DOTNET_ROOT`, `%ProgramFiles%\dotnet`, `%LOCALAPPDATA%\Microsoft\dotnet` and
`%ProgramFiles(x86)%\dotnet`, and only accepts a `dotnet` that can list an SDK with `--list-sdks`.
A runtime host alone answers every command with "No .NET SDKs were found", so it is not enough for
`where dotnet` to succeed. When no SDK is found the script prints what to install, where, and stops.

Every dotnet step is checked for an exact zero exit code, not with `if errorlevel 1`: a .NET host
that dies with an unhandled exception exits with a huge negative number, which reads as "less than
one", and that is how a failed publish once printed Done over an exe from an hour earlier. The
folder build empties `dist\IMenuInventory` before it publishes and prints the produced exe's own
time, size and commit, so a stale file cannot pass for a new one.

## One file to send to someone

    .\build-onefile.cmd

That produces `dist\IMenuInventory-OneFile\IMenuInventory-OneFile.exe`: the program, every library it
uses and the native SQLite driver for 32- and 64-bit Windows, all inside one exe. Send that file on its
own - no folder, no install, no administrator. On first run it writes the driver it needs to
`%LOCALAPPDATA%\IMenuInventory\native\` and loads the rest straight out of the exe; `Bundle.cs` is
what does that, and it does nothing in the folder build.

The one thing it cannot carry is .NET Framework itself. The machine needs .NET Framework 4.8, which
ships with Windows 10 1903 and later and is on any Windows 7 SP1 that has had Windows Update. Without
it the program says so in Arabic and stops, instead of dying later with a message nobody can act on.

`build-onefile.cmd` empties every folder it writes to, rebuilds, publishes into a folder of its own
(`dist\_onefile_src`, never the `dist\IMenuInventory` that `build-windows.cmd` writes to), then builds
the same project with `-p:Bundle=true`, which embeds that folder's files as resources. It then checks
the finished exe with `tools\BundleCheck`: every file present, and the exe newer than every source
file, so a stale exe cannot be passed off as a fresh one. The last line it prints is
`ONE-FILE BUILD OK | sha=... | <bytes> bytes | exe <date> <time> | <path>`, or
`ONE-FILE BUILD FAILED | <reason>`. `build-windows.cmd` is untouched and is still what to use while
developing.

## A real Setup installer

    .\build-setup.cmd

That produces `dist\IMenuInventory-Setup\IMenuInventory-Setup.exe`: one file to send to a client.
Double-click it and the program installs for whoever ran it - an icon on the desktop, one in the
Start menu, and an entry in Add/Remove Programs. No administrator password, no internet, and nothing
else has to travel with it.

- It installs to `%LOCALAPPDATA%\Programs\IMenuInventory` and writes only `HKCU`
  (`...\CurrentVersion\Uninstall\IMenuInventory`), which is what keeps Windows 7 from asking for a
  password. The desktop and Start menu shortcuts point at the installed exe.
- The data stays in `%APPDATA%\IMenuInventory` and is never touched: reinstalling over an older
  version keeps every count. Add/Remove Programs asks once whether the data goes too.
- No packaging tool is needed. Inno Setup, NSIS and 7-Zip are all things he would have to install
  first, and his machine has the .NET SDK and nothing else. The Setup is a small .NET project
  (`tools\Setup`) built by that same SDK, with the finished publish folder embedded inside it as
  resources - the same shape as the one-file build, and checked the same way.
- The same exe is the uninstaller: it copies itself into the install folder as
  `Uninstall-IMenuInventory.exe`, and that copy is what Add/Remove Programs runs. It asks once
  whether to delete the data, removes the shortcuts (only ones that point at this program), deletes
  the registry entry, then hands the folder to `cmd` so it can delete itself after it exits.
- `tools\SetupCheck` reads the payload back out of the built exe and compares it with the publish
  folder byte for byte, and fails if the Setup is older than the sources. A Setup carrying half a
  program, or yesterday's program, cannot reach him.
- Every failure is a message box in Arabic naming the exact file that could not be written; the same
  line goes to `%APPDATA%\IMenuInventory\install.log`, so a client's failure can be read later.
- A running copy of the installed program is closed first (asked first, and only the copy in the
  install folder - a dist copy or a USB copy is left alone).

The last line it prints is
`SETUP BUILD OK | sha=... | IMenuInventory-Setup.exe | <bytes> bytes | version 1.0.<n> | exe <date> <time> | <path>`,
or `SETUP BUILD FAILED | <reason>`. `build-windows.cmd` and `build-onefile.cmd` are untouched in what
they produce.

The one thing the Setup cannot carry is .NET Framework, exactly like the one-file build: the machine
needs .NET Framework 4.8 once. It ships with Windows 10 1903 and later and is on any Windows 7 SP1
that has had Windows Update. Without it Windows itself shows the "requires .NET Framework" dialog
before either the Setup or the program can start.

## Where the data lives

`%APPDATA%\IMenuInventory\inventory-data.json`, with a backup every minute in `backups\`
(last 5 kept). The cashier's `i-smart-menu.db` is only ever read, from a temporary copy.

## Phone sync (laptop side)

Implements the phone contract exactly: UDP responder on 41235 for `INV_DISCOVER`, plain-socket HTTP on
41235 for `GET /api/inventory/ping` and `POST /api/inventory/stocktake`, and Bluetooth SPP over a paired
COM port when there is no network. One stored document per `day_key`, replaced only by a newer `rev`,
so the same day never lands twice. Received days live beside the app's data with their source and
received time and are shown in the daily stocktake screen; they are not merged into the laptop's own
movements, so the two never double-count.

Run `open-firewall.cmd` once as administrator so the phone can reach port 41235 on private networks.

## State

- Shell, dashboard, daily stocktake (both stores, live shortage/surplus), factory balances,
  materials, prep recipes, product recipes, transfers, sales/consumption, monthly close,
  archive and settings all build and are wired to the same calculations as the approved screens.
- Phone sync receiver (LAN + Bluetooth SPP) is in and compiled for both targets.
- Next: entry dialogs (supply, transfer, waste, material/recipe editors, unit picker) and PDF printing.
