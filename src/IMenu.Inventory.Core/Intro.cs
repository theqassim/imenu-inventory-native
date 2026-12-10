using System;
using System.Globalization;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// When the welcome screen shows: the first open of each day, unless it is switched off.
    /// The date is compared as an invariant "yyyy-MM-dd" string so the file reads the same on any
    /// machine culture, and a clock that jumps backwards simply shows it again.
    /// </summary>
    public static class Intro
    {
        public static string DayKey(DateTime now) => now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool ShouldShow(bool enabled, string seenOn, DateTime now)
            => enabled && !string.Equals(seenOn, DayKey(now), StringComparison.Ordinal);

        /// <summary>
        /// How long after one press the page ignores the next: a double click is one intention, and the
        /// second press lands while the page is still moving.
        /// </summary>
        public const int ClickWindowMs = 250;

        /// <summary>
        /// Whether a press may change the page. Wrapping arithmetic, so a machine whose tick count rolls
        /// over does not lock the page for ever.
        /// </summary>
        public static bool CanChange(int nowMs, int lastMs, bool dismissing)
        {
            if (dismissing) return false;
            return unchecked((uint)(nowMs - lastMs)) >= ClickWindowMs;
        }

        /// <summary>
        /// Records that the page was seen: it writes the date and nothing else. It deliberately knows
        /// nothing about windows, so dismissing can never close one, and a settings block that is
        /// missing is not an error - the page still closes.
        /// </summary>
        public static void MarkSeen(Settings settings, DateTime now)
        {
            if (settings == null) return;
            settings.IntroSeenOn = DayKey(now);
        }
    }
}
