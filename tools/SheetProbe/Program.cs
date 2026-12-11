using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using IMenu.Inventory.Core;

class Probe
{
    static string Plain(string t) { return (t ?? "").Replace("\u202A", "").Replace("\u202C", ""); }

    static void Main()
    {
        var s = InventoryState.CreateEmpty();
        s.Units.Clear();
        s.Units.Add(new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000, Builtin = true });
        s.Units.Add(new Unit { Id = "u_pc", Name = "قطعة", SubPer = 0, Builtin = true });
        s.Units.Add(new Unit { Id = "u_bag", Name = "كيس", SubPer = 0, Builtin = true });
        s.Units.Add(new Unit { Id = "u_bun", Name = "ربطة", SubPer = 0, Builtin = true });
        s.Units.Add(new Unit { Id = "u_chick", Name = "فرخة", SubPer = 0, Builtin = true });
        s.Materials.Clear();

        // his four rows exactly as the photo shows them, in the phone's own payload shape
        string payload = @"{
          ""schema"": 1, ""type"": ""stocktake.day"", ""app"": ""iMenu"", ""device"": ""phone"",
          ""date"": ""2026-12-11"", ""date_raw"": ""2026-12-11"", ""shift"": ""يوم كامل"",
          ""day_key"": ""2026-12-11|يوم كامل"", ""rev"": 1, ""hash"": ""h1"",
          ""counts"": { ""rows"": 5, ""qty_rows"": 5 },
          ""rows"": [
            { ""n"":1, ""name"":""سيج شاورما لحم"", ""unit_json"":{""main"":""كجم"",""sub"":""جرام"",""per"":1000},
              ""prev_num"":7.55, ""added_num"":0, ""waste_num"":0, ""qty_num"":6.75 },
            { ""n"":2, ""name"":""سيج شاورما فراخ"", ""unit_json"":{""main"":""كجم"",""sub"":""جرام"",""per"":1000},
              ""prev_num"":21.5, ""added_num"":0, ""waste_num"":0.6, ""qty_num"":14.9 },
            { ""n"":3, ""name"":""رز"", ""unit_json"":{""main"":""كجم"",""sub"":""جرام"",""per"":1000},
              ""prev_num"":5.65, ""added_num"":21.5, ""waste_num"":0, ""qty_num"":19.3 },
            { ""n"":4, ""name"":""طحينة"", ""unit_json"":{""main"":""كجم"",""sub"":""جرام"",""per"":1000},
              ""prev_num"":2.85, ""added_num"":3.9, ""waste_num"":0, ""qty_num"":3.85 },
            { ""n"":5, ""name"":""أي حاجة"", ""unit_json"":{""main"":""كجم"",""sub"":""جرام"",""per"":1000},
              ""prev_num"":0, ""added_num"":0, ""waste_num"":0, ""qty_num"":0 }
          ] }";

        var p = SyncPayload.Parse(payload);
        var reply = SyncStore.Apply(s, p, "wifi");
        Console.WriteLine("sync stored=" + reply.Stored + " dup=" + reply.Duplicate + " rows=" + p.Rows.Count);

        var day = InvMath.PhoneDay(s, "2026-12-11");
        Console.WriteLine("day=" + (day == null ? "NULL" : day.DayKey + " rows=" + day.Rows.Count +
                          " actuals=" + day.Actuals.Count + " phonerows=" + day.PhoneRows.Count));
        Dump(s, day, "after sync");

        // what the app does when it saves and reloads its state file
        var json = JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = false, PropertyNamingPolicy = null });
        var back = JsonSerializer.Deserialize<InventoryState>(json, new JsonSerializerOptions { PropertyNamingPolicy = null });
        var day2 = InvMath.PhoneDay(back, "2026-12-11");
        Console.WriteLine();
        Console.WriteLine("after save+load: day rows=" + (day2 == null ? -1 : day2.Rows.Count) +
                          " actuals=" + (day2 == null ? -1 : day2.Actuals.Count) +
                          " phonerows=" + (day2 == null ? -1 : day2.PhoneRows.Count));
        Dump(back, day2, "after reload");

        // the shape his file is in: the phone's own rows are there, the map of material to number is not
        var lost = InvMath.PhoneDay(back, "2026-12-11");
        lost.Actuals.Clear();
        Console.WriteLine();
        Console.WriteLine("after losing the map (what his screen shows): actuals=" + lost.Actuals.Count +
                          " phonerows=" + lost.PhoneRows.Count);
        Dump(back, lost, "map lost");
        Console.WriteLine();
        Console.WriteLine("repair fixed " + PhoneAdopt.Repair(back, lost) + " rows -> actuals=" + lost.Actuals.Count);
        Dump(back, lost, "after repair");
    }

    static void Dump(InventoryState s, ReceivedDay day, string tag)
    {
        if (day == null) { Console.WriteLine("[" + tag + "] no day"); return; }
        Console.WriteLine("[" + tag + "] --- what the sheet gets ---");
        var lines = InvMath.StocktakeLines(s, StoreKind.Restaurant, "2026-12-11", null, null, day.PhoneRows);
        foreach (var l in lines)
        {
            double a; var has = day.Actuals.TryGetValue(l.MaterialId, out a);
            var u = InvMath.UnitOfMaterial(s, l.MaterialId);
            var row = new System.Text.StringBuilder();
            row.Append(l.Name).Append(" | افتتاحي ").Append(Plain(Qty.Format(l.Opening, u)))
               .Append(" | وارد ").Append(l.Ins != 0 ? Plain(Qty.Format(l.Ins, u)) : "—")
               .Append(" | منصرف ").Append(l.Outs != 0 ? Plain(Qty.Format(-l.Outs, u)) : "—")
               .Append(" | هالك ").Append(l.Waste != 0 ? Plain(Qty.Format(-l.Waste, u)) : "—")
               .Append(" | المتوقع ").Append(Plain(Qty.Format(l.Expected, u)))
               .Append(" | Actuals ").Append(has ? a.ToString("0.###") : "MISSING");
            Console.WriteLine(row.ToString());

            // exactly what the sheet does now: SheetFill decides, QtyBox.SetValue puts it in the field
            var fill = SheetFill.For(l, day, "", null);
            Console.Write("    الفعلي: " + (fill.Has ? Plain(Qty.Format(fill.Value, u)) + " (" + fill.Source + ")" : "EMPTY"));
            var d = SheetFill.Diff(l, fill.Has ? fill.Value : (double?)null);
            Console.WriteLine(" | الفرق: " + Plain(SheetFill.DiffText(l, fill.Has ? fill.Value : (double?)null, u))
                              + " | adds up: " + (Math.Abs(l.Opening + l.Ins - l.Waste - l.Outs - l.Expected) < 1e-9 ? "yes" : "NO"));
        }
    }
}
