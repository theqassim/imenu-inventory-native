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
    }
}
