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

## Where the data lives

`%APPDATA%\IMenuInventory\inventory-data.json`, with a backup every minute in `backups\`
(last 5 kept). The cashier's `i-smart-menu.db` is only ever read, from a temporary copy.

## State

- Shell, dashboard, daily stocktake (both stores, live shortage/surplus), factory balances,
  materials, prep recipes, product recipes, transfers, sales/consumption, monthly close,
  archive and settings all build and are wired to the same calculations as the approved screens.
- Next: entry dialogs (supply, transfer, waste, material/recipe editors, unit picker),
  PDF printing, and the LAN sync receiver (Bluetooth fallback) for the phone's daily stocktake.
