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

    static void QtyTests()
    {
        var kg = new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000 };
        var pc = new Unit { Id = "u_pc", Name = "قطعة", SubPer = 0 };
        double v; string err;
        Check(Qty.TryParse("25", "222", kg, out v, out err) && Math.Abs(v - 25.222) < 1e-9, "qty: 25 كجم + 222 جرام = 25.222");
        Check(Qty.TryParse("", "500", kg, out v, out err) && Math.Abs(v - 0.5) < 1e-9, "qty: grams on their own");
        Check(Qty.TryParse("2", "1500", kg, out v, out err) && Math.Abs(v - 3.5) < 1e-9, "qty: grams over the sub unit carry into the big one");
        Check(Qty.TryParse("25.5", "", kg, out v, out err) && Math.Abs(v - 25.5) < 1e-9, "qty: decimal in the big field becomes the remainder");
        Check(!Qty.TryParse("", "", kg, out v, out err) && err == null, "qty: empty is not an error");
        Check(!Qty.TryParse("abc", "", kg, out v, out err) && err != null, "qty: letters are refused");
        Check(!Qty.TryParse("-3", "", kg, out v, out err) && err != null, "qty: negative is refused");
        Check(!Qty.TryParse("1", "2.5", kg, out v, out err) && err != null, "qty: the small part must be whole");
        Check(Qty.TryParse("2.25", "", pc, out v, out err) && Math.Abs(v - 2.25) < 1e-9, "qty: a unit with no sub unit keeps decimals");
        double big, sub;
        Qty.Split(25.222, kg, out big, out sub);
        Check(big == 25 && sub == 222, "qty: splits back to 25 + 222");
        Qty.Split(3.5, kg, out big, out sub);
        Check(big == 3 && sub == 500, "qty: splits 3.5 كجم into 3 + 500");
        Check(Qty.Format(25.222, kg) == "25 كجم + 222 جرام", "qty: wording matches the rest of the app");
        Check(Qty.Format(3, kg) == "3 كجم", "qty: whole big part only");
        Check(Qty.Format(0.222, kg) == "222 جرام", "qty: grams only");
    }

    static void PrepTests()
    {
        var s = InventoryState.CreateEmpty();
        s.Materials.Add(new Material { Id = "a", Name = "حمزة", UnitId = "u_kg", LossPct = 10 });
        s.Materials.Add(new Material { Id = "b", Name = "سيخ", UnitId = "u_kg", LossPct = 0 });
        s.Materials.Add(new Material { Id = "c", Name = "جاهزة", UnitId = "u_kg", Kind = "operating" });
        InvMath.Push(s, new Movement { Kind = "supply", MaterialId = "a", Store = StoreKind.Factory, Qty = 50, Date = "2026-12-10" });
        InvMath.Push(s, new Movement { Kind = "supply", MaterialId = "b", Store = StoreKind.Factory, Qty = 50, Date = "2026-12-10" });
        var rec = new PrepRecipe { Id = "p1", Name = "x", OutputMaterialId = "c", OutputQty = 10,
            Inputs = { new RecipeLine { MaterialId = "a", Qty = 6 },                 // no line loss: material 10%
                       new RecipeLine { MaterialId = "b", Qty = 4, LossPct = 25 } } };  // line loss 25%
        s.PrepRecipes.Add(rec);
        var r = InvMath.RunPrep(s, rec, 20, "2026-12-10");   // factor 2
        Check(r.Ok, "prep run ok");
        Check(Math.Abs(InvMath.Balance(s, "a", StoreKind.Factory) - (50 - 12 * 1.10)) < 1e-6, "line without loss falls back to material loss (13.2 taken)");
        Check(Math.Abs(InvMath.Balance(s, "b", StoreKind.Factory) - (50 - 8 * 1.25)) < 1e-6, "line loss overrides (10 taken)");
        Check(Math.Abs(InvMath.Balance(s, "c", StoreKind.Factory) - 20) < 1e-6, "output is exactly the quantity made");

        // shortage counts the loss: 40 left of a, a run needing 12*1.1 each... ask 400 -> needs 132 > 36.8
        var r2 = InvMath.RunPrep(s, rec, 400, "2026-12-10");
        Check(!r2.Ok && r2.Short.Count > 0, "shortage check includes loss");

        // cycles
        s.Materials.Add(new Material { Id = "d", Name = "د", UnitId = "u_kg", Kind = "operating" });
        Check(InvMath.PrepCycle(s, null, "c", new[] { new RecipeLine { MaterialId = "c", Qty = 1 } }) != null, "cycle: material in its own recipe");
        // c is made from a,b. a made from c would loop
        Check(InvMath.PrepCycle(s, null, "a", new[] { new RecipeLine { MaterialId = "c", Qty = 1 } }) != null, "cycle: a from c, c from a");
        s.PrepRecipes.Add(new PrepRecipe { Id = "p2", OutputMaterialId = "d", OutputQty = 1, Inputs = { new RecipeLine { MaterialId = "c", Qty = 1 } } });
        Check(InvMath.PrepCycle(s, null, "a", new[] { new RecipeLine { MaterialId = "d", Qty = 1 } }) != null, "cycle through two levels (a from d, d from c, c from a)");
        Check(InvMath.PrepCycle(s, "p1", "c", new[] { new RecipeLine { MaterialId = "a", Qty = 1 } }) == null, "editing the same recipe is not a cycle");
        Check(InvMath.PrepCycle(s, "p2", "d", new[] { new RecipeLine { MaterialId = "c", Qty = 2 } }) == null, "d from c is a valid chain");
    }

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

        PrepTests();
        QtyTests();
        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILED");
        Environment.Exit(fails);
    }
}
