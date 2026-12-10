using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace IMenu.Inventory.Core
{
    public class ShiftOrder
    {
        public long Id { get; set; }
        public string Number { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public double Total { get; set; }
        public List<CashierOrderItem> Items { get; set; } = new List<CashierOrderItem>();
    }

    public class ShiftDay
    {
        public string ShiftId { get; set; } = "";
        public string ShiftNumber { get; set; } = "";
        public string Device { get; set; } = "";
        public string Cashier { get; set; } = "";
        public string OpenedAt { get; set; } = "";
        public string ClosedAt { get; set; } = "";
        public string Date { get; set; } = "";
        public double SalesTotal { get; set; }
        public int OrdersCount { get; set; }
        public int Rev { get; set; }
        public string Hash { get; set; } = "";
        public long ReceivedAtMs { get; set; }
        public List<ShiftOrder> Orders { get; set; } = new List<ShiftOrder>();
        public List<CashierReturn> Returns { get; set; } = new List<CashierReturn>();
        public DateTime ReceivedAt => DateTimeOffset.FromUnixTimeMilliseconds(ReceivedAtMs).LocalDateTime;
    }

    public static class ShiftStore
    {
        private static string Str(JsonElement e, string name)
        {
            JsonElement v;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out v)) return "";
            if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? "";
            if (v.ValueKind == JsonValueKind.Number) return v.GetRawText();
            return "";
        }
        private static double Dbl(JsonElement e, string name)
        {
            JsonElement v; double d;
            if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out v))
            {
                if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out d)) return d;
                if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            }
            return 0;
        }
        private static List<CashierOrderItem> Items(JsonElement e)
        {
            var list = new List<CashierOrderItem>();
            JsonElement arr;
            if (e.TryGetProperty("items", out arr) && arr.ValueKind == JsonValueKind.Array)
                foreach (var it in arr.EnumerateArray())
                    list.Add(new CashierOrderItem { ProductId = (long)Dbl(it, "product_id"), Name = Str(it, "name"), Qty = Dbl(it, "qty") });
            return list;
        }

        public static ShiftDay Parse(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                var r = doc.RootElement;
                var t = Str(r, "type");
                if (t != "cashier.shift_closed") throw new Exception("نوع غير معروف");
                var d = new ShiftDay
                {
                    ShiftId = Str(r, "shift_id"), ShiftNumber = Str(r, "shift_number"), Device = Str(r, "device"),
                    Cashier = Str(r, "cashier"), OpenedAt = Str(r, "opened_at"), ClosedAt = Str(r, "closed_at"),
                    Rev = (int)Dbl(r, "rev")
                };
                if (d.ShiftId.Length == 0) throw new Exception("shift_id ناقص");
                if (d.ShiftNumber.Length == 0) d.ShiftNumber = d.ShiftId;
                if (d.Rev <= 0) d.Rev = 1;
                d.Date = d.ClosedAt.Length >= 10 ? d.ClosedAt.Substring(0, 10) : InvMath.Today();
                JsonElement arr;
                if (r.TryGetProperty("orders", out arr) && arr.ValueKind == JsonValueKind.Array)
                    foreach (var o in arr.EnumerateArray())
                        d.Orders.Add(new ShiftOrder { Id = (long)Dbl(o, "id"), Number = Str(o, "number"), CreatedAt = Str(o, "created_at"), Total = Dbl(o, "total"), Items = Items(o) });
                if (r.TryGetProperty("returns", out arr) && arr.ValueKind == JsonValueKind.Array)
                    foreach (var o in arr.EnumerateArray())
                        d.Returns.Add(new CashierReturn { Id = (long)Dbl(o, "id"), OrderId = (long)Dbl(o, "order_id"), Date = Str(o, "created_at").Length >= 10 ? Str(o, "created_at").Substring(0, 10) : d.Date, Items = Items(o) });
                d.OrdersCount = d.Orders.Count;
                d.SalesTotal = InvMath.Round2(d.Orders.Sum(x => x.Total));
                d.Hash = Convert.ToBase64String(System.Security.Cryptography.SHA1.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
                return d;
            }
        }

        /// <summary>Idempotent: one document per shift_id. Same body is a duplicate; a different body with rev greater or equal replaces and rebuilds the consumption.</summary>
        public static SyncReply Apply(InventoryState s, ShiftDay d, string source)
        {
            ShiftDay old;
            var reply = new SyncReply { DayKey = d.ShiftId, Rev = d.Rev };
            reply.ReceivedAt = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            if (s.Shifts.TryGetValue(d.ShiftId, out old))
            {
                if (old.Hash == d.Hash) { reply.Duplicate = true; reply.Rev = old.Rev; return reply; }
                if (d.Rev < old.Rev) { reply.Rev = old.Rev; reply.Duplicate = true; return reply; }
                Remove(s, old);
            }
            d.ReceivedAtMs = reply.ReceivedAt;
            var tag = "shift:" + d.ShiftId;
            foreach (var o in d.Orders)
            {
                var key = o.Id.ToString();
                SyncedOrder known;
                if (s.Sync.Orders.TryGetValue(key, out known))
                {
                    // the order was already pulled from the cashier DB: only attach the shift number
                    known.Shift = d.ShiftNumber;
                    foreach (var mv in s.Movements.Where(m => m.OrderId == o.Id && (m.Kind == "sale")))
                        mv.Shift = d.ShiftNumber;
                    continue;
                }
                var date = o.CreatedAt.Length >= 10 ? o.CreatedAt.Substring(0, 10) : d.Date;
                foreach (var it in o.Items)
                {
                    var rec = InvMath.RecipeForProduct(s, it.ProductId);
                    if (rec == null) continue;
                    foreach (var ln in rec.Lines)
                    {
                        var m = InvMath.Material(s, ln.MaterialId);
                        if (m == null) continue;
                        var eff = ln.Qty * (1 + InvMath.LossOf(m, ln) / 100.0);
                        InvMath.Push(s, new Movement { Kind = "sale", MaterialId = ln.MaterialId, Store = StoreKind.Restaurant, Qty = InvMath.Round(-eff * it.Qty), Date = date, OrderId = o.Id, ProductId = it.ProductId, Ref = tag, Shift = d.ShiftNumber });
                    }
                }
                s.Sync.Orders[key] = new SyncedOrder { Date = date, Total = o.Total, Shift = d.ShiftNumber, ShiftRef = tag };
            }
            var refused = new List<CashierReturn>();
            foreach (var r in d.Returns)
            {
                var key = "r" + r.Id;
                if (s.Sync.Returns.ContainsKey(key)) continue;
                // never trust the sender: a return counts only if its original sale is recorded here
                if (!s.Sync.Orders.ContainsKey(r.OrderId.ToString()))
                {
                    refused.Add(r);
                    reply.RejectedReturns.Add(r.Id);
                    continue;
                }
                foreach (var it in r.Items)
                {
                    var rec = InvMath.RecipeForProduct(s, it.ProductId);
                    if (rec == null) continue;
                    foreach (var ln in rec.Lines)
                        if (InvMath.Material(s, ln.MaterialId) != null)
                            InvMath.Push(s, new Movement { Kind = "saleReturn", MaterialId = ln.MaterialId, Store = StoreKind.Restaurant, Qty = InvMath.Round(ln.Qty * it.Qty), Date = r.Date, OrderId = r.OrderId, Ref = tag, Shift = d.ShiftNumber });
                }
                s.Sync.Returns[key] = new SyncedOrder { Date = r.Date, Shift = d.ShiftNumber, ShiftRef = tag };
            }
            foreach (var r in refused) d.Returns.Remove(r);
            s.Shifts[d.ShiftId] = d;
            reply.Stored = true;
            return reply;
        }

        private static void Remove(InventoryState s, ShiftDay old)
        {
            var tag = "shift:" + old.ShiftId;
            s.Movements.RemoveAll(m => m.Ref == tag);
            foreach (var k in s.Sync.Orders.Where(kv => kv.Value.ShiftRef == tag).Select(kv => kv.Key).ToList()) s.Sync.Orders.Remove(k);
            foreach (var k in s.Sync.Returns.Where(kv => kv.Value.ShiftRef == tag).Select(kv => kv.Key).ToList()) s.Sync.Returns.Remove(k);
        }
    }
}
