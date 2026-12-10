using System;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// One palette, two skins. Every value here is copied from the approved mockup (dark) or derived
    /// from it (light) so the two themes keep the same hierarchy and the same meaning per colour.
    /// </summary>
    public static class Theme
    {
        public static bool Dark = true;

        // ---- dark: the approved artboard ------------------------------------------------
        public static readonly Color DarkPage = C(0x0C1512);
        public static readonly Color DarkPageTop = C(0x13221D);
        public static readonly Color DarkSide = C(0x111D19);
        public static readonly Color DarkField = C(0x111D19);
        public static readonly Color DarkHover = C(0x16251F);
        public static readonly Color DarkRowLine = C(0x1F2F29);
        public static readonly Color DarkHeadLine = C(0x2E433B);
        public static readonly Color DarkText = C(0xE8F0EC);
        public static readonly Color DarkDim = C(0xA8B8B1);
        public static readonly Color DarkMute = C(0x8FA39B);
        public static readonly Color DarkGreen = C(0x5CE0A6);
        public static readonly Color DarkGreen2 = C(0x2FB583);
        public static readonly Color DarkBlue = C(0x5AA9FF);
        public static readonly Color DarkRed = C(0xFF6B57);
        public static readonly Color DarkRedName = C(0xFF8E7E);
        public static readonly Color DarkAmber = C(0xF5B642);
        public static readonly Color DarkTrack = C(0x24352F);

        // ---- light: the same design on paper --------------------------------------------
        public static readonly Color LightPage = C(0xF7F5EF);
        public static readonly Color LightPageTop = C(0xFFFFFF);
        public static readonly Color LightSide = C(0xFFFFFF);
        public static readonly Color LightField = C(0xFFFFFF);
        public static readonly Color LightHover = C(0xF2F0E7);
        public static readonly Color LightRowLine = C(0xECE8DD);
        public static readonly Color LightHeadLine = C(0xD9D4C4);
        public static readonly Color LightText = C(0x14201C);
        public static readonly Color LightDim = C(0x44524C);
        public static readonly Color LightMute = C(0x5F6D67);
        public static readonly Color LightGreen = C(0x0F7F4F);
        public static readonly Color LightGreen2 = C(0x0B6640);
        public static readonly Color LightBlue = C(0x1F5FA8);
        public static readonly Color LightRed = C(0xB8331F);
        public static readonly Color LightRedName = C(0x8F2415);
        public static readonly Color LightAmber = C(0x8A5C05);
        public static readonly Color LightTrack = C(0xE7E3D7);

        public static Color C(int rgb)
        {
            return Color.FromRgb((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
        }
    }
}
