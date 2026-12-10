using System;
using System.Linq;
using IMenu.Inventory.Core;

class T
{
    static int fails;
    static void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) fails++; }

    static string Shift(string id, int rev, string orders, string returns) => @"{""type"":""cashier.shift_closed"",""shift_id"":""" + id + @""",""shift_number"":""" + id + @""",""rev"":" + rev +
        @",""closed_at"":""2026-12-10T17:00:00"",""orders"":[" + orders + @"],""returns"":[" + returns + "]}";
    const string Order901 = @"{""id"":901,""number"":""1"",""created_at"":""2026-12-10T09:00:00"",""total"":120,""items"":[{""product_id"":7,""name"":""b"",""qty"":2}]}";
    static string Ret(int id, int orderId) => @"{""id"":" + id + @",""order_id"":" + orderId + @",""created_at"":""2026-12-10T10:00:00"",""items"":[{""product_id"":7,""name"":""b"",""qty"":1}]}";

    static void Main()
    {
        var s = InventoryState.CreateEmpty();
        s.Materials.Add(new Material { Id = "m1", Name = "x", UnitId = "u" });
        s.ProductRecipes.Add(new ProductRecipe { ProductId = 7, Confirmed = true, Lines = { new RecipeLine { MaterialId = "m1", Qty = 1 } } });

        // return for an order never recorded: refused, no movement, not marked as applied
        var r1 = ShiftStore.Apply(s, ShiftStore.Parse(Shift("A-1", 1, Order901, Ret(15, 880))), "wifi");
        Check(r1.Stored && r1.RejectedReturns.SequenceEqual(new long[] { 15 }), "unknown-order return is refused and reported");
        Check(!s.Movements.Any(m => m.Kind == "saleReturn"), "no saleReturn movement created for it");
        Check(!s.Sync.Returns.ContainsKey("r15"), "refused return is not marked as applied");
        Check(r1.ToJson().Contains("\"rejected_returns\":[15]"), "reply lists rejected_returns");
        Check(s.Shifts["A-1"].Returns.Count == 0, "stored shift does not list the refused return");

        // return for an order sold in the same shift: accepted
        var r2 = ShiftStore.Apply(s, ShiftStore.Parse(Shift("A-1", 2, Order901, Ret(16, 901))), "wifi");
        Check(r2.RejectedReturns.Count == 0 && s.Movements.Count(m => m.Kind == "saleReturn") == 1, "return of a recorded sale is applied");

        // return in a later shift for an order of an earlier shift: accepted
        var r3 = ShiftStore.Apply(s, ShiftStore.Parse(Shift("A-2", 1, "", Ret(17, 901))), "wifi");
        Check(r3.RejectedReturns.Count == 0 && s.Movements.Count(m => m.Kind == "saleReturn") == 2, "return for an earlier shift's order is applied");

        // a rev that fixes the missing order later: previously refused return now applies
        var r4 = ShiftStore.Apply(s, ShiftStore.Parse(Shift("A-3", 1, "", Ret(18, 999))), "wifi");
        Check(r4.RejectedReturns.Count == 1, "second unknown return refused");
        var r5 = ShiftStore.Apply(s, ShiftStore.Parse(Shift("A-3", 2, @"{""id"":999,""number"":""9"",""created_at"":""2026-12-10T11:00:00"",""total"":60,""items"":[{""product_id"":7,""qty"":1}]}", Ret(18, 999))), "wifi");
        Check(r5.RejectedReturns.Count == 0 && s.Sync.Returns.ContainsKey("r18"), "same return applies once its sale is recorded");

        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILED");
        Environment.Exit(fails);
    }
}
