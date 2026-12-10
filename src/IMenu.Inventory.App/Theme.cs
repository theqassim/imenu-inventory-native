using System;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The tokens from <see cref="Palette"/>, as WPF colours. Nothing here is a decision: the values
    /// live in the core palette so both themes can be tested without a Windows machine.
    /// </summary>
    public static class Theme
    {
        public static bool Dark = true;

        public static readonly Color DarkPage = Col("dark", "page");
        public static readonly Color DarkPageTop = Col("dark", "pageTop");
        public static readonly Color DarkSide = Col("dark", "side");
        public static readonly Color DarkField = Col("dark", "field");
        public static readonly Color DarkHover = Col("dark", "hover");
        public static readonly Color DarkRowLine = Col("dark", "rowLine");
        public static readonly Color DarkHeadLine = Col("dark", "headLine");
        public static readonly Color DarkText = Col("dark", "text");
        public static readonly Color DarkDim = Col("dark", "dim");
        public static readonly Color DarkMute = Col("dark", "mute");
        public static readonly Color DarkGreen = Col("dark", "green");
        public static readonly Color DarkGreen2 = Col("dark", "green2");
        public static readonly Color DarkBlue = Col("dark", "blue");
        public static readonly Color DarkRed = Col("dark", "red");
        public static readonly Color DarkRedName = Col("dark", "redName");
        public static readonly Color DarkAmber = Col("dark", "amber");
        public static readonly Color DarkTrack = Col("dark", "track");

        public static readonly Color LightPage = Col("light", "page");
        public static readonly Color LightPageTop = Col("light", "pageTop");
        public static readonly Color LightSide = Col("light", "side");
        public static readonly Color LightField = Col("light", "field");
        public static readonly Color LightHover = Col("light", "hover");
        public static readonly Color LightRowLine = Col("light", "rowLine");
        public static readonly Color LightHeadLine = Col("light", "headLine");
        public static readonly Color LightText = Col("light", "text");
        public static readonly Color LightDim = Col("light", "dim");
        public static readonly Color LightMute = Col("light", "mute");
        public static readonly Color LightGreen = Col("light", "green");
        public static readonly Color LightGreen2 = Col("light", "green2");
        public static readonly Color LightBlue = Col("light", "blue");
        public static readonly Color LightRed = Col("light", "red");
        public static readonly Color LightRedName = Col("light", "redName");
        public static readonly Color LightAmber = Col("light", "amber");
        public static readonly Color LightTrack = Col("light", "track");

        private static Color Col(string theme, string key)
        {
            var v = Palette.Value(theme, key);
            return Color.FromRgb((byte)((v >> 16) & 0xFF), (byte)((v >> 8) & 0xFF), (byte)(v & 0xFF));
        }

        public static Color C(int rgb)
        {
            return Color.FromRgb((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
        }
    }
}
