using System;
using System.Collections.Generic;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The app's colour tokens, one set per theme. Kept as plain numbers in the core library so the
    /// palettes can be checked by a test on any machine, without WPF: every token the UI can ask for
    /// must exist in both themes, and the two themes must not share a semantic colour by accident.
    /// </summary>
    public static class Palette
    {
        /// <summary>Every token the UI asks for. A theme missing one of these is a broken theme.</summary>
        public static readonly string[] Keys =
        {
            "page", "pageTop", "side", "field", "hover", "rowLine", "headLine",
            "text", "dim", "mute",
            "green", "green2", "blue", "red", "redName", "amber", "track"
        };

        private static readonly Dictionary<string, int> DarkMap = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "page", 0x0C1512 }, { "pageTop", 0x13221D }, { "side", 0x111D19 }, { "field", 0x111D19 },
            { "hover", 0x16251F }, { "rowLine", 0x1F2F29 }, { "headLine", 0x2E433B },
            { "text", 0xE8F0EC }, { "dim", 0xA8B8B1 }, { "mute", 0x8FA39B },
            { "green", 0x5CE0A6 }, { "green2", 0x2FB583 }, { "blue", 0x5AA9FF },
            { "red", 0xFF6B57 }, { "redName", 0xFF8E7E }, { "amber", 0xF5B642 }, { "track", 0x24352F }
        };

        // The light skin is derived from the same tokens: same hierarchy, same meaning per colour,
        // accents darkened until each one clears 4.5:1 on the page (checked by the tests).
        private static readonly Dictionary<string, int> LightMap = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "page", 0xF7F5EF }, { "pageTop", 0xFFFFFF }, { "side", 0xFFFFFF }, { "field", 0xFFFFFF },
            { "hover", 0xF2F0E7 }, { "rowLine", 0xECE8DD }, { "headLine", 0xD9D4C4 },
            { "text", 0x14201C }, { "dim", 0x44524C }, { "mute", 0x5F6D67 },
            { "green", 0x0F7F4F }, { "green2", 0x0B6640 }, { "blue", 0x1F5FA8 },
            { "red", 0xB8331F }, { "redName", 0x8F2415 }, { "amber", 0x8A5C05 }, { "track", 0xE7E3D7 }
        };

        public static bool IsDark(string theme)
            => !string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);

        public static Dictionary<string, int> Map(string theme) => IsDark(theme) ? DarkMap : LightMap;

        public static bool Has(string theme, string key) => Map(theme).ContainsKey(key);

        /// <summary>The 0xRRGGBB value of a token. Throws when the theme does not define it, which is
        /// what the palette test hunts for.</summary>
        public static int Value(string theme, string key) => Map(theme)[key];

        public static string Name(string theme) => IsDark(theme) ? "dark" : "light";
    }
}
