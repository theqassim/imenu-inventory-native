using System;
using System.Collections.Generic;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The phone's stocktake adopted into the program: every row it counted becomes a material and a
    /// counted number on that day's sheet. Matching is by folded name - the same folding the search
    /// uses, so "توميه" finds "تومية" - which makes it stable: the same phone row lands on the same
    /// material every time, and a second sync of the same day updates instead of creating a copy.
    /// </summary>
    public static class PhoneAdopt
    {
        public class Result
        {
            public int Matched;
            public int Created;
            public int Reactivated;
            public int Skipped;
            public int Duplicate;
            /// <summary>Rows whose name belongs to a deleted material: known, and left alone on purpose.</summary>
            public int Deleted;
            public List<string> CreatedNames = new List<string>();
        }

        /// <summary>
        /// Fills the day's own map of material to counted number, creating whatever the program does
        /// not have yet. Safe to run again: it rebuilds the map from scratch and finds the materials it
        /// made last time by their folded names.
        /// </summary>
        public static Result Apply(InventoryState s, ReceivedDay day)
        {
            var result = new Result();
            if (s == null || day == null || day.Rows == null) return result;
            if (day.Actuals == null) day.Actuals = new Dictionary<string, double>();
            if (day.PhoneRows == null) day.PhoneRows = new Dictionary<string, PhoneRow>();
            day.Actuals.Clear();
            day.PhoneRows.Clear();

            var byName = new Dictionary<string, Material>(StringComparer.Ordinal);
            var tombstones = new HashSet<string>(StringComparer.Ordinal);
            foreach (var m in s.Materials)
            {
                if (m == null) continue;
                var k = Key(m.Name);
                if (k.Length == 0) continue;
                if (m.Deleted) { tombstones.Add(k); continue; }
                if (byName.ContainsKey(k)) continue;
                byName[k] = m;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in day.Rows)
            {
                if (row == null) { result.Skipped++; continue; }
                var k = Key(row.Name);
                if (k.Length == 0) { result.Skipped++; continue; }
                if (row.Total) { result.Skipped++; continue; }        // a section total, not a material
                if (!row.Qty.HasValue) { result.Skipped++; continue; } // nothing was counted on it
                if (!seen.Add(k)) { result.Duplicate++; continue; }    // the phone sent the same name twice

                Material m;
                if (byName.TryGetValue(k, out m))
                {
                    result.Matched++;
                    if (!m.Active) { m.Active = true; result.Reactivated++; }
                }
                else if (tombstones.Contains(k))
                {
                    // He deleted this material. The phone still counts it, and a sync must not put it
                    // back: the name is recognised and the row is dropped, not created and not filled.
                    result.Deleted++;
                    continue;
                }
                else
                {
                    m = new Material
                    {
                        Id = "m_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                        Name = (row.Name ?? "").Trim(),
                        Kind = "base",
                        UnitId = UnitFor(s, row),
                        Price = 0,
                        Section = row.Section ?? "",
                        Active = true
                    };
                    s.Materials.Add(m);
                    byName[k] = m;
                    result.Created++;
                    result.CreatedNames.Add(m.Name);
                }
                // the same rounding the report prints, so the sheet and the sheet's PDF agree
                var counted = DailyReport.PrintRounded(row.Qty.Value, row.Per);
                day.Actuals[m.Id] = counted;
                day.PhoneRows[m.Id] = new PhoneRow
                {
                    Opening = row.Prev ?? 0,
                    Added = row.Added ?? 0,
                    Waste = row.Waste ?? 0,
                    Sold = Math.Round((row.Prev ?? 0) + (row.Added ?? 0) - row.Qty.Value - (row.Waste ?? 0), 3),
                    Counted = counted
                };
            }
            return result;
        }

        /// <summary>
        /// Makes the day's two maps agree. A day written by an older build, or by a build that filled
        /// one map and not the other, leaves الفعلي empty on a row whose numbers are right there in
        /// PhoneRows - which is exactly the screen that shows the phone's count in المتوقع and an empty
        /// field beside it. Every row the phone counted gets its number back. Returns how many it fixed.
        /// </summary>
        public static int Repair(InventoryState s, ReceivedDay day)
        {
            if (day == null || day.PhoneRows == null || day.PhoneRows.Count == 0) return 0;
            if (day.Actuals == null) day.Actuals = new Dictionary<string, double>();
            var fixedCount = 0;
            foreach (var kv in day.PhoneRows)
            {
                if (kv.Value == null || string.IsNullOrEmpty(kv.Key)) continue;
                if (day.Actuals.ContainsKey(kv.Key)) continue;
                day.Actuals[kv.Key] = InvMath.Round(kv.Value.Counted);
                fixedCount++;
            }
            return fixedCount;
        }

        /// <summary>What a match compares: the search's own folding, trimmed.</summary>
        public static string Key(string name) { return InvMath.FoldText(name ?? "").Trim(); }

        /// <summary>
        /// The unit the phone counted in. An existing unit wins when its name matches - and its smaller
        /// unit and ratio too, when the phone sent them - so a new material is counted in كجم / جرام /
        /// ربطة exactly as the phone showed it. An unknown unit is created once and reused after that.
        /// </summary>
        public static string UnitFor(InventoryState s, SyncRow row)
        {
            var main = (row.Main ?? "").Trim();
            if (main.Length == 0) main = (row.Unit ?? "").Trim();
            if (main.Length == 0) return "";
            var sub = (row.Sub ?? "").Trim();
            var per = row.Per;
            var k = Key(main);
            var exact = s.Units.FirstOrDefault(u => Key(u.Name) == k
                                                    && Math.Abs(u.SubPer - (per > 1 ? per : 0)) < 1e-9
                                                    && Key(u.SubName) == Key(sub));
            if (exact != null) return exact.Id;
            var byName = s.Units.FirstOrDefault(u => Key(u.Name) == k);
            if (byName != null) return byName.Id;
            var unit = new Unit
            {
                Id = "u_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Name = main,
                SubName = sub,
                SubPer = per > 1 ? per : 0
            };
            s.Units.Add(unit);
            return unit.Id;
        }
    }
}
