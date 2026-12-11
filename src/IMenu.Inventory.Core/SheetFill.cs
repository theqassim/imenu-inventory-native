using System;
using System.Collections.Generic;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// What goes in الفعلي on the daily sheet, decided in one place so it can be run without a window.
    ///
    /// الفعلي is the counted number: what he typed, else the phone's العد, else the number of a saved
    /// count. The phone's count is read from the day's own rows first (PhoneRows) and only then from
    /// its map of material to number (Actuals), because the two can disagree in an older data file and
    /// a disagreement must never leave the field empty while المتوقع shows the phone's numbers.
    /// </summary>
    public static class SheetFill
    {
        public const string FromTyped = "typed";
        public const string FromPhone = "phone";
        public const string FromSaved = "saved";

        public class Plan
        {
            /// <summary>False when nothing counts this material: the field stays empty.</summary>
            public bool Has;
            public double Value;
            /// <summary>typed | phone | saved, so a caller can say where the number came from.</summary>
            public string Source = "";
        }

        public static Plan For(CountRow line, ReceivedDay day, string typed, double? savedActual)
        {
            var plan = new Plan();
            if (line == null) return plan;

            double t;
            if (!string.IsNullOrWhiteSpace(typed) && Qty.TryNum(typed, out t))
            {
                plan.Has = true; plan.Value = InvMath.Round(t); plan.Source = FromTyped;
                return plan;
            }

            var phone = PhoneCount(day, line.MaterialId);
            if (phone.HasValue)
            {
                plan.Has = true; plan.Value = phone.Value; plan.Source = FromPhone;
                return plan;
            }

            if (savedActual.HasValue)
            {
                plan.Has = true; plan.Value = InvMath.Round(savedActual.Value); plan.Source = FromSaved;
            }
            return plan;
        }

        /// <summary>The number the phone counted for this material, from either of the day's two maps.</summary>
        public static double? PhoneCount(ReceivedDay day, string materialId)
        {
            if (day == null || string.IsNullOrEmpty(materialId)) return null;
            double v;
            if (day.Actuals != null && day.Actuals.TryGetValue(materialId, out v)) return InvMath.Round(v);
            PhoneRow row;
            if (day.PhoneRows != null && day.PhoneRows.TryGetValue(materialId, out row) && row != null)
                return InvMath.Round(row.Counted);
            return null;
        }

        /// <summary>
        /// الفرق: الفعلي minus المتوقع, and a zero is a zero - never a minus zero left over from a
        /// fraction of a gram. Anything smaller than half a thousandth is the same number.
        /// </summary>
        public static double? Diff(CountRow line, double? actual)
        {
            if (line == null || !actual.HasValue) return null;
            var d = Math.Round(actual.Value - line.Expected, 3);
            if (Math.Abs(d) < 0.0005) d = 0;
            return d;
        }

        public static string DiffText(CountRow line, double? actual, Unit u)
        {
            var d = Diff(line, actual);
            if (!d.HasValue) return "—";
            return Qty.FormatRtl(d.Value, u);
        }
    }
}
