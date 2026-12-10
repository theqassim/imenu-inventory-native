using System;
using System.Globalization;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The compound quantity rule, shared by every quantity field: the value is stored as one number
    /// in the big unit, and typed as "big + small" (25 كجم + 222 جرام). Pure logic, no UI.
    /// </summary>
    public static class Qty
    {
        public static bool TryNum(string text, out double value)
        {
            value = 0;
            var t = (text ?? "").Trim();
            if (t.Length == 0) return false;
            if (double.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
            return double.TryParse(t, NumberStyles.Any, CultureInfo.CurrentCulture, out value);
        }

        /// <summary>
        /// Reads the two fields. False with a null error means "nothing typed yet";
        /// false with an error means the text is not a usable quantity.
        /// </summary>
        public static bool TryParse(string big, string small, Unit u, out double value, out string error)
        {
            value = 0;
            error = null;
            var hasSub = u != null && u.SubPer > 0;
            var bt = (big ?? "").Trim();
            var st = hasSub ? (small ?? "").Trim() : "";
            if (bt.Length == 0 && st.Length == 0) return false;

            double b = 0, s = 0;
            if (bt.Length > 0 && !TryNum(bt, out b)) { error = "الكمية لازم أرقام"; return false; }
            if (st.Length > 0 && !TryNum(st, out s)) { error = (u.SubName ?? "الجزء الصغير") + " لازم أرقام"; return false; }
            if (b < 0 || s < 0) { error = "الكمية مش ممكن تكون بالسالب"; return false; }

            if (hasSub)
            {
                if (Math.Abs(s - Math.Round(s)) > 1e-6) { error = (u.SubName ?? "الجزء الصغير") + " أرقام صحيحة بس"; return false; }
                s = Math.Round(s);
                if (s >= u.SubPer)
                {
                    b += Math.Floor(s / u.SubPer);
                    s = s % u.SubPer;
                }
                value = InvMath.Round(b + s / u.SubPer);
            }
            else
            {
                value = InvMath.Round(b);
            }
            return true;
        }

        /// <summary>Splits a stored value into the big part and the whole small part.</summary>
        public static void Split(double value, Unit u, out double big, out double sub)
        {
            var n = Math.Abs(InvMath.Round(value));
            if (u != null && u.SubPer > 0)
            {
                big = Math.Floor(n + 1e-9);
                sub = Math.Round((n - big) * u.SubPer);
                if (sub >= u.SubPer) { big += 1; sub = 0; }
            }
            else
            {
                big = n;
                sub = 0;
            }
        }

        /// <summary>"25 كجم + 222 جرام", the same wording the rest of the app prints.</summary>
        public static string Format(double value, Unit u)
        {
            var n = InvMath.Round(value);
            if (u == null) return n.ToString("0.###");
            var sign = n < 0 ? "-" : "";
            n = Math.Abs(n);
            if (u.SubPer > 0)
            {
                double big, sub;
                Split(n, u, out big, out sub);
                if (big > 0 && sub > 0) return sign + big.ToString("0") + " " + u.Name + " + " + sub.ToString("0") + " " + u.SubName;
                if (big > 0) return sign + big.ToString("0") + " " + u.Name;
                if (sub > 0) return sign + sub.ToString("0") + " " + u.SubName;
                return "0 " + u.Name;
            }
            return sign + (Math.Abs(n - Math.Round(n)) < 0.001 ? Math.Round(n).ToString("0") : n.ToString("0.###")) + " " + u.Name;
        }
    }
}
