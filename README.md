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
