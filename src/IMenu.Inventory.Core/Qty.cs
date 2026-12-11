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
                // A unit with no smaller unit cannot be split: half a bundle, a third of a chicken or
                // 0.2 of a bag is a typo, not a quantity. Refused here, at the one gate every quantity
                // in the app passes through, so no screen can save one.
                if (u != null && Math.Abs(b - Math.Round(b)) > 1e-6)
                {
                    error = "الوحدة دي مش بتتقسم — اكتب عدد صحيح";
                    return false;
                }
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
                big = ToWhole(n);
                sub = 0;
            }
        }

        /// <summary>
        /// Rounds to a whole unit, away from zero: 11.5 becomes 12 and 0.5 becomes 1, never 0, because
        /// showing zero for something that exists is the worse lie of the two.
        /// </summary>
        public static double ToWhole(double value)
        {
            return Math.Round(value, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// The same words, with every number wrapped in an explicit left-to-right run. In an Arabic
        /// paragraph a leading minus is a neutral character, so the engine puts it on the wrong side of
        /// its digits and "-7 كجم" comes out looking like "7- كجم". The wrap pins the sign to its number.
        /// </summary>
        public static string FormatRtl(double value, Unit u)
        {
            var text = Format(value, u);
            var sb = new System.Text.StringBuilder(text.Length + 16);
            var i = 0;
            while (i < text.Length)
            {
                var c = text[i];
                var isNumber = c >= '0' && c <= '9';
                var isSigned = c == '-' && i + 1 < text.Length && text[i + 1] >= '0' && text[i + 1] <= '9';
                if (!isNumber && !isSigned) { sb.Append(c); i++; continue; }
                var start = i;
                if (isSigned) i++;
                while (i < text.Length && text[i] >= '0' && text[i] <= '9') i++;
                sb.Append('\u202A').Append(text, start, i - start).Append('\u202C');
            }
            return sb.ToString();
        }

        /// <summary>"25 كجم و222 جرام", the same wording the rest of the app prints.</summary>
        public static string Format(double value, Unit u)
        {
            var n = InvMath.Round(value);
            // a zero is a zero: a fraction of a gram left over from a subtraction must not print as "-0"
            if (Math.Abs(n) < 0.0005) n = 0;
            if (u == null) return n.ToString("0.###");
            var sign = n < 0 ? "-" : "";
            n = Math.Abs(n);
            if (u.SubPer > 0)
            {
                double big, sub;
                Split(n, u, out big, out sub);
                if (big > 0 && sub > 0) return sign + big.ToString("0") + " " + u.Name + " و" + sub.ToString("0") + " " + u.SubName;
                if (big > 0) return sign + big.ToString("0") + " " + u.Name;
                if (sub > 0) return sign + sub.ToString("0") + " " + u.SubName;
                return "0 " + u.Name;
            }
            // a unit that cannot be split never shows a fraction: 11.5 ربطة prints as 12 ربطة
            return sign + ToWhole(n).ToString("0") + " " + u.Name;
        }
    }
}
