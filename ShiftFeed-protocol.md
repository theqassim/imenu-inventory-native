# Shift feed: cashier to inventory app (schema 1)

The inventory app (laptop) already listens on the LAN. The cashier sends each closed shift to it. Same listener and same discovery as the phone stocktake, one new endpoint.

## Discovery (unchanged)
UDP broadcast to port 41235, payload `INV_DISCOVER` (12 bytes ASCII). The inventory app answers the sender only: `INV_HERE|41235|<display name>`.
Then confirm with `GET http://<ip>:41235/api/inventory/ping` -> `{"app":"imenu-inventory","name":"...","schema":1}`.
Cache the IP, re-discover when a send fails. Several answers: send to all of them (each dedupes).

## Send
`POST http://<ip>:41235/api/inventory/shift`
Headers: `Content-Type: application/json; charset=utf-8`, `Content-Length` set, and **`X-Shift-Key: <key>`** (required). The inventory app generates the key on first run and shows it in Settings (format `ABCD-EFGH`); the user types it once in the cashier. Missing or wrong key: 401 `{"ok":false,"error":"shift_key"}`, nothing is stored. Do not retry a 401 in a loop; surface it as "shift key rejected" in the cashier. This key is separate from the phone's optional pair code.
Send when a shift closes (automatic). Keep a queue in the cashier DB: if there is no answer, retry later (survive restarts). Mark a shift sent only after a 200 with `"ok":true`.

## Body (UTF-8 JSON)
```json
{
  "schema": 1,
  "type": "cashier.shift_closed",
  "shift_id": "DEVICE-A-42",
  "shift_number": "42",
  "rev": 1,
  "device": "DEVICE-A",
  "cashier": "أحمد",
  "opened_at": "2026-12-10T08:00:12",
  "closed_at": "2026-12-10T14:58:40",
  "sent_at": 1796907520000,
  "orders": [
    {
      "id": 901,
      "number": "1001",
      "created_at": "2026-12-10T09:14:03",
      "total": 120.0,
      "items": [ { "product_id": 7, "name": "برجر", "qty": 2, "price": 60.0 } ]
    }
  ],
  "returns": [
    {
      "id": 15,
      "order_id": 880,
      "created_at": "2026-12-10T10:02:00",
      "items": [ { "product_id": 7, "name": "برجر", "qty": 1 } ]
    }
  ]
}
```
Fields:
- `shift_id` (required, string): globally unique per shift, stable. Use device name plus the shift number. This is the dedupe key.
- `shift_number` (string): the number the cashier shows on the shift. Displayed in the inventory app.
- `rev` (int, default 1): raise it if the same shift is sent again after a correction.
- `orders[].id` is the cashier `orders.id`, the same id the inventory app already reads from the DB. `items[].product_id` is the cashier `products.id`. `qty` is a number.
- Only completed (paid) orders of that shift. Cancelled orders are left out. Returns/refunds made during the shift go in `returns`.
- Local time as `YYYY-MM-DDTHH:MM:SS` without offset (cashier's local time). The sales date used is the date of each order's `created_at`.

## Reply
200 `{"ok":true,"shift_id":"DEVICE-A-42","rev":1,"stored":true,"duplicate":false,"received_at":1796907521000}`
Dedupe by `shift_id`:
- same body again: `duplicate:true`, nothing changes (safe to resend);
- different body with `rev` greater or equal: replaces the old shift and its consumption is rebuilt;
- lower `rev`: ignored, `duplicate:true`.
Returns are checked by the receiver: a return counts only if its `order_id` is an order the inventory app already recorded (from an earlier shift, the same shift, or the cashier DB). Any other return is skipped, nothing is subtracted or added, and the reply carries `"rejected_returns":[15]` (the return ids). Send those again, with a higher `rev` if needed, after the order is recorded.
400 `{"ok":false,"error":"..."}` for an unreadable body or wrong `type` (do not retry as is).

## What the inventory app does with it
Stores the shift, subtracts product-recipe materials per order (loss % included), adds returns back, and labels every sale and consumption movement with the shift number. An order already pulled from the cashier DB is not counted twice, it only gets the shift number.
Verified here with a test harness: stored once, resend is duplicate, edited rev 2 replaces (consumption rebuilt, not doubled), stale rev ignored.
