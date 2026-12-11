using System;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The figures on the materials strip, and what kind each one is: the two stock values are money
    /// (the currency is drawn beside them as a unit), the under-threshold figure is a count of
    /// materials and must never be dressed as money. Kept here so the difference can be tested.
    /// </summary>
    public static class StockSummary
    {
        public static double TotalValue(InventoryState s)
            => InvMath.StoreValue(s, StoreKind.Restaurant) + InvMath.StoreValue(s, StoreKind.Factory);

        public static double FactoryValue(InventoryState s) => InvMath.StoreValue(s, StoreKind.Factory);

        /// <summary>The number alone: the strip draws the currency as its own small label.</summary>
        public static string TotalText(InventoryState s) => InvMath.FmtNum(TotalValue(s));

        public static string FactoryText(InventoryState s) => InvMath.FmtNum(FactoryValue(s));

        public static string FactoryNote(InventoryState s)
        {
            var total = TotalValue(s);
            if (total <= 0) return "مفيش مخزون مسجّل";
            return (int)Math.Round(FactoryValue(s) / total * 100) + "٪ من إجمالي المخزون";
        }

        /// <summary>A count of materials, not money.</summary>
        public static int LowCount(InventoryState s) => MaterialFilter.Count(s, s.Materials, MaterialFilter.Low);

        public static string LowText(InventoryState s) => LowCount(s).ToString();

        public static string LowNote(InventoryState s) => "من أصل " + InvMath.Live(s).Count + " خامة";

        public static string Currency(InventoryState s) => s.Settings.Currency;
    }
}
