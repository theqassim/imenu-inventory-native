@echo off
rem Allows the phone to reach this laptop on port 41235 (private networks only).
rem Run once, as administrator. Right click -> Run as administrator.
setlocal
set "EXE=%~dp0dist\IMenuInventory\IMenuInventory.exe"
if not exist "%EXE%" set "EXE=%~dp0IMenuInventory.exe"
netsh advfirewall firewall delete rule name="I-Menu Inventory (TCP 41235)" >nul 2>nul
netsh advfirewall firewall delete rule name="I-Menu Inventory (UDP 41235)" >nul 2>nul
netsh advfirewall firewall add rule name="I-Menu Inventory (TCP 41235)" dir=in action=allow protocol=TCP localport=41235 profile=private program="%EXE%"
netsh advfirewall firewall add rule name="I-Menu Inventory (UDP 41235)" dir=in action=allow protocol=UDP localport=41235 profile=private program="%EXE%"
echo.
echo  Done. TCP and UDP 41235 are open for private networks.
pause
