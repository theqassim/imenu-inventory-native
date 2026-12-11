using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The day as the phone sent it, written the way the app says things: the counted amount against
    /// what the books expected, and the difference under its real name - المبيع, which goes negative
    /// when more was counted than expected. That negative is the shortage he asked to keep, so nothing
    /// here clamps it. Nothing here is merged into our own data either: this is the phone's day.
    /// </summary>
    public static class DailyReport
    {
        /// <summary>One line of the printed report, in the order the page shows it.</summary>
        public class Line
        {
            public string Name = "";
            public string Unit = "";
            /// <summary>The phone's own unit names: the big one and the small one, if it has one.</summary>
            public string Main = "";
            public string Sub = "";
            /// <summary>How many of the small unit make one big one; 0 means the unit cannot be split.</summary>
            public double Per;
            public double? Opening;
            public double? Added;
            public double? Waste;
            public double? Counted;
            public double? Sold;

            /// <summary>True when the sold figure came out negative, which is a shortage.</summary>
            public bool Shortage { get { return Sold.HasValue && Sold.Value < 0; } }
        }

        public static List<Line> Lines(ReceivedDay day)
        {
            var lines = new List<Line>();
            if (day == null || day.Rows == null) return lines;
            foreach (var r in day.Rows)
            {
                if (r == null) continue;
                lines.Add(Show(r));
            }
            return lines;
        }

        /// <summary>
        /// One quantity rounded once, to the step the page can actually print: a unit with no smaller
        /// unit steps by 1, and a compound unit steps by its smaller unit (1 جرام for كجم). Rounding
        /// once, here, is what lets the printed row add up.
        /// </summary>
        public static double PrintRounded(double value, double per)
        {
            if (per > 1) return Math.Round(value * per, MidpointRounding.AwayFromZero) / per;
            return Qty.ToWhole(value);
        }

        private static double? R(double? value, double per)
        {
            return value.HasValue ? PrintRounded(value.Value, per) : (double?)null;
        }

        /// <summary>
        /// A phone row as the page and the panel will show it: each of the four inputs rounded once, and
        /// المبيع computed from those rounded numbers - never from the raw ones. That is the difference
        /// between a row that reads 2 فرخة / 2 فرخة / 1 فرخة and one that reads 2 / 2 / 0 and adds up.
        /// </summary>
        public static Line Show(SyncRow r)
        {
            if (r == null) return null;
            var per = r.Per;
            var line = new Line
            {
                Name = r.Name ?? "",
                Unit = r.Unit ?? "",
                Main = r.Main ?? "",
                Sub = r.Sub ?? "",
                Per = per,
                Opening = R(r.Prev, per),
                Added = R(r.Added, per),
                Waste = R(r.Waste, per),
                Counted = R(r.Qty, per)
            };
            if (line.Counted.HasValue)
                line.Sold = (line.Opening ?? 0) + (line.Added ?? 0) - (line.Waste ?? 0) - line.Counted.Value;
            return line;
        }

        /// <summary>
        /// A quantity the way he writes it, with no decimal point anywhere: both parts of a compound
        /// unit (6 كجم و750 جرام), and a whole number for a unit that has no smaller one (14 قطعة,
        /// 16 كيس, 9 ربطة). A part of a unit only ever shows up as its own smaller unit - 150 جرام,
        /// never 0.15 كجم - which is the whole point of the compound form.
        /// </summary>
        public static string QtyText(string main, string sub, double per, double value)
        {
            // no second rounding here: the value arrived already rounded to a printable step, and
            // rounding it again is exactly how a row stops adding up
            var n = value;
            var sign = n < 0 ? "-" : "";
            n = Math.Abs(n);
            if (n < 0.0005) return "0";
            var m = main ?? "";
            if (per > 1 && !string.IsNullOrEmpty(sub))
            {
                var big = Math.Floor(n + 1e-9);
                var small = Math.Round((n - big) * per);
                if (small >= per) { big += 1; small = 0; }
                if (big > 0 && small > 0)
                    return sign + big.ToString("#,##0", CultureInfo.InvariantCulture) + " " + m + " و" +
                           small.ToString("#,##0", CultureInfo.InvariantCulture) + " " + sub;
                if (big > 0) return sign + big.ToString("#,##0", CultureInfo.InvariantCulture) + " " + m;
                if (small > 0) return sign + small.ToString("#,##0", CultureInfo.InvariantCulture) + " " + sub;
                return "0 " + m;
            }
            var w = Qty.ToWhole(n);
            var num = w.ToString("#,##0", CultureInfo.InvariantCulture);
            return m.Length > 0 ? sign + num + " " + m : sign + num;
        }

        /// <summary>One quantity of one line of the report.</summary>
        public static string Num(Line line, double? value)
        {
            if (line == null || !value.HasValue) return "—";
            var main = !string.IsNullOrEmpty(line.Main) ? line.Main : (line.Unit ?? "");
            return QtyText(main, line.Sub, line.Per, value.Value);
        }

        /// <summary>The same, straight from a phone row, for the screen that shows them.</summary>
        public static string Num(SyncRow row, double? value)
        {
            if (row == null || !value.HasValue) return "—";
            var main = !string.IsNullOrEmpty(row.Main) ? row.Main : (row.Unit ?? "");
            return QtyText(main, row.Sub, row.Per, value.Value);
        }

        /// <summary>The two closing figures under the table.</summary>
        public static List<string> Totals(ReceivedDay day)
        {
            var lines = Lines(day);
            var list = new List<string>();
            list.Add("بنود الجرد: " + lines.Count);
            var negatives = lines.Count(l => l.Shortage);
            if (negatives > 0) list.Add("بنود المبيع فيها سالب: " + negatives);
            return list;
        }

        /// <summary>
        /// The phone's own free-text notes, one line each. They are shown as he wrote them and never
        /// parsed into هالك: a note is a sentence, and guessing which item it belongs to would move a
        /// quantity on the strength of a guess.
        /// </summary>
        public static List<string> Notes(ReceivedDay day)
        {
            var list = new List<string>();
            if (day == null || string.IsNullOrEmpty(day.Notes)) return list;
            foreach (var raw in day.Notes.Replace("\r\n", "\n").Split('\n'))
            {
                var t = (raw ?? "").Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list;
        }

        /// <summary>The line under the title: which shift, how many lines, when it arrived, which copy.</summary>
        public static string Subtitle(ReceivedDay day)
        {
            if (day == null) return "";
            var bits = new List<string>();
            bits.Add("جاي من الموبايل");
            bits.Add("شيفت " + (string.IsNullOrEmpty(day.Shift) ? "—" : day.Shift));
            bits.Add(day.RowsCount + " بند" + (day.QtyRows > 0 ? " (" + day.QtyRows + " بمقاس)" : ""));
            bits.Add("وصل " + day.ReceivedAt.ToString("dd/MM HH:mm"));
            bits.Add(day.Source == "bluetooth" ? "بلوتوث" : "واي فاي");
            if (day.Rev > 0) bits.Add("نسخة " + day.Rev);
            return string.Join(" • ", bits);
        }

        /// <summary>The date the way the page writes it, falling back to whatever the phone sent.</summary>
        public static string DateLabel(ReceivedDay day)
        {
            if (day == null) return "";
            DateTime d;
            if (DateTime.TryParseExact(day.Date ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out d))
                return d.ToString("dd/MM/yyyy");
            return string.IsNullOrEmpty(day.Date) ? day.DayKey : day.Date;
        }
    }
}
