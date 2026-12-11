using System.Collections.Generic;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The two halves of the dashboard's stores card as rows: the store values on one side, the alerts on
    /// the other. They are built here, together, so both sides always have the same number of rows and the
    /// view can put row i of one side beside row i of the other. Built as two separate stacks they drifted
    /// apart the moment one row wrapped, and the figures never sat on a shared line.
    /// </summary>
    public static class StoreCard
    {
        public sealed class Row
        {
            public string Label;
            public string Value = "";
            /// <summary>"plain", "warn", "bad" or "mute": the colour the row is drawn in.</summary>
            public string Level = "plain";
            /// <summary>True when the value is a number or an amount, so the view draws it with the number
            /// font: tabular figures, left-to-right, so digits and the currency never swap places.</summary>
            public bool IsQuantity;
        }

        /// <summary>Always two rows: the factory value and the restaurant value, zero or not.</summary>
        public static List<Row> StoreLines(InventoryState s)
        {
            return new List<Row>
            {
                new Row { Label = "قيمة مخزن المصنع", Value = InvMath.Money(s, InvMath.StoreValue(s, StoreKind.Factory)), IsQuantity = true },
                new Row { Label = "قيمة مخزن المطعم", Value = InvMath.Money(s, InvMath.StoreValue(s, StoreKind.Restaurant)), IsQuantity = true }
            };
        }

        /// <summary>
        /// The alert rows, at most <paramref name="max"/>: one per material under its alert, then the
        /// products with no recipe. Never empty - a quiet day says so in one muted row - so the side
        /// beside the store values is never shorter than its first row.
        /// </summary>
        public static List<Row> AlertLines(InventoryState s, int max = 6)
        {
            var rows = new List<Row>();
            foreach (var l in InvMath.LowStock(s))
            {
                if (rows.Count >= max) break;
                rows.Add(new Row
                {
                    Label = l.Name + " في " + (l.Store == StoreKind.Factory ? "المصنع" : "المطعم"),
                    Value = InvMath.FmtQty(s, InvMath.Material(s, l.MaterialId), l.Balance),
                    Level = "warn",
                    IsQuantity = true
                });
            }
            var noRecipe = InvMath.ProductsWithoutRecipe(s);
            if (rows.Count < max && noRecipe.Count > 0)
                rows.Add(new Row { Label = noRecipe.Count + " منتج من غير وصفة", Value = "مش بيسحب خامات", Level = "bad" });
            if (rows.Count == 0)
                rows.Add(new Row { Label = "مفيش تنبيهات النهاردة", Level = "mute" });
            return rows;
        }

        /// <summary>How many rows the card needs: the store side is always two, so this is never less.</summary>
        public static int RowCount(InventoryState s, int max = 6)
        {
            var alerts = AlertLines(s, max).Count;
            return alerts < 2 ? 2 : alerts;
        }
    }
}
