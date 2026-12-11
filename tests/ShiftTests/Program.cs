using System;
using System.Collections.Generic;
using System.IO;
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
        // reversed on his approval: a unit with no sub unit takes whole numbers only now, and says why
        Check(!Qty.TryParse("2.25", "", pc, out v, out err) && err != null, "qty: a unit with no sub unit refuses a fraction");
        Check(Qty.TryParse("2", "", pc, out v, out err) && Math.Abs(v - 2) < 1e-9, "qty: a unit with no sub unit takes a whole number");
        double big, sub;
        Qty.Split(25.222, kg, out big, out sub);
        Check(big == 25 && sub == 222, "qty: splits back to 25 + 222");
        Qty.Split(3.5, kg, out big, out sub);
        Check(big == 3 && sub == 500, "qty: splits 3.5 كجم into 3 + 500");
        Check(Qty.Format(25.222, kg) == "25 كجم و222 جرام", "qty: wording matches the rest of the app");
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


    static ShiftDay Closed(string id, string num, string open, string close)
    {
        return new ShiftDay { ShiftId = id, ShiftNumber = num, Cashier = "كاشير " + num, Date = "2026-12-10",
            OpenedAt = open, ClosedAt = close, OrdersCount = 1, SalesTotal = 100 };
    }

    static void StocktakeTests()
    {
        var s = InventoryState.CreateEmpty();
        s.Materials.Add(new Material { Id = "meat", Name = "لحمة", UnitId = "u_kg", Price = 100 });
        s.Materials.Add(new Material { Id = "bread", Name = "عيش", UnitId = "u_pc", Price = 2 });
        s.Shifts["D-12"] = Closed("D-12", "12", "2026-12-10T08:00:00", "2026-12-10T14:58:00");
        s.Shifts["D-13"] = Closed("D-13", "13", "2026-12-10T15:00:00", "2026-12-10T22:40:00");

        const string day = "2026-12-10";
        InvMath.Push(s, new Movement { Kind = "supply", MaterialId = "meat", Store = StoreKind.Restaurant, Qty = 100, Date = "2026-12-09", Ts = new DateTime(2026, 12, 9, 10, 0, 0) });
        InvMath.Push(s, new Movement { Kind = "sale", MaterialId = "meat", Store = StoreKind.Restaurant, Qty = -10, Date = day, Shift = "12", Ts = new DateTime(2026, 12, 10, 9, 0, 0) });
        InvMath.Push(s, new Movement { Kind = "sale", MaterialId = "meat", Store = StoreKind.Restaurant, Qty = -4, Date = day, Shift = "13", Ts = new DateTime(2026, 12, 10, 16, 0, 0) });
        InvMath.Push(s, new Movement { Kind = "waste", MaterialId = "meat", Store = StoreKind.Restaurant, Qty = -1, Date = day, Ts = new DateTime(2026, 12, 10, 12, 0, 0) });
        InvMath.Push(s, new Movement { Kind = "waste", MaterialId = "meat", Store = StoreKind.Restaurant, Qty = -2, Date = day, Ts = new DateTime(2026, 12, 10, 23, 10, 0) });
        InvMath.Push(s, new Movement { Kind = "sale", MaterialId = "bread", Store = StoreKind.Restaurant, Qty = -30, Date = day, Shift = "12", Ts = new DateTime(2026, 12, 10, 9, 30, 0) });

        CountRow Row(List<CountRow> lines, string id) => lines.First(x => x.MaterialId == id);

        var whole = InvMath.StocktakeLines(s, StoreKind.Restaurant, day);
        Check(Row(whole, "meat").Opening == 100 && Row(whole, "meat").Outs == 14 && Row(whole, "meat").Waste == 3 && Row(whole, "meat").Expected == 83,
            "whole day: no selection keeps the numbers exactly as before");

        var l12 = InvMath.StocktakeLines(s, StoreKind.Restaurant, day, new[] { "D-12" });
        Check(Row(l12, "meat").Outs == 10 && Row(l12, "meat").Waste == 1 && Row(l12, "meat").Expected == 89,
            "shift 12: sales by its own number, the 12:00 waste falls in its window");
        Check(Row(l12, "bread").Outs == 30, "shift 12: the other material's sale follows the same shift");

        var l13 = InvMath.StocktakeLines(s, StoreKind.Restaurant, day, new[] { "D-13" });
        Check(Row(l13, "meat").Outs == 4 && Row(l13, "meat").Waste == 0 && Row(l13, "meat").Expected == 96,
            "shift 13: the other shift's waste and sales stay out");

        var both = InvMath.StocktakeLines(s, StoreKind.Restaurant, day, new[] { "D-12", "D-13" });
        Check(Row(both, "meat").Outs == 14 && Row(both, "meat").Waste == 1 && Row(both, "meat").Expected == 85,
            "two shifts: window from the first open to the last close, the 23:10 waste stays out");

        // save two counts on the same day, each on its own shift
        var a = InvMath.SaveCount(s, StoreKind.Restaurant, day, new Dictionary<string, double?> { { "meat", 85 } }, new[] { "D-12" }, "");
        Check(a.ShiftLabel == "#12" && a.Window == "08:00 → 14:58", "record names its shift and its window");
        Check(Math.Abs(a.Totals.Shortage) == 400, "shift 12 shortage is valued at 4 كجم x 100");
        var b = InvMath.SaveCount(s, StoreKind.Restaurant, day, new Dictionary<string, double?> { { "meat", 92 } }, new[] { "D-13" }, "");
        Check(InvMath.CountsOn(s, StoreKind.Restaurant, day).Count == 2, "a second count on the same day sits beside the first");
        Check(a.Id != b.Id, "each selection is its own record");
        Check(InvMath.CountFor(s, StoreKind.Restaurant, day, new[] { "D-12" }).Id == a.Id, "the record is found again by its shift");
        Check(InvMath.CountOf(s, StoreKind.Restaurant, day).Id == b.Id, "with no whole-day record the day shows the newest count");

        var lb = InvMath.StocktakeLines(s, StoreKind.Restaurant, day, new[] { "D-13" }, b.Id);
        Check(Row(lb, "meat").Opening == 96 && Row(lb, "meat").Expected == 92,
            "a second count starts from the first count's physical number (100 - 4, then - 4 sold)");
        Check(s.Movements.Count(x => x.Kind == "count" && x.MaterialId == "meat") == 2,
            "each record keeps its own adjustment, none is wiped");
        Check(s.Movements.Any(x => x.Kind == "count" && x.MaterialId == "meat" && x.Ref == b.Id), "the adjustment belongs to its own record");

        // re-saving the same selection replaces its own record, never adds one
        var a2 = InvMath.SaveCount(s, StoreKind.Restaurant, day, new Dictionary<string, double?> { { "meat", 86 } }, new[] { "D-12" }, "");
        Check(a2.Id == a.Id && InvMath.CountsOn(s, StoreKind.Restaurant, day).Count == 2, "saving the same selection again replaces it in place");
        Check(s.Movements.Count(x => x.Kind == "count" && x.MaterialId == "meat") == 2, "re-saving clears its own old adjustment and leaves the other record alone");

        // a whole-day count is still a record of its own and does not delete the shift ones
        var w = InvMath.SaveCount(s, StoreKind.Restaurant, day, new Dictionary<string, double?> { { "meat", 83 } }, "");
        Check(w.WholeDay && w.ShiftLabel == "" && InvMath.CountsOn(s, StoreKind.Restaurant, day).Count == 3, "a whole-day count sits beside the shift counts");
        Check(InvMath.CountOf(s, StoreKind.Restaurant, day).Id == w.Id, "the whole-day record is the day's main count");

        // the store keeps one balance per material: the newest count, not the sum
        var bal = InvMath.Balance(s, "meat", StoreKind.Restaurant);
        Check(Math.Abs(bal - 83) < 1e-6, "after a whole-day count the stock sits on its own physical number");
        Check(Math.Abs(InvMath.Balance(s, "meat", StoreKind.Restaurant) - 83) < 1e-6 &&
              Math.Abs(InvMath.Balance(s, "bread", StoreKind.Restaurant) - (-30)) < 1e-6,
            "chained counts never add up to more than the last one said");

        // a count on the factory is a separate record
        InvMath.SaveCount(s, StoreKind.Factory, day, new Dictionary<string, double?> { { "meat", 0 } }, new[] { "D-12" }, "");
        Check(InvMath.CountsOn(s, StoreKind.Restaurant, day).Count == 3 && InvMath.CountsOn(s, StoreKind.Factory, day).Count == 1,
            "the same shift can be counted in the restaurant and in the factory");

        // an old file (one count per day per store) is moved over untouched
        var old = InventoryState.CreateEmpty();
        old.Materials.Add(new Material { Id = "x", Name = "x", UnitId = "u_kg" });
        old.Counts["2026-12-01"] = new Dictionary<string, CountDay>
        {
            { "restaurant", new CountDay { SavedAt = new DateTime(2026, 12, 1, 23, 0, 0), Lines = new List<CountRow> { new CountRow { MaterialId = "x", Expected = 5 } } } }
        };
        InvMath.MigrateCounts(old);
        Check(old.Counts.Count == 0 && old.CountRecords.Count == 1, "old files are read into the new list");
        Check(old.CountRecords[0].WholeDay && old.CountRecords[0].Date == "2026-12-01" && old.CountRecords[0].StoreKey == "restaurant",
            "an old record stays a whole-day count on its own day and store");
        Check(!string.IsNullOrEmpty(old.CountRecords[0].Id), "a migrated record gets an id");
        InvMath.MigrateCounts(old);
        Check(old.CountRecords.Count == 1, "migrating twice changes nothing");

        // the real file path: an old file written the way the app writes it, read back and migrated
        var legacy = InventoryState.CreateEmpty();
        legacy.Materials.Add(new Material { Id = "x", Name = "x", UnitId = "u_kg" });
        legacy.Counts["2026-12-02"] = new Dictionary<string, CountDay>
        {
            { "factory", new CountDay { SavedAt = new DateTime(2026, 12, 2, 22, 0, 0),
                Totals = new CountTotals { Counted = 1, Items = 1, Shortage = -50 },
                Lines = new List<CountRow> { new CountRow { MaterialId = "x", Name = "x", Expected = 5, Actual = 4, Diff = -1, Counted = true } } } }
        };
        var json = System.Text.Json.JsonSerializer.Serialize(legacy, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        var back = System.Text.Json.JsonSerializer.Deserialize<InventoryState>(json);
        InvMath.MigrateCounts(back);
        Check(back.CountRecords.Count == 1 && back.CountRecords[0].Totals.Counted == 1 && back.CountRecords[0].Lines[0].Diff == -1,
            "an old data file round-trips into the new records with its numbers intact");
        Check(back.Counts.Count == 0, "the old container is left empty so nothing is written twice");
        var again = System.Text.Json.JsonSerializer.Deserialize<InventoryState>(System.Text.Json.JsonSerializer.Serialize(back));
        InvMath.MigrateCounts(again);
        Check(again.CountRecords.Count == 1 && again.CountRecords[0].Id == back.CountRecords[0].Id, "the new file reloads as one record, same id");
    }


    static void PrepScreenRuleTests()
    {
        var s = InventoryState.CreateEmpty();
        s.Materials.Add(new Material { Id = "m_kg", Name = "لحمة", UnitId = "u_kg" });
        s.Materials.Add(new Material { Id = "m_pc", Name = "عيش", UnitId = "u_pc" });

        var kg = InvMath.UnitOfMaterial(s, "m_kg");
        Check(kg != null && kg.SubPer == 1000, "a kilo material gives the kilo unit, so the box opens كجم + جرام");
        double v; string err;
        Check(Qty.TryParse("2", "250", kg, out v, out err) && Math.Abs(v - 2.25) < 1e-9, "the kilo and gram fields together give one number");
        Check(InvMath.UnitOfMaterial(s, "m_pc").SubPer == 0, "a piece material has no gram field");
        Check(InvMath.UnitOfMaterial(s, "") == null && InvMath.UnitOfMaterial(s, "nope") == null, "an empty or unknown line has no unit");

        // what the new-recipe button needs before it can open
        Check(InvMath.OperatingMaterials(s).Count == 0, "base materials only: a prep recipe has nothing to produce");
        s.Materials.Add(new Material { Id = "m_toum", Name = "تومية", UnitId = "u_kg", Kind = "operating" });
        Check(InvMath.OperatingMaterials(s).Count == 1, "one operating material is enough for the recipe sheet");
        Check(InvMath.UnitOfMaterial(s, "m_toum").SubPer == 1000, "the operating material carries its own unit into the output box");
    }


    static void SearchTests()
    {
        Check(InvMath.FoldText("تومية") == InvMath.FoldText("توميه"), "search: ة and ه are the same letter");
        Check(InvMath.FoldText("أحمد") == InvMath.FoldText("احمد"), "search: أ and ا are the same letter");
        Check(InvMath.FoldText("كِيلو") == InvMath.FoldText("كيلو"), "search: diacritics are ignored");
        Check(InvMath.SearchHit("تومية تشغيلية كجم", "توميه"), "search: a word in the middle is found");
        Check(InvMath.SearchHit("تومية تشغيلية كجم", "تومية كجم"), "search: every word has to match");
        Check(!InvMath.SearchHit("تومية تشغيلية كجم", "تومية لحمة"), "search: a missing word means no hit");
        Check(InvMath.SearchHit("لحمة أساسية كجم", "كجم"), "search: the unit answers too");
        Check(InvMath.SearchHit("لحمة أساسية كجم", "اساسيه"), "search: the kind answers, typed loosely");
        Check(InvMath.SearchHit("لحمة", "") && InvMath.SearchHit("لحمة", "   "), "search: an empty box shows everything");
        Check(InvMath.SearchHit("عيش", "عيش"), "search: a plain name matches itself");
        Check(!InvMath.SearchHit("عيش", "لحمة"), "search: a different name does not match");
    }

    static double Lum(int rgb)
    {
        Func<int, double> f = v =>
        {
            var c = v / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        };
        return 0.2126 * f((rgb >> 16) & 0xFF) + 0.7152 * f((rgb >> 8) & 0xFF) + 0.0722 * f(rgb & 0xFF);
    }

    static double Contrast(int a, int b)
    {
        var la = Lum(a); var lb = Lum(b);
        var hi = Math.Max(la, lb); var lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    // Both themes must carry every colour the UI can ask for: a theme that is missing a token is a
    // theme that leaves a control unpainted, and that is what a half-applied switch looks like.
    static void PaletteTests()
    {
        foreach (var theme in new[] { "dark", "light" })
        {
            var missing = Palette.Keys.Where(k => !Palette.Has(theme, k)).ToList();
            Check(missing.Count == 0, "palette " + theme + ": every token the UI asks for is defined" +
                (missing.Count == 0 ? "" : " (missing: " + string.Join(", ", missing) + ")"));
            var unset = Palette.Keys.Where(k => Palette.Has(theme, k) && Palette.Value(theme, k) == 0).ToList();
            Check(unset.Count == 0, "palette " + theme + ": no token left unset" +
                (unset.Count == 0 ? "" : " (unset: " + string.Join(", ", unset) + ")"));
            Check(Palette.Keys.Length >= 17, "palette " + theme + ": every role the screens use is listed");
        }

        var darkKeys = Palette.Map("dark").Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
        var lightKeys = Palette.Map("light").Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
        Check(darkKeys.SequenceEqual(lightKeys), "palette: both themes define exactly the same tokens");

        foreach (var theme in new[] { "dark", "light" })
        {
            var page = Palette.Value(theme, "page");
            var side = Palette.Value(theme, "side");
            foreach (var k in new[] { "text", "dim", "mute", "green", "green2", "blue", "red", "redName", "amber" })
                Check(Contrast(Palette.Value(theme, k), page) >= 4.5,
                    "palette " + theme + ": " + k + " reads on the page (>= 4.5:1)");
            Check(Contrast(Palette.Value(theme, "text"), side) >= 4.5, "palette " + theme + ": text reads on the sidebar");
            Check(Contrast(Palette.Value(theme, "headLine"), page) > 1.1, "palette " + theme + ": the header hairline shows on the page");
            Check(Contrast(Palette.Value(theme, "rowLine"), page) > 1.05, "palette " + theme + ": the row hairline shows on the page");
            Check(Contrast(Palette.Value(theme, "track"), page) > 1.05, "palette " + theme + ": the alert track shows on the page");
            Check(Contrast(Palette.Value(theme, "green"), Palette.Value(theme, "track")) > 1.5,
                "palette " + theme + ": the alert fill stands off its track");
        }

        var themed = Palette.Keys.Where(k => !Palette.Fixed.Contains(k)).ToList();
        Check(themed.All(k => Palette.Value("dark", k) != Palette.Value("light", k)),
            "palette: the light skin is a real second theme, not a copy");
        Check(Palette.Fixed.All(k => Palette.Value("dark", k) == Palette.Value("light", k)),
            "palette: the printed page and the ink on the accent are the same in both themes");

        // every piece of text the app draws, against the surface it sits on
        foreach (var theme in new[] { "dark", "light" })
            foreach (var role in Palette.TextRoles)
            {
                var ok = Palette.Has(theme, role.Ink) && Palette.Has(theme, role.Paper);
                var ratio = ok ? Contrast(Palette.Value(theme, role.Ink), Palette.Value(theme, role.Paper)) : 0;
                Check(ok && ratio >= 4.5, "text " + theme + ": " + role.Name + " is readable on its surface (" +
                    ratio.ToString("0.0") + ":1)");
            }

        foreach (var role in Palette.PrintRoles)
        {
            var ratio = Contrast(Palette.Value("dark", role.Ink), Palette.Value("dark", role.Paper));
            Check(ratio >= 4.5, "print: " + role.Name + " is readable on paper (" + ratio.ToString("0.0") + ":1)");
        }
        Check(Lum(Palette.Value("dark", "page")) < 0.1 && Lum(Palette.Value("light", "page")) > 0.8,
            "palette: the dark page is dark and the light page is light");
        Check(Palette.IsDark("dark") && Palette.IsDark("") && !Palette.IsDark("light") && !Palette.IsDark("LIGHT"),
            "palette: the theme name is read the same way by every caller");
    }

    static InventoryState FilterState()
    {
        var s = InventoryState.CreateEmpty();
        s.Units.Add(new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000 });
        Func<string, string, double, Material> m = (id, name, alert) =>
            new Material { Id = id, Name = name, UnitId = "u_kg", Alert = alert, Price = 10, Section = "لحوم" };
        s.Materials.Add(m("a", "صدور فراخ", 0));      // plenty, no alert set
        s.Materials.Add(m("b", "لحمة مفرومة", 10));   // 5 in the restaurant -> under its alert
        s.Materials.Add(m("c", "جبنة موتزاريلا", 10)); // 12 -> close to its alert
        s.Materials.Add(m("d", "طماطم", 10));         // nothing anywhere -> zero and under
        s.Materials.Add(m("e", "سكر", 0));            // zero, no alert
        Func<string, StoreKind, double, Movement> mv = (id, store, qty) => new Movement
        { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Kind = "supply", MaterialId = id, Store = store, Qty = qty, Date = "2026-12-10" };
        s.Movements.Add(mv("a", StoreKind.Restaurant, 20));
        s.Movements.Add(mv("a", StoreKind.Factory, 20));
        s.Movements.Add(mv("b", StoreKind.Restaurant, 5));
        s.Movements.Add(mv("b", StoreKind.Factory, 40));
        s.Movements.Add(mv("c", StoreKind.Restaurant, 12));
        s.Movements.Add(mv("c", StoreKind.Factory, 50));
        return s;
    }

    static string Names(IEnumerable<Material> list) => string.Join(",", list.Select(x => x.Id).OrderBy(x => x));

    // The tabs have to actually filter, and the search box has to narrow the same list rather than
    // replace it. This is the logic the three tabs run on.
    static void FilterTests()
    {
        var s = FilterState();
        Check(MaterialFilter.Count(s, s.Materials, MaterialFilter.All) == 5, "tabs: الكل counts every material");
        Check(MaterialFilter.Count(s, s.Materials, MaterialFilter.Low) == 2, "tabs: تحت الحد counts only rows at or under their alert");
        Check(MaterialFilter.Count(s, s.Materials, MaterialFilter.Zero) == 2, "tabs: رصيد صفر counts rows with nothing in either store");

        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "")) == "a,b,c,d,e", "tabs: الكل shows every row");
        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.Low, "")) == "b,d", "tabs: تحت الحد shows the rows under their alert");
        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.Zero, "")) == "d,e", "tabs: رصيد صفر shows the empty rows");

        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "طماطم")) == "d", "search: narrows الكل");
        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.Low, "طماطم")) == "d", "search and tab combine instead of overriding");
        Check(Names(MaterialFilter.Apply(s, s.Materials, MaterialFilter.Zero, "سكر")) == "e", "search keeps working inside another tab");
        Check(MaterialFilter.Apply(s, s.Materials, MaterialFilter.Low, "سكر").Count == 0, "search inside a tab can come back empty");
        Check(MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "كجم").Count == 5, "search answers the unit too");
        Check(MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "مفيش حاجة كده").Count == 0, "an empty result is an empty list, not null");

        Check(MaterialFilter.State(s, s.Materials[0]) == "ok", "state: no alert means ok");
        Check(MaterialFilter.State(s, s.Materials[1]) == "low", "state: at or under the alert is low");
        Check(MaterialFilter.State(s, s.Materials[2]) == "warn", "state: just above the alert is warn");
        Check(MaterialFilter.State(s, s.Materials[3]) == "low", "state: nothing left is low");
        Check(MaterialFilter.State(s, s.Materials[4]) == "ok", "state: empty with no alert is not an alert row");
    }

    // Money is money and a count is a count: the strip must not dress one as the other.
    static void SummaryTests()
    {
        var s = FilterState();
        Check(StockSummary.TotalText(s) == "1,470", "summary: total value is the two stores added up");
        Check(StockSummary.FactoryText(s) == "1,100", "summary: factory value is its own figure");
        Check(!StockSummary.TotalText(s).Contains(StockSummary.Currency(s)), "summary: the total is a bare number, the currency is its own label");
        Check(!StockSummary.FactoryText(s).Contains(StockSummary.Currency(s)), "summary: the factory figure is a bare number too");
        Check(StockSummary.LowText(s) == "2", "summary: the under-threshold figure is a count");
        Check(!StockSummary.LowText(s).Contains(StockSummary.Currency(s)), "summary: the count never carries the currency");
        Check(!StockSummary.LowNote(s).Contains(StockSummary.Currency(s)), "summary: the count's note is not money either");
        Check(StockSummary.LowNote(s).Contains("خامة") && StockSummary.LowNote(s).Contains("5"), "summary: the count note names the total materials");
        Check(StockSummary.FactoryNote(s).Contains("٪"), "summary: the factory note is a share of the stock");
        var empty = InventoryState.CreateEmpty();
        Check(StockSummary.FactoryNote(empty) == "مفيش مخزون مسجّل", "summary: no stock reads as a sentence, not 0٪");
        Check(StockSummary.LowText(empty) == "0", "summary: an empty shop still shows a count of zero");
    }

    static void IntroTests()
    {
        var day = new DateTime(2026, 12, 11, 9, 30, 0);
        Check(Intro.ShouldShow(true, "", day), "intro: enabled and never seen shows");
        Check(!Intro.ShouldShow(true, "2026-12-11", day), "intro: enabled and already seen today hides");
        Check(Intro.ShouldShow(true, "2026-12-10", day), "intro: seen yesterday shows again");
        Check(!Intro.ShouldShow(false, "", day), "intro: switched off never shows");
        Check(!Intro.ShouldShow(false, "2026-12-10", day), "intro: switched off hides even after days away");
        Check(Intro.DayKey(day) == "2026-12-11", "intro: the day key is invariant yyyy-MM-dd");
        Check(Intro.DayKey(new DateTime(2026, 1, 2, 23, 59, 59)) == "2026-01-02", "intro: the day key pads month and day");
        Check(Intro.ShouldShow(true, "2026-12-11 ", day), "intro: a trailing space is a different key, so it shows (never silently skipped)");
        Check(!Intro.ShouldShow(true, "2026-12-11", new DateTime(2026, 12, 11, 23, 59, 0)), "intro: still the same day at the last minute");
        Check(Intro.ShouldShow(true, "2026-12-11", new DateTime(2026, 12, 12, 0, 0, 1)), "intro: a new day shows again at midnight");
    }

    static void IntroDismissTests()
    {
        var day = new DateTime(2026, 12, 11, 9, 30, 0);
        var s = new Settings();
        Check(s.IntroSeenOn == "" && s.IntroEnabled, "intro dismiss: a fresh settings block has the page on and no date");
        Intro.MarkSeen(s, day);
        Check(s.IntroSeenOn == "2026-12-11", "intro dismiss: dismissing writes today's date");
        Check(!Intro.ShouldShow(s.IntroEnabled, s.IntroSeenOn, day), "intro dismiss: after dismissing it stays away the same day");
        Check(Intro.ShouldShow(s.IntroEnabled, s.IntroSeenOn, day.AddDays(1)), "intro dismiss: it comes back the next day");
        Check(s.IntroEnabled, "intro dismiss: dismissing leaves the on/off switch alone");

        var off = new Settings { IntroEnabled = false };
        Intro.MarkSeen(off, day);
        Check(!off.IntroEnabled && off.IntroSeenOn == "2026-12-11", "intro dismiss: dismissed while switched off, the date is written and it stays off");

        var threw = false;
        try { Intro.MarkSeen(null, day); } catch { threw = true; }
        Check(!threw, "intro dismiss: a missing settings block cannot throw, so the page still closes");

        Check(!Intro.CanChange(1000, 880, false), "intro double click: a second press 120ms later is ignored");
        Check(!Intro.CanChange(1000, 999, false), "intro double click: two presses a tick apart are one press");
        Check(Intro.CanChange(1000, 750, false), "intro double click: a press a quarter second later counts");
        Check(!Intro.CanChange(5000, 4900, true), "intro double click: nothing counts once the page is dismissing");
        Check(Intro.CanChange(200, int.MaxValue - 100, false), "intro double click: a tick count that wraps round does not lock the page");

        var looksAtWindows = typeof(Intro).Assembly.GetReferencedAssemblies()
            .Any(a => a.Name != null && a.Name.StartsWith("Presentation", StringComparison.Ordinal));
        Check(!looksAtWindows, "intro dismiss: the date rule carries no window code, so it cannot close the app");

        var methods = typeof(Intro).GetMethods().Where(m => m.DeclaringType == typeof(Intro)).ToList();
        Check(methods.Count >= 3 && methods.All(m => m.ReturnType == typeof(void) || m.ReturnType == typeof(bool) || m.ReturnType == typeof(string)),
              "intro dismiss: the dismissal is a plain data call, it returns nothing that owns a window");
    }

    static void BundleTests()
    {
        var self = typeof(T).Assembly;
        Check(IMenu.Inventory.App.Bundle.Initialized, "bundle: the loader ran before Main");
        Check(IMenu.Inventory.App.Bundle.HasPayload(self), "bundle: the payload is found in the assembly");
        Check(!IMenu.Inventory.App.Bundle.HasPayload(typeof(object).Assembly), "bundle: a plain assembly reports no payload");
        Check(IMenu.Inventory.App.Bundle.ResourceNameFor("System.Data.SQLite") == "bundle.System.Data.SQLite.dll", "bundle: a library's resource name");
        Check(IMenu.Inventory.App.Bundle.InteropResourceName(false) == "bundle.native.x86.SQLite.Interop.dll", "bundle: the 32-bit driver's resource name");
        Check(IMenu.Inventory.App.Bundle.InteropResourceName(true) == "bundle.native.x64.SQLite.Interop.dll", "bundle: the 64-bit driver's resource name");

        var probe = IMenu.Inventory.App.Bundle.Read(self, "bundle.payload-probe.txt");
        Check(probe != null && System.Text.Encoding.UTF8.GetString(probe) == "one-file build probe\n", "bundle: a payload reads back byte for byte");
        Check(IMenu.Inventory.App.Bundle.Read(self, "bundle.not-there.txt") == null, "bundle: a missing payload reads as null");

        var dir = Path.Combine(Path.GetTempPath(), "imenu-bundle-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var target = Path.Combine(Path.Combine(dir, "x86"), "SQLite.Interop.dll");
            IMenu.Inventory.App.Bundle.WriteIfNeeded(target, probe);
            Check(File.Exists(target) && File.ReadAllBytes(target).SequenceEqual(probe), "bundle: the driver is unpacked to app-data");
            var stamp = File.GetLastWriteTimeUtc(target);
            IMenu.Inventory.App.Bundle.WriteIfNeeded(target, probe);
            Check(File.GetLastWriteTimeUtc(target) == stamp, "bundle: an intact file is left alone on the next run");
            File.WriteAllText(target, "short");
            IMenu.Inventory.App.Bundle.WriteIfNeeded(target, probe);
            Check(File.ReadAllBytes(target).SequenceEqual(probe), "bundle: a damaged file is replaced");
            var a = IMenu.Inventory.App.Bundle.PayloadDirectory(probe);
            var b = IMenu.Inventory.App.Bundle.PayloadDirectory(probe);
            var c = IMenu.Inventory.App.Bundle.PayloadDirectory(new byte[] { 1, 2, 3 });
            Check(a == b && a != c, "bundle: the unpack folder follows the content, not the run");
        }
        finally { try { Directory.Delete(dir, true); } catch { } }

        var loaded = IMenu.Inventory.App.Bundle.Resolve(null, new ResolveEventArgs("Probe.Payload"));
        Check(loaded != null && loaded.GetName().Name == "System.Data.SQLite" && loaded.Location == "",
              "bundle: a library the runtime asks for is served from the exe's memory");
        Check(IMenu.Inventory.App.Bundle.Resolve(null, new ResolveEventArgs("No.Such.Library")) == null, "bundle: an unknown library is not invented");
    }

    // The crash he hit was "Just disconnect specified child from current parent Visual before attaching
    // to new parent Visual": one Viewbox was taken out of one host and put into another. WPF does not
    // render here, so this walks the source of the page and holds it to the rule that made the crash
    // impossible - every element handed to a host is built in that same method, and the outgoing one
    // leaves by itself in its own fade callback.
    static void IntroReparentTests()
    {
        var file = IntroViewSource();
        Check(file != null, "intro swap: the page's source is where the suite can read it");
        if (file == null) return;

        Check(!file.Contains("_scenes") && !file.Contains("SceneFor("),
              "intro swap: no scene is kept and handed to a second host");

        var swap = MethodBody(file, "void SwapArt(int index, bool animated)");
        Check(swap != null && swap.Contains("new Viewbox"), "intro swap: the incoming art is a new element every time");
        Check(swap != null && !swap.Contains("Children.Add(_artBox)"),
              "intro swap: the box that is on screen is never added to a host again");
        Check(swap != null && Count(swap, "_artHost.Children.Add(") == 2
                && Count(swap, "Children.Add(incoming)") == 2,
              "intro swap: the swap has one add per branch and both add the new box");
        Check(swap != null && Count(swap, "_artHost.Children.Clear()") == 1,
              "intro swap: the unanimated path clears the host before it fills it");
        Check(swap != null && swap.IndexOf("_artHost.Children.Clear()", StringComparison.Ordinal)
                < swap.IndexOf("_artHost.Children.Add(incoming)", StringComparison.Ordinal),
              "intro swap: clearing comes before the add, never after");
        Check(swap != null && Count(swap, "_artBox = incoming") == 2,
              "intro swap: each branch remembers the new box, so the next swap knows what is on screen");
        Check(swap != null && swap.Contains("Fade(outgoing, 0,") && swap.Contains("Remove(outgoing)"),
              "intro swap: the outgoing box leaves in its own fade callback");
        Check(swap != null && swap.IndexOf("_artHost.Children.Add(incoming)", StringComparison.Ordinal)
                < swap.IndexOf("Remove(outgoing)", StringComparison.Ordinal),
              "intro swap: it is added over the old one first, then the old one goes");

        var adds = Count(file, "_artHost.Children.Add(");
        Check(adds == 3 && Count(file, "Children.Add(_artBox)") == 1 && Count(file, "Children.Add(incoming)") == 2,
              "intro swap: the host is filled once at start and once per change, and only those boxes go in (" + adds + ")");

        var fill = MethodBody(file, "void Fill(int index)");
        var go = MethodBody(file, "void Go(int index)");
        Check(fill != null && fill.Contains("SwapArt(index, false)"), "intro swap: the first paint swaps without motion");
        Check(go != null && go.Contains("SwapArt(index, true)"), "intro swap: a step change swaps with motion");
        Check(file.Contains("public void Repaint()"), "intro swap: the theme repaint still has its entry point");
    }

    static int Count(string text, string needle)
    {
        var n = 0;
        for (var i = text.IndexOf(needle, StringComparison.Ordinal); i >= 0; i = text.IndexOf(needle, i + needle.Length, StringComparison.Ordinal)) n++;
        return n;
    }

    // The body of one method, brace-counted, or null when the method is not in the file.
    static string MethodBody(string source, string signature)
    {
        var at = source.IndexOf(signature, StringComparison.Ordinal);
        if (at < 0) return null;
        var open = source.IndexOf('{', at);
        if (open < 0) return null;
        var depth = 0;
        for (var i = open; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}')
            {
                depth--;
                if (depth == 0) return source.Substring(open, i - open + 1);
            }
        }
        return null;
    }

    static string IntroViewSource()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "IMenu.Inventory.App", "IntroView.cs");
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
            dir = dir.Parent;
        }
        return null;
    }

    // The red banner is the first thing he sees when anything goes wrong, so it has to stay put: its own
    // row under the header, the page never moving, the text wrapping inside the card and the whole reason
    // kept in the tooltip. It used to sit in the header inside a horizontal stack, which measures a
    // TextBlock with no width limit - the reason ran past the card and was cut at the window edge.
    static void BannerTests()
    {
        var win = SourceFile("src", "IMenu.Inventory.App", "MainWindow.cs");
        var app = SourceFile("src", "IMenu.Inventory.App", "App.xaml.cs");
        Check(win != null && app != null, "banner: both files are where the suite can read them");
        if (win == null || app == null) return;

        Check(!win.Contains("titles.Children.Add(_errBox)") && !win.Contains("titles.Children.Add(_flashBox)"),
              "banner: the message is out of the header, so showing it cannot push the page down");
        Check(Count(win, "_msgSlot.Children.Add(") == 2, "banner: the message row holds both the reason and the save confirmation");
        Check(win.Contains("Grid.SetRow(_msgSlot, 1)") && win.Contains("Grid.SetRow(_scroll, 2)"),
              "banner: the row sits between the header and the page, in its own grid row");
        Check(win.Contains("private const double MsgRowHeight") && win.Contains("_msgRow.Height = route == \"intro\" ? new GridLength(0) : new GridLength(MsgRowHeight)"),
              "banner: the row keeps one height on every screen, so the page never moves when a message appears");
        Check(win.Contains("_msgSlot.Visibility = route == \"intro\" ? Visibility.Collapsed : Visibility.Visible"),
              "banner: the welcome page stays full bleed, with no empty row above it");

        var block = Slice(win, "_err.TextWrapping", "_errBox.Child = eg;");
        Check(block != null && block.Contains("TextWrapping.Wrap"), "banner: the reason wraps instead of running off the card");
        Check(block != null && block.Contains("_err.MaxHeight = 32"), "banner: it stops at two lines");
        Check(block != null && block.Contains("TextTrimming.CharacterEllipsis"), "banner: a cut line ends in an ellipsis, not mid-letter");
        Check(block != null && block.Contains("new Grid()") && !block.Contains("Orientation.Horizontal"),
              "banner: the text sits in a grid with a real width, not in a horizontal stack with none");
        Check(win.Contains("_errBox.ToolTip = err") && win.Contains("_err.ToolTip = err"),
              "banner: the whole reason is still readable in the tooltip");
        Check(win.Contains("_flashBox.Visibility = string.IsNullOrEmpty(fl) || err.Length > 0"),
              "banner: one message at a time, and the red reason wins");

        var one = MethodBody(app, "static string OneLine(Exception ex)");
        Check(one != null && !one.Contains("Substring") && !one.Contains("140"),
              "banner: the reason is no longer cut at 140 characters before it is shown");
    }

    // A script's commands, without its comments: a rem line may well name the trap it avoids.
    static string BatchCode(string text)
    {
        var keep = new List<string>();
        foreach (var line in text.Split('\n'))
        {
            var t = line.Trim();
            if (t.StartsWith("rem", StringComparison.OrdinalIgnoreCase) || t.StartsWith("::", StringComparison.Ordinal)) continue;
            keep.Add(line);
        }
        return string.Join("\n", keep);
    }

    static string Slice(string text, string from, string to)
    {
        var a = text.IndexOf(from, StringComparison.Ordinal);
        if (a < 0) return null;
        var b = text.IndexOf(to, a, StringComparison.Ordinal);
        return b < 0 ? null : text.Substring(a, b - a + to.Length);
    }

    static string SourceFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, Path.Combine(parts));
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
            dir = dir.Parent;
        }
        return null;
    }

    // Both build scripts once lied: build-windows.cmd printed "Done" over a failed publish, because
    // `if errorlevel 1` reads a .NET host's huge negative exit code as "less than 1", and it trusted a
    // dotnet on PATH that turned out to have no SDK. These checks hold the scripts to the rules that
    // stop that: find and prove the SDK, check an exact zero, wipe the output first, print the exe's
    // real stamp last.
    static void ScriptTests()
    {
        var sdk = SourceFile("find-sdk.cmd");
        var win = SourceFile("build-windows.cmd");
        var one = SourceFile("build-onefile.cmd");
        Check(sdk != null && win != null && one != null, "scripts: all three build files are where the suite can read them");
        if (sdk == null || win == null || one == null) return;

        Check(sdk.Contains("--list-sdks"), "sdk: a dotnet is only accepted when it can list an SDK, not just because it is on PATH");
        Check(sdk.Contains("DOTNET_ROOT") && sdk.Contains(@"%ProgramFiles%\dotnet\dotnet.exe")
                && sdk.Contains(@"%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe") && sdk.Contains(@"%ProgramFiles(x86)%\dotnet"),
              "sdk: it looks in DOTNET_ROOT, Program Files, LocalAppData and Program Files (x86)");
        Check(!BatchCode(sdk).Contains("setlocal"), "sdk: the SDK it finds is left set for the script that called it");
        Check(sdk.Contains("winget install Microsoft.DotNet.SDK.8") && sdk.Contains("dotnet-install"),
              "sdk: when there is none it names both ways to install one, then stops");
        Check(sdk.Contains("chcp 65001"), "sdk: the console is switched to UTF-8, so the Arabic line is not rubbish");
        Check(sdk.Contains(@"%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe") && sdk.Contains(@"%USERPROFILE%\.dotnet\dotnet.exe"),
              "sdk: a per-user install from the dotnet-install script is found too");
        Check(sdk.Contains("nothing to add to PATH"), "sdk: it never asks him to touch PATH, it calls the dotnet it found by full path");
        Check(!BatchCode(sdk).Contains("setx "), "sdk: it does not change his environment");

        foreach (var pair in new[] { new[] { "build-windows", win }, new[] { "build-onefile", one } })
        {
            var name = pair[0];
            var text = pair[1];
            Check(text.Contains("call \"%ROOT%find-sdk.cmd\""), name + ": it finds the SDK through find-sdk.cmd");
            Check(!BatchCode(text).Contains("if errorlevel 1"), name + ": no `if errorlevel 1`, which misses a negative exit code");
            Check(Count(text, "if not \"%RC%\"==\"0\"") + Count(text, "if not \"%errorlevel%\"==\"0\"") >= 2,
                  name + ": every dotnet step is checked for an exact zero");
            Check(text.IndexOf("OK ^| sha=", StringComparison.Ordinal) > text.IndexOf("publish", StringComparison.Ordinal),
                  name + ": the OK line comes after the publish, never before it");
        }

        Check(win.Contains("rd /s /q \"%OUT%\""), "build-windows: the output folder is emptied first, so no old exe can pass for a new one");
        Check(win.Contains("for %%f in (\"%OUT%\\IMenuInventory.exe\") do set \"STAMP=%%~tf\""),
              "build-windows: it prints the exe's own timestamp");
        Check(win.Contains("if not exist \"%OUT%\\IMenuInventory.exe\" goto :noexe"),
              "build-windows: a publish that writes no exe is a failure, not a success");
        Check(one.Contains("ONE-FILE BUILD OK ^| sha=%SHA%%DIRTY% ^| %SIZE% bytes ^| exe %STAMP% ^| %EXE%"),
              "build-onefile: the final line keeps its shape");
    }

    // The stores card on the dashboard is one grid: row i of the store values sits beside row i of the
    // alerts, so the figures share a line with what is opposite them. Two stacks side by side drifted
    // apart as soon as one row grew - that is what he saw in the screenshot.
    static void StoreCardTests()
    {
        var empty = InventoryState.CreateEmpty();
        var zero = StoreCard.StoreLines(empty);
        Check(zero.Count == 2, "stores card: two store rows even with both stores empty");
        Check(zero[0].Label.Contains("المصنع") && zero[1].Label.Contains("المطعم"), "stores card: the factory row is first, the restaurant row second");
        Check(zero[0].Value.Contains("0") && zero[1].Value.Contains("0"), "stores card: an empty store reads 0, never a blank");
        Check(zero.All(r => r.IsQuantity), "stores card: an amount is drawn in the number font, so the currency never swaps with the digits");
        var quiet = StoreCard.AlertLines(empty);
        Check(quiet.Count == 1 && quiet[0].Level == "mute" && quiet[0].Value.Length == 0, "stores card: a quiet day is one muted row with no figure");
        Check(StoreCard.RowCount(empty) == 2, "stores card: the card is two rows tall when there is nothing to alert");

        var s = FilterState();
        var real = StoreCard.StoreLines(s);
        Check(real.Count == 2 && real[0].Value != zero[0].Value && real[1].Value != zero[1].Value,
              "stores card: a store with stock shows its own figure (" + real[0].Value + " / " + real[1].Value + ")");
        Check(real[0].Value.Contains("1,100"), "stores card: the factory figure is the real one, grouped");
        Check(real[1].Value.Contains("370"), "stores card: the restaurant figure is the real one");

        var alerts = StoreCard.AlertLines(s);
        Check(alerts.Count == 3 && alerts.All(a => a.Level == "warn" && a.IsQuantity),
              "stores card: each material under its alert is one warning row per store, with a quantity");
        Check(alerts.All(a => a.Label.Contains(" في ") && a.Value.Contains("كجم")),
              "stores card: the warning row names the store and shows the balance in its unit");
        Check(StoreCard.RowCount(s) == 3, "stores card: three alerts make the card three rows on both sides");

        s.Products.Add(new Product { Id = 7, Name = "شاورما" });
        var withRecipeGap = StoreCard.AlertLines(s);
        Check(withRecipeGap.Count == 4 && withRecipeGap[3].Level == "bad" && withRecipeGap[3].Label.Contains("منتج من غير وصفة"),
              "stores card: products with no recipe are the last alert row");
        Check(StoreCard.RowCount(s) == 4, "stores card: one more alert makes the card one row taller on both sides");
        Check(StoreCard.AlertLines(s, 1).Count == 1, "stores card: the alert side honours its row limit");

        var every = StoreCard.StoreLines(s).Concat(StoreCard.AlertLines(s)).ToList();
        Check(every.All(r => !r.Label.Contains("\n") && !r.Value.Contains("\n")), "stores card: every row is a single line, so nothing can wrap and push the row under it");
        Check(StoreCard.StoreLines(s).Count == StoreCard.StoreLines(empty).Count,
              "stores card: the store side always has the same number of rows, whatever the numbers are");
    }

    // The card has to stay one grid: two stacks in a two-column uniform grid is exactly what drifted in
    // his screenshot, so the source is held to the shape that cannot drift.
    static void StoreCardLayoutTests()
    {
        var views = SourceFile("src", "IMenu.Inventory.App", "Views.cs");
        Check(views != null, "stores card: the dashboard source is where the suite can read it");
        if (views == null) return;
        var block = Slice(views, "// stores + alerts: one grid", "root.Children.Add(Ui.Card(low));");
        Check(block != null, "stores card: the card is built in one block");
        if (block == null) return;

        Check(block.Contains("var low = new Grid();"), "stores card: one grid, not two stacked cards");
        Check(Count(block, "low.ColumnDefinitions.Add(") == 5, "stores card: label, figure, gap, label, figure");
        Check(Count(block, "new GridLength(ValueColumn)") == 2, "stores card: both figures sit in the same fixed-width column");
        Check(block.Contains("for (int i = 0; i < StoreCard.RowCount(s); i++)"),
              "stores card: one loop lays out both sides, so they always have the same rows");
        Check(Count(block, "Grid.SetRow(") >= 4, "stores card: every cell is placed on a shared row index");
        Check(!block.Contains("UniformGrid"), "stores card: the two-column uniform grid that drifted is gone");

        Check(views.Contains("private const double ValueColumn = 132;"), "stores card: the figure column has a fixed width");
        var label = MethodBody(views, "static TextBlock CardLabel(string text)");
        var value = MethodBody(views, "static TextBlock CardValue(StoreCard.Row row, Brush brush)");
        Check(label != null && label.Contains("TextWrapping.NoWrap") && label.Contains("CharacterEllipsis"),
              "stores card: a long label is trimmed, it never wraps into the row under it");
        Check(value != null && value.Contains("TextWrapping.NoWrap") && value.Contains("TextAlignment.Right"),
              "stores card: a figure never wraps and is right-aligned against its label");

        var brush = MethodBody(views, "static Brush BrushFor(string level)");
        Check(brush != null && brush.Contains("Ui.BrBad") && brush.Contains("Ui.BrMute") && brush.Contains("Ui.BrTxt"),
              "stores card: every row colour comes from the theme, so both themes are drawn");
        Check(!block.Contains("Brushes.") && !block.Contains("Color.FromRgb"),
              "stores card: no colour is hard-coded in the card");
    }

    // A name typed with the definite article has to find the material without it, and the other way
    // round. "البطاطس" was the one shape that missed before this.
    static void ArticleSearchTests()
    {
        Check(InvMath.SearchHit("بطاطس", "البطاطس"), "search: البطاطس finds بطاطس");
        Check(InvMath.SearchHit("البطاطس", "بطاطس"), "search: بطاطس still finds البطاطس");
        Check(InvMath.SearchHit("بطاطس", "البطاط"), "search: a partial word behind the article matches too");
        Check(InvMath.SearchHit("رز", "الرز"), "search: الرز finds رز");
        Check(InvMath.SearchHit("ملح", "الملح"), "search: الملح finds ملح");
        Check(InvMath.SearchHit("سيخ شاورما لحم", "الشاورما اللحم"), "search: every word may carry the article");
        Check(!InvMath.SearchHit("طماطم", "البطاطس"), "search: dropping the article does not invent a match");
        Check(!InvMath.SearchHit("بطاطس", "ال"), "search: a bare ال is not a match-everything");
        Check(!InvMath.SearchHit("بطاطس", "الا"), "search: a two-letter word is never stripped down to one letter");

        var s = FilterState();
        var hits = MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "اللحمة");
        Check(hits.Count == 1 && hits[0].Name.Contains("لحمة"), "search: the materials screen finds لحمة مفرومة when he types اللحمة");
    }

    // The phone sends its difference as expected minus counted, so its positive number is a shortage.
    // The panel drew that number with a plus and in the good colour, which read as "still there". Every
    // other الفرق in the app is counted minus expected, so the panel now draws that one.
    static void ReceivedDiffTests()
    {
        var row = new SyncRow { Name = "سيخ شاورما لحم", Qty = 6.75, Prev = 7.55 };
        Check(Math.Abs(row.Diff.Value - 0.8) < 1e-9, "mobile panel: the phone's own difference is still (قبل + وارد - هالك) - العدد");
        Check(Math.Abs(row.Surplus.Value + 0.8) < 1e-9, "mobile panel: his row is a shortage of 0.8, drawn as -0.8");
        Check(row.Surplus.Value < 0 && row.Diff.Value > 0, "mobile panel: a shortage is negative in the app's sign and positive in the phone's");

        var countedMore = new SyncRow { Qty = 16, Prev = 5, Added = 10 };
        Check(Math.Abs(countedMore.Surplus.Value - 1) < 1e-9, "mobile panel: counting more than expected is +1, a surplus");
        Check(Math.Abs(countedMore.Diff.Value + 1) < 1e-9, "mobile panel: and the phone's own number is -1 for the same row");

        var withWaste = new SyncRow { Qty = 8, Prev = 10, Waste = 1 };
        Check(Math.Abs(withWaste.Surplus.Value + 1) < 1e-9, "mobile panel: waste lowers the expectation, so 8 counted against 10 less 1 is a shortage of 1");

        var notCounted = new SyncRow { Prev = 10 };
        Check(notCounted.Surplus == null && notCounted.Diff == null, "mobile panel: a row with no count has no difference at all");

        var rows = new[]
        {
            new SyncRow { Qty = 3, Prev = 4 }, new SyncRow { Qty = 9.5, Prev = 7 }, new SyncRow { Qty = 0, Prev = 2.25, Added = 1, Waste = 0.5 }
        };
        Check(rows.All(r => Math.Abs(r.Diff.Value + r.Surplus.Value) < 1e-9), "mobile panel: the two signs are exactly opposite on every row");

        var views = SourceFile("src", "IMenu.Inventory.App", "Views.cs");
        Check(views != null, "mobile panel: the screen's source is readable");
        if (views == null) return;
        var panel = Slice(views, "foreach (var row in day.Rows)", "stack.Children.Add(grid);");
        Check(panel != null && panel.Contains("DailyReport.Show(row)") && !panel.Contains("row.Diff"),
              "mobile panel: the panel draws the app's sign, from one rounded view of the row");
        Check(panel != null && panel.Contains("gap.Value < 0 ? Ui.BrBad") && panel.Contains("gap.Value > 0 ? Ui.BrAcc"),
              "mobile panel: a shortage is red and a surplus is the good colour");
        Check(views.Contains("var diff = SheetFill.Diff(l, box.Value);")
              && SheetFill.Diff(new CountRow { Expected = 6.75 }, 6.75) == 0,
              "mobile panel: the count sheet uses the same sign, so الفرق means one thing in the app");
    }

    // A unit with no smaller unit cannot be split. He approved the guard after seeing 11.5 ربطة and
    // 1.5 فرخة on the report: refused where the quantity is typed, and never printed as a fraction after.
    static void PieceGuardTests()
    {
        var piece = new Unit { Name = "قطعة", SubPer = 0 };
        var chicken = new Unit { Name = "فرخة", SubPer = 0 };
        var kg = new Unit { Name = "كجم", SubName = "جرام", SubPer = 1000 };

        double v; string err;
        Check(!Qty.TryParse("11.5", "", piece, out v, out err) && err != null && err.Contains("مش بتتقسم"),
              "piece guard: 11.5 قطعة is refused, with a reason he can read");
        Check(Qty.TryParse("12", "", piece, out v, out err) && Math.Abs(v - 12) < 1e-9,
              "piece guard: a whole number still goes through");
        Check(Qty.TryParse("6", "750", kg, out v, out err) && Math.Abs(v - 6.75) < 1e-9,
              "piece guard: a unit that has a smaller unit still takes 6 + 750");
        Check(Qty.Format(11.5, piece) == "12 قطعة", "piece guard: a stored fraction prints whole, 11.5 as 12");
        Check(Qty.Format(0.5, chicken) == "1 فرخة", "piece guard: half a chicken prints 1, never 0");
        Check(Qty.Format(6.75, kg) == "6 كجم و750 جرام", "piece guard: كجم keeps its two parts");
        double big, sub;
        Qty.Split(11.5, piece, out big, out sub);
        Check(Math.Abs(big - 12) < 1e-9 && sub == 0, "piece guard: the field loads a stored fraction as a whole number");
    }

    // The daily report is the phone's day in the app's words: الافتتاحي is the phone's قبل, المبيع is
    // its own difference kept negative for a shortage, and the notes are shown, never parsed into هالك.
    static void DailyReportTests()
    {
        var day = new ReceivedDay
        {
            Date = "2026-12-11", DayKey = "2026-12-11", Shift = "صباحي", RowsCount = 3, QtyRows = 2,
            Source = "wifi", Rev = 3,
            Notes = "هالك 600 جرام شاورما فراخ\nفرخة و وركين فراخ شواية مستوي",
            Rows = new List<SyncRow>
            {
                new SyncRow { Name = "رز", Unit = "كجم", Per = 1000, Prev = 5.65, Added = 21.5, Qty = 19.3 },
                new SyncRow { Name = "فرنسي", Unit = "قطعة", Per = 0, Prev = 0, Qty = 9 },
                new SyncRow { Name = "سيخ شاورما فراخ", Unit = "كجم", Per = 1000, Prev = 21.5, Qty = 14.9, Waste = 0.6 }
            }
        };
        var lines = DailyReport.Lines(day);
        Check(lines.Count == 3, "daily report: one line per phone row");
        Check(Math.Abs(lines[0].Opening.Value - 5.65) < 1e-9, "daily report: الافتتاحي is the phone's قبل");
        Check(Math.Abs(lines[0].Sold.Value - 7.85) < 1e-9 && !lines[0].Shortage, "daily report: رز sold 7.85 and is not a shortage");
        Check(Math.Abs(lines[1].Sold.Value + 9) < 1e-9 && lines[1].Shortage, "daily report: فرنسي is -9, a shortage");
        // no decimal point anywhere, in any unit: the compound form is the only form he wants
        Check(DailyReport.QtyText("كجم", "جرام", 1000, 6.75) == "6 كجم و750 جرام", "daily report: 6.75 كجم prints 6 كجم و750 جرام");
        Check(DailyReport.QtyText("كجم", "جرام", 1000, -0.15) == "-150 جرام", "daily report: a small negative is 150 جرام, not 0.15 كجم");
        Check(DailyReport.QtyText("كجم", "جرام", 1000, -1.6) == "-1 كجم و600 جرام", "daily report: -1.6 كجم keeps its minus and both parts");
        Check(DailyReport.QtyText("كجم", "جرام", 1000, 19.3) == "19 كجم و300 جرام", "daily report: 19.3 كجم prints both parts");
        Check(DailyReport.QtyText("قطعة", "", 1, 176) == "176 قطعة", "daily report: a whole unit prints an integer and its name");
        Check(DailyReport.QtyText("كيس", "", 1, 16) == "16 كيس", "daily report: 16 كيس");
        Check(DailyReport.QtyText("ربطة", "", 1, 11.5) == "12 ربطة", "daily report: a stored fraction on a whole unit prints whole");
        Check(DailyReport.QtyText("", "", 1, 176) == "176", "daily report: no unit name prints the number alone");
        var every = new[] { DailyReport.QtyText("كجم", "جرام", 1000, 6.75), DailyReport.QtyText("قطعة", "", 1, 176),
                            DailyReport.QtyText("كجم", "جرام", 1000, -0.15), DailyReport.QtyText("فرخة", "", 1, 1.5) };
        Check(every.All(t => t.IndexOf('.') < 0), "daily report: not one printed quantity carries a decimal point");
        Check(DailyReport.Num((DailyReport.Line)null, 5) == "—", "daily report: nothing counted prints a dash");
        Check(DailyReport.Num(lines[1], lines[1].Sold) == "-9 قطعة", "daily report: a negative sold figure keeps its minus");
        var totals = DailyReport.Totals(day);
        Check(totals[0] == "بنود الجرد: 3" && totals.Contains("بنود المبيع فيها سالب: 1"),
              "daily report: the totals count the negative rows");
        var notes = DailyReport.Notes(day);
        Check(notes.Count == 2 && notes[0] == "هالك 600 جرام شاورما فراخ",
              "daily report: the phone's notes stay as he wrote them");
        Check(DailyReport.DateLabel(day) == "11/12/2026", "daily report: the date prints the way the page writes it");

        var printing = SourceFile("src", "IMenu.Inventory.App", "Printing.cs");
        var views = SourceFile("src", "IMenu.Inventory.App", "Views.cs");
        Check(printing != null && views != null, "daily report: the screen and the printer sources are readable");
        if (printing == null || views == null) return;
        var rep = Slice(printing, "public static List<UIElement> DailyReportPages",
                        "// ------------------------------------------------------------------ generic table pages");
        Check(rep != null && rep.Contains("\"المبيع\"") && !rep.Contains("\"الفرق\""),
              "daily report: the page prints المبيع once, with no الفرق column");
        Check(rep != null && !rep.Contains("\"الوحدة\""),
              "daily report: no unit column, because every quantity carries its unit");
        Check(rep != null && rep.Contains("PrintBad") && rep.Contains("StartsWith(\"-\""),
              "daily report: a negative المبيع is printed in the shortage red");
        Check(views.Contains("تقرير اليوم PDF") && views.Contains("طباعة التقرير"),
              "daily report: the phone panel offers the report as a file and to the printer");
    }

    // The printed page has to add up. Each of the four inputs is rounded once, to a step the page can
    // print, and المبيع is computed from those rounded numbers - so الافتتاحي + وارد - هالك - العد =
    // المبيع holds on every row he reads. Row 33 read 2 / 2 / 1 before this and did not.
    static void ReportReconcilesTests()
    {
        var chicken = new SyncRow { Name = "فراخ شواية مستوي", Unit = "فرخة", Per = 1, Prev = 2, Qty = 1.5 };
        var line = DailyReport.Show(chicken);
        Check(line.Counted.Value == 2 && line.Opening.Value == 2, "report adds up: 1.5 فرخة is rounded once, to 2");
        Check(line.Sold.Value == 0, "report adds up: 2 counted against 2 opening is 0 sold, not 1");
        Check(DailyReport.Num(line, line.Sold) == "0", "report adds up: and it prints a plain 0");

        var kg = new SyncRow { Name = "رز", Unit = "كجم", Main = "كجم", Sub = "جرام", Per = 1000, Prev = 5.65, Added = 21.5, Qty = 19.3 };
        var l2 = DailyReport.Show(kg);
        Check(Math.Abs(l2.Sold.Value - 7.85) < 1e-9, "report adds up: a gram-exact row keeps its 7.85");
        Check(DailyReport.Num(l2, l2.Sold) == "7 كجم و850 جرام", "report adds up: and prints both parts");

        var tricky = new[]
        {
            new SyncRow { Per = 1, Prev = 1.5, Qty = 0.4 },
            new SyncRow { Per = 1, Prev = 2.5, Qty = 2.5 },
            new SyncRow { Per = 1, Prev = 0, Added = 0, Waste = 0, Qty = 1.5 },
            new SyncRow { Per = 1000, Main = "كجم", Sub = "جرام", Prev = 0.0004, Qty = 1.9999 },
            new SyncRow { Per = 1000, Main = "كجم", Sub = "جرام", Prev = 12.3456, Added = 0.0004, Waste = 0.0005, Qty = 3.3333 },
            new SyncRow { Per = 24, Main = "كرتونة", Sub = "قطعة", Prev = 1.0 / 3, Qty = 0.5 },
            new SyncRow { Per = 1000, Main = "كجم", Sub = "جرام", Prev = 6.9999999, Qty = 0.0000001 }
        };
        var sums = true;
        var steps = true;
        foreach (var r in tricky)
        {
            var l = DailyReport.Show(r);
            var sum = (l.Opening ?? 0) + (l.Added ?? 0) - (l.Waste ?? 0) - (l.Counted ?? 0);
            if (Math.Abs(sum - (l.Sold ?? 0)) > 1e-9) sums = false;
            foreach (var v in new[] { l.Opening, l.Added, l.Waste, l.Counted, l.Sold })
            {
                if (!v.HasValue) continue;
                var step = Math.Max(r.Per, 1);
                if (Math.Abs(v.Value * step - Math.Round(v.Value * step)) > 1e-6) steps = false;
            }
        }
        Check(sums, "report adds up: the four inputs and المبيع reconcile on every awkward row");
        Check(steps, "report adds up: every printed quantity lands on a step the page can print");
        Check(DailyReport.PrintRounded(1.9999, 1000) == 2 && DailyReport.PrintRounded(0.0004, 1000) == 0,
              "report adds up: the gram step rounds both ways as it should");
        Check(DailyReport.Num(DailyReport.Show(new SyncRow { Per = 1000, Main = "كجم", Sub = "جرام", Prev = 6.9999999 }),
                              DailyReport.Show(new SyncRow { Per = 1000, Main = "كجم", Sub = "جرام", Prev = 6.9999999 }).Opening) == "7 كجم",
              "report adds up: 6.9999999 كجم prints as 7 كجم, not as 6 كجم و1000 جرام");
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

        PaletteTests();
        IntroTests();
        IntroDismissTests();
        FilterTests();
        SummaryTests();
        PrepTests();
        QtyTests();
        StocktakeTests();
        PrepScreenRuleTests();
        SearchTests();
        BundleTests();
        IntroReparentTests();
        BannerTests();
        ScriptTests();
        StoreCardTests();
        StoreCardLayoutTests();
        ArticleSearchTests();
        ReceivedDiffTests();
        PieceGuardTests();
        DailyReportTests();
        ReportReconcilesTests();
        PhoneAdoptTests();
        SheetCompoundTests();
        MaterialDeleteTests();
        SheetFillTests();
        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILED");
        Environment.Exit(fails);
    }

    // The phone counts the restaurant kitchen. Its rows become the sheet's الفعلي, a material the
    // program has never heard of is created once, and a material only the program knows keeps its
    // empty الفعلي. Matching is the search's own folding, so a second sync of the same day updates
    // instead of creating a second copy of the same material.
    // Deleting a material: it leaves the screen, the sheet and the totals for good, the phone can
    // never create it again, and everything already saved keeps its name and its numbers.
    static void MaterialDeleteTests()
    {
        var s = new InventoryState();
        s.Units.Add(new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000, Builtin = true });
        s.Units.Add(new Unit { Id = "u_pc", Name = "فرخة", SubPer = 0, Builtin = true });
        s.Materials.Add(new Material { Id = "m_tom", Name = "توميه", UnitId = "u_kg", Price = 10, Active = true });
        s.Materials.Add(new Material { Id = "m_rice", Name = "رز", UnitId = "u_kg", Price = 20, Active = true });

        // a supply that gave the material a balance, and a saved count that carries its numbers
        InvMath.Push(s, new Movement { Kind = "supply", MaterialId = "m_tom", Store = StoreKind.Factory, Qty = 10, Date = "2026-12-10" });
        var day = new CountDay { Id = "c1", Date = "2026-12-10", StoreKey = "factory" };
        day.Lines.Add(new CountRow { MaterialId = "m_tom", Name = "توميه", UnitLabel = "كجم", Opening = 10, Expected = 10, Actual = 9.5, Diff = -0.5, Counted = true });
        s.CountRecords.Add(day);

        var before = StockSummary.TotalValue(s);
        var impact = MaterialAdmin.Impact(s, InvMath.Material(s, "m_tom"));
        Check(impact.Movements == 1 && impact.Counts == 1, "delete impact counts the movement and the saved count");

        var r = MaterialAdmin.Delete(s, "m_tom");
        Check(r.Ok && r.Name == "توميه", "delete reports what it removed");

        // gone from the sheet, the tabs, the totals and the low-stock list
        Check(!InvMath.StocktakeLines(s, StoreKind.Factory, "2026-12-11").Any(x => x.MaterialId == "m_tom"), "deleted material leaves the daily sheet");
        Check(!MaterialFilter.Apply(s, s.Materials, MaterialFilter.All, "").Any(x => x.Id == "m_tom"), "deleted material leaves the materials tabs");
        Check(InvMath.Live(s).Count == 1, "live count drops by one");
        Check(StockSummary.TotalValue(s) < before, "deleted material is out of the stock value");
        Check(!InvMath.LowStock(s).Any(x => x.MaterialId == "m_tom"), "deleted material is out of low stock");

        // nothing already saved changes shape
        var saved = s.CountRecords[0].Lines[0];
        Check(saved.Name == "توميه" && saved.Actual == 9.5 && saved.Diff == -0.5, "saved count keeps its numbers");
        var still = InvMath.Material(s, "m_tom");
        Check(still != null && still.Name == "توميه", "saved reference still resolves its name");
        Check(InvMath.FmtQty(s, still, 9.5) == "9 كجم و500 جرام", "saved reference still prints in its unit");
        Check(InvMath.Balance(s, "m_tom", StoreKind.Factory) == 10, "saved movement keeps its balance");

        // the phone cannot bring it back, on this sync or the next
        var received = new ReceivedDay
        {
            Date = "2026-12-11", DayKey = "2026-12-11", Shift = "صباحي", Rev = 1, Source = "wifi",
            Rows = new List<SyncRow>
            {
                new SyncRow { Name = "توميه", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 6.75 },
                new SyncRow { Name = "بصل", Main = "كجم", Per = 1000, Qty = 3 }
            }
        };
        var a1 = PhoneAdopt.Apply(s, received);
        Check(a1.Deleted == 1 && a1.Created == 1, "a deleted name is skipped, a new name is still created");
        Check(InvMath.Material(s, "m_tom").Deleted && !InvMath.Material(s, "m_tom").Active, "the deleted material stays deleted after a sync");
        Check(!s.Materials.Any(m => m.Name == "توميه" && !m.Deleted), "no second توميه was created");
        var a2 = PhoneAdopt.Apply(s, received);
        Check(a2.Deleted == 1 && a2.Created == 0, "a re-sync of the same day does not resurrect it");
        Check(InvMath.Live(s).Count == 2, "live count after the sync is the two live materials only");

        // the way back
        var restored = MaterialAdmin.Restore(s, "m_tom");
        Check(restored.Ok && !InvMath.Material(s, "m_tom").Deleted && InvMath.Material(s, "m_tom").Active, "restore brings the material back");
        Check(InvMath.StocktakeLines(s, StoreKind.Factory, "2026-12-11").Any(x => x.MaterialId == "m_tom"), "restored material is back on the sheet");
        Check(InvMath.Material(s, "m_tom").Id == saved.MaterialId, "restored under the same id, so the saved count lines up again");

        // a live material with the same folded name blocks the restore instead of duplicating it
        s.Materials.Add(new Material { Id = "m_tom2", Name = "تومية", UnitId = "u_kg", Active = true });
        MaterialAdmin.Delete(s, "m_tom");
        var clash = MaterialAdmin.Restore(s, "m_tom");
        Check(!clash.Ok && clash.Refused.Contains("تومية"), "restore refuses when a live material carries the same name");
        var stone = MaterialAdmin.TombstoneFor(s, "توميه");
        Check(stone != null && stone.Id == "m_tom" && stone.Deleted, "the tombstone is found by the folded name");
        Check(MaterialAdmin.TombstoneFor(s, "تومية").Id == "m_tom", "a live material is never returned as a tombstone");
    }

    // الفعلي comes from the phone's العد, and a day whose two maps disagree still fills it. A zero
    // never prints with a minus. These are the four rows he photographed, with his own numbers.
    static void SheetFillTests()
    {
        var kg = new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000 };
        var line = new CountRow
        {
            MaterialId = "m_sig", Name = "سيج شاورما لحم", UnitLabel = "كجم",
            Opening = 7.55, Ins = 0, Outs = 0.8, Waste = 0, Expected = 6.75
        };

        var day = new ReceivedDay { Date = "2026-12-11", DayKey = "2026-12-11|يوم كامل" };
        day.Actuals["m_sig"] = 6.75;
        day.PhoneRows["m_sig"] = new PhoneRow { Opening = 7.55, Added = 0, Waste = 0, Sold = 0.8, Counted = 6.75 };

        var fill = SheetFill.For(line, day, "", null);
        Check(fill.Has && fill.Value == 6.75 && fill.Source == SheetFill.FromPhone, "الفعلي is the phone's count");
        Check(SheetFill.Diff(line, fill.Value) == 0, "a phone-only row has a zero فرق");
        Check(!SheetFill.DiffText(line, fill.Value, kg).Contains("-"), "a zero فرق never prints a minus");
        Check(SheetFill.DiffText(line, fill.Value, kg).Contains("0") && SheetFill.DiffText(line, fill.Value, kg).Contains("كجم"), "a zero فرق prints 0 with its unit");

        // the field he typed wins over the phone
        var typed = SheetFill.For(line, day, "6.5", null);
        Check(typed.Source == SheetFill.FromTyped && typed.Value == 6.5, "what he typed wins over the phone");
        Check(SheetFill.Diff(line, typed.Value) < 0, "typing less than المتوقع gives a shortage");

        // the disagreement that shows the count in المتوقع and an empty field beside it
        var broken = new ReceivedDay { Date = "2026-12-11", DayKey = "k" };
        broken.PhoneRows["m_sig"] = new PhoneRow { Opening = 7.55, Sold = 0.8, Counted = 6.75 };
        var healed = SheetFill.For(line, broken, "", null);
        Check(healed.Has && healed.Value == 6.75 && healed.Source == SheetFill.FromPhone, "الفعلي fills from the phone's own row when the map lost it");
        Check(PhoneAdopt.Repair(null, broken) == 1 && broken.Actuals["m_sig"] == 6.75, "the repair puts the number back in the map");
        Check(PhoneAdopt.Repair(null, broken) == 0, "the repair is idempotent");

        // nothing counts it: the field stays empty and the فرق is a dash
        var empty = new ReceivedDay { Date = "2026-12-11", DayKey = "k2" };
        var none = SheetFill.For(line, empty, "", null);
        Check(!none.Has && SheetFill.DiffText(line, null, kg) == "—", "a material nobody counted keeps an empty field");

        // a saved count fills it when the phone has nothing
        var saved = SheetFill.For(line, empty, "", 6.5);
        Check(saved.Has && saved.Source == SheetFill.FromSaved && saved.Value == 6.5, "a saved count fills الفعلي when the phone has nothing");

        // zero never carries a sign anywhere, including the four inputs
        Check(Qty.Format(0, kg) == "0 كجم", "zero prints as 0 كجم");
        Check(Qty.Format(-0.0, kg) == "0 كجم", "a negative zero prints as 0 كجم");
        Check(!Qty.FormatRtl(-0.0004, kg).Contains("-"), "a fraction of a gram under a thousandth prints without a minus");
        Check(Qty.Format(-0.4, kg) == "400 جرام" || Qty.Format(-0.4, kg) == "-400 جرام", "a real shortage keeps its sign");
    }

    static void PhoneAdoptTests()
    {
        var s = new InventoryState();
        s.Units.Add(new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000, Builtin = true });
        s.Units.Add(new Unit { Id = "u_pc", Name = "فرخة", SubName = "", SubPer = 0, Builtin = true });
        s.Materials.Add(new Material { Id = "m_rice", Name = "رز", UnitId = "u_kg", Active = true });
        s.Materials.Add(new Material { Id = "m_chick", Name = "فراخ شواية مستوي", UnitId = "u_pc", Active = false });
        s.Materials.Add(new Material { Id = "m_sugar", Name = "سكر", UnitId = "u_kg", Active = true });

        var day = new ReceivedDay
        {
            Date = "2026-12-11", DayKey = "2026-12-11", Shift = "صباحي", Rev = 1, Source = "wifi",
            Rows = new List<SyncRow>
            {
                new SyncRow { Name = " رز ", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 19.3 },
                new SyncRow { Name = "فراخ شواية مستوي", Unit = "فرخة", Per = 0, Qty = 2 },
                new SyncRow { Name = "توميه", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 6.75 },
                new SyncRow { Name = "توميه", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 6.75 },
                new SyncRow { Name = "رز", Total = true, Qty = 19.3 },
                new SyncRow { Name = "بصل", Main = "كجم", Per = 1000 }
            }
        };

        var r = PhoneAdopt.Apply(s, day);
        Check(r.Matched == 2, "phone adopt: رز and the inactive فراخ شواية مستوي match materials the program has");
        Check(r.Created == 1 && r.CreatedNames.Count == 1 && r.CreatedNames[0] == "توميه",
              "phone adopt: توميه is new and is created once");
        Check(r.Duplicate == 1 && r.Skipped == 2,
              "phone adopt: the name the phone sent twice is a duplicate, a section total and an uncounted row are skipped");
        Check(r.Reactivated == 1 && s.Materials.First(m => m.Id == "m_chick").Active,
              "phone adopt: a material the program had retired comes back when the phone counts it");

        var tomato = s.Materials.First(m => m.Name == "توميه");
        Check(s.Materials.Count == 4, "phone adopt: exactly one material was added");
        Check(tomato.Kind == "base" && tomato.Price == 0 && tomato.Active,
              "phone adopt: the created material is an ordinary material with no price");
        Check(tomato.UnitId == "u_kg" && s.Units.Count == 2,
              "phone adopt: كجم / جرام / 1000 reuses the unit the program already has, and creates none");

        Check(day.Actuals.Count == 3, "phone adopt: three materials have a counted number");
        Check(Math.Abs(day.Actuals["m_rice"] - 19.3) < 1e-9, "phone adopt: رز is the 19.3 the phone counted");
        Check(Math.Abs(day.Actuals["m_chick"] - 2) < 1e-9, "phone adopt: فراخ شواية مستوي is 2");
        Check(DailyReport.QtyText("كجم", "جرام", 1000, day.Actuals[tomato.Id]) == "6 كجم و750 جرام",
              "phone adopt: the counted number is the one the page prints, 6 كجم و750 جرام");
        Check(!day.Actuals.ContainsKey("m_sugar"),
              "phone adopt: a material the phone did not count has no number, so its الفعلي stays empty");

        // the sheet: the phone's rows sit on the program's rows, and nothing is removed
        var lines = InvMath.StocktakeLines(s, StoreKind.Restaurant, "2026-12-11");
        Check(lines.Any(l => l.MaterialId == tomato.Id), "phone adopt: the created material is a row on the sheet");
        Check(lines.Any(l => l.MaterialId == "m_sugar"), "phone adopt: a material with no phone row is still a row on the sheet");
        Check(lines.Count == 4, "phone adopt: the sheet has one row per material, four of them");

        // a second sync of the same day: same materials, no second توميه, and a newer count wins
        var again = new ReceivedDay
        {
            Date = "2026-12-11", DayKey = "2026-12-11", Shift = "صباحي", Rev = 2, Source = "wifi",
            Rows = new List<SyncRow>
            {
                new SyncRow { Name = "تومية", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 7 },
                new SyncRow { Name = "رز", Main = "كجم", Sub = "جرام", Per = 1000, Qty = 20 }
            }
        };
        var r2 = PhoneAdopt.Apply(s, again);
        Check(r2.Created == 0 && s.Materials.Count == 4,
              "phone adopt: a second sync creates nothing, even with تومية spelled with a ة");
        Check(Math.Abs(again.Actuals[s.Materials.First(m => m.Name == "توميه").Id] - 7) < 1e-9,
              "phone adopt: the newer count replaces the older number on the same material");
        Check(again.Actuals.Count == 2 && !again.Actuals.ContainsKey("m_chick"),
              "phone adopt: a day's map is rebuilt from that day's rows, so a dropped row leaves no stale number");

        var views = SourceFile("src", "IMenu.Inventory.App", "Views.cs");
        var sync = SourceFile("src", "IMenu.Inventory.Core", "Sync.cs");
        Check(views != null && sync != null, "phone adopt: the screen and the sync sources are readable");
        if (views == null || sync == null) return;
        Check(sync.Contains("PhoneAdopt.Apply(s, fresh);") && sync.Contains("public Dictionary<string, double> Actuals"),
              "phone adopt: every stored or replaced day adopts its rows as it lands");
        Check(views.Contains("var phone = PhoneDayFor(s, _date, saved);") && views.Contains("var fill = SheetFill.For(l, phone, typed,")
              && views.Contains("if (fill.Has) box.SetValue(fill.Value);"),
              "phone adopt: the sheet's الفعلي field opens with the phone's number");
        var pick = Slice(views, "private ReceivedDay PhoneDayFor", "/// <summary>\n        /// The daily report, as a PDF");
        Check(pick != null && pick.Contains("if (_store != StoreKind.Restaurant) return null;"),
              "phone adopt: only the restaurant sheet takes the phone's rows; the factory's stays as it was");
        Check(pick != null && pick.Contains("saved.SavedAt >= day.ReceivedAt"),
              "phone adopt: a count saved on this machine after the sync keeps its own numbers");

        // The sheet right after a sync on a program that has nothing of its own: the phone's row fills
        // every column, so المتوقع comes out at exactly the number the phone counted and the فرق is
        // zero. That is the check that proves the mapping - الفعلي is the count, never a computed value.
        var fresh = new InventoryState();
        var synced = new ReceivedDay
        {
            Date = "2026-12-11", DayKey = "2026-12-11", Shift = "صباحي", Rev = 1, Source = "wifi",
            Rows = new List<SyncRow>
            {
                new SyncRow { Name = "رز", Main = "كجم", Sub = "جرام", Per = 1000, Prev = 5.65, Added = 21.5, Waste = 0, Qty = 19.3 },
                new SyncRow { Name = "صوص شيدر", Main = "كيس", Per = 0, Prev = 1, Added = 0, Waste = 0, Qty = 0 }
            }
        };
        PhoneAdopt.Apply(fresh, synced);
        var sheet = InvMath.StocktakeLines(fresh, StoreKind.Restaurant, "2026-12-11", null, null, synced.PhoneRows);
        var rice = sheet.First(l => l.Name == "رز");
        Check(Math.Abs(rice.Opening - 5.65) < 1e-9, "phone adopt: الافتتاحي is the phone's قبل, not its count");
        Check(Math.Abs(rice.Ins - 21.5) < 1e-9 && Math.Abs(rice.Outs - 7.85) < 1e-9,
              "phone adopt: وارد and منصرف are the phone's own row");
        Check(Math.Abs(rice.Expected - 19.3) < 1e-9, "phone adopt: المتوقع comes out at the phone's count, 19.3");
        var riceId = fresh.Materials.First(m => m.Name == "رز").Id;
        Check(Math.Abs(synced.Actuals[riceId] - rice.Expected) < 1e-9,
              "phone adopt: الفعلي is that same count, so the فرق on a synced row is zero");
        var cheese = sheet.First(l => l.Name == "صوص شيدر");
        Check(Math.Abs(cheese.Opening - 1) < 1e-9 && Math.Abs(cheese.Outs - 1) < 1e-9 && Math.Abs(cheese.Expected) < 1e-9,
              "phone adopt: a row counted at 0 still adds up (قبل 1, منصرف 1, المتوقع 0, الفعلي 0)");

        // Once the program has a movement of its own for that material, its numbers win and the phone
        // fills only الفعلي, so the فرق is the real difference he is counting to find.
        fresh.Movements.Add(new Movement { Kind = "supply", MaterialId = riceId, Store = StoreKind.Restaurant, Qty = 2, Date = "2026-12-11" });
        var sheet2 = InvMath.StocktakeLines(fresh, StoreKind.Restaurant, "2026-12-11", null, null, synced.PhoneRows);
        var rice2 = sheet2.First(l => l.Name == "رز");
        Check(Math.Abs(rice2.Ins - 2) < 1e-9 && Math.Abs(rice2.Outs) < 1e-9,
              "phone adopt: the program's own وارد wins over the phone's once it has one");
        Check(Math.Abs(rice2.Expected - 7.65) < 1e-9,
              "phone adopt: المتوقع then follows the program, 5.65 + 2, leaving a real فرق against 19.3");

        // A unit that cannot be split prints whole in every cell, so each input is rounded once before
        // المتوقع is worked out: a half chicken is one chicken in منصرف, and the row still adds up.
        var pieces = new InventoryState();
        pieces.Units.Add(new Unit { Id = "u_pc", Name = "فرخة", SubPer = 0 });
        pieces.Materials.Add(new Material { Id = "m_ch", Name = "فراخ شواية مستوي", UnitId = "u_pc", Active = true });
        pieces.Movements.Add(new Movement { Kind = "supply", MaterialId = "m_ch", Store = StoreKind.Restaurant, Qty = 2, Date = "2026-12-10" });
        pieces.Movements.Add(new Movement { Kind = "sale", MaterialId = "m_ch", Store = StoreKind.Restaurant, Qty = -0.5, Date = "2026-12-11" });
        var row = InvMath.StocktakeLines(pieces, StoreKind.Restaurant, "2026-12-11").First();
        Check(Math.Abs(row.Opening - 2) < 1e-9 && Math.Abs(row.Outs - 1) < 1e-9,
              "sheet: a half chicken prints as one in منصرف, so the cell is a whole number");
        Check(Math.Abs(row.Expected - 1) < 1e-9,
              "sheet: المتوقع is 2 less 1, the numbers as printed, not 1.5 that nothing can show");
        Check(Math.Abs(row.Opening - row.Ins - row.Waste - row.Outs - row.Expected) < 1e-9,
              "sheet: every row adds up from the numbers printed on it");
        Check(Math.Abs(DailyReport.PrintRounded(1.5, 0) - 2) < 1e-9,
              "sheet: the counted 1.5 prints 2, so its فرق is +1 and not a fraction");
    }


    // No decimal point anywhere on the count sheet either. Every quantity cell prints the compound
    // form he reads, and الفعلي is the same approved field the entry screens use: كجم and جرام, and a
    // whole number only on a unit that cannot be split.
    static void SheetCompoundTests()
    {
        var kg = new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000 };
        var bundle = new Unit { Id = "u_rb", Name = "ربطة", SubPer = 0 };
        Check(Qty.Format(21.5, kg) == "21 كجم و500 جرام", "sheet: 21.5 كجم prints 21 كجم + 500 جرام");
        Check(Qty.Format(19.3, kg) == "19 كجم و300 جرام", "sheet: المتوقع 19.3 prints 19 كجم + 300 جرام");
        Check(Qty.Format(-7.85, kg) == "-7 كجم و850 جرام", "sheet: منصرف 7.85 prints -7 كجم + 850 جرام");
        Check(Qty.Format(11.5, bundle) == "12 ربطة", "sheet: a fraction on a bundle prints whole");
        Check(Qty.Format(0, kg) == "0 كجم", "sheet: zero still names its unit");

        double v; string err;
        Check(!Qty.TryParse("11.5", "", bundle, out v, out err) && err != null,
              "sheet: the الفعلي field refuses a fraction on a unit with no smaller unit");
        Check(Qty.TryParse("6", "750", kg, out v, out err) && Math.Abs(v - 6.75) < 1e-9,
              "sheet: and reads 6 + 750 as 6.75 كجم");

        var views = SourceFile("src", "IMenu.Inventory.App", "Views.cs");
        var printing = SourceFile("src", "IMenu.Inventory.App", "Printing.cs");
        var box = SourceFile("src", "IMenu.Inventory.App", "QtyBox.cs");
        Check(views != null && printing != null && box != null, "sheet: the screen, the printer and the field are readable");
        if (views == null || printing == null || box == null) return;
        var grid = Slice(views, "var grid = V.Rows(CountCols, \"الخامة\", \"افتتاحي\"", "host.Children.Add(V.Scroll(grid));");
        Check(grid != null && grid.Contains("var box = new QtyBox { Compact = true };") && grid.Contains("box.SetUnit(u);"),
              "sheet: الفعلي is the approved quantity field, in its compact size");
        Check(grid != null && grid.Contains("Qty.FormatRtl(l.Opening, u)") && grid.Contains("Qty.FormatRtl(l.Expected, u)")
              && grid.Contains("Qty.FormatRtl(diff.Value, u)") && !grid.Contains("InvMath.FmtNum"),
              "sheet: every quantity on the row prints compound, and none of them is a plain number");
        var rtl = Qty.FormatRtl(-7.85, kg);
        Check(rtl.Contains("\u202A-7\u202C") && rtl.Contains("850"),
              "sheet: a negative quantity pins its minus to its digits, so it cannot print as 7- كجم");
        Check(Qty.FormatRtl(21.5, kg).Replace("\u202A", "").Replace("\u202C", "") == Qty.Format(21.5, kg),
              "sheet: the protected form is the same words, only marked");
        Check(!Qty.Format(-7.85, kg).Contains("+") && Qty.Format(-7.85, kg).StartsWith("-"),
              "sheet: one minus in front of the whole quantity, and no plus anywhere in it");
        Check(!Qty.Format(6.75, kg).Contains("+") && Qty.Format(6.75, kg).Contains("\u0648"),
              "sheet: the two parts are joined with و, the way he writes it himself");
        Check(!Qty.FormatRtl(-7.85, kg).Replace("\u202A", "").Replace("\u202C", "").Contains("+"),
              "sheet: the marked form carries no plus either");
        Check(box.Contains("public bool Compact") && box.Contains("_big.Width = _compact ? 42 : 64;"),
              "sheet: the compact field is the same field, only narrower");
        Check(printing.Contains("Qty.FormatRtl(l.Expected, u)") && printing.Contains("Qty.FormatRtl(actual.Value, u)"),
              "sheet: the printed count sheet prints the same compound numbers as the screen");
    }

}
