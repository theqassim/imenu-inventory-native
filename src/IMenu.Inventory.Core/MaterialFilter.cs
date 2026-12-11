using System;
using System.Collections.Generic;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// The materials screen's filter, kept out of the UI so it can be tested: which rows belong to
    /// which tab, what the tab counts are, and how the search box narrows the same list.
    /// </summary>
    public static class MaterialFilter
    {
        public const string All = "all";
        public const string Low = "low";
        public const string Zero = "zero";

        public static double Total(InventoryState s, Material m)
            => InvMath.Balance(s, m.Id, StoreKind.Restaurant) + InvMath.Balance(s, m.Id, StoreKind.Factory);

        /// <summary>ok, warn (close to its alert), or low (at or under it in either store).</summary>
        public static string State(InventoryState s, Material m)
        {
            if (m.Alert <= 0) return "ok";
            var min = Math.Min(InvMath.Balance(s, m.Id, StoreKind.Restaurant), InvMath.Balance(s, m.Id, StoreKind.Factory));
            if (min <= m.Alert) return "low";
            if (min <= m.Alert * 1.35) return "warn";
            return "ok";
        }

        public static bool InTab(InventoryState s, Material m, string tab)
        {
            if (tab == Low) return State(s, m) == "low";
            if (tab == Zero) return Total(s, m) <= 0;
            return true;
        }

        /// <summary>Name, kind, unit and section all answer the box, so "تشغيلية" or "كجم" both work.</summary>
        public static bool Matches(InventoryState s, Material m, string query)
        {
            if (query == null || query.Trim().Length == 0) return true;
            var text = m.Name + " " + (m.IsOperating ? "تشغيلية" : "أساسية") + " " +
                       InvMath.UnitLabel(s, m) + " " + (m.Section ?? "");
            return InvMath.SearchHit(text, query);
        }

        /// <summary>The tab and the search box are applied together, never one over the other.
        /// A deleted material is not in any of the tabs: it left the program.</summary>
        public static List<Material> Apply(InventoryState s, IEnumerable<Material> source, string tab, string query)
            => source.Where(m => m != null && !m.Deleted && InTab(s, m, tab) && Matches(s, m, query)).ToList();

        public static int Count(InventoryState s, IEnumerable<Material> source, string tab)
            => source.Count(m => m != null && !m.Deleted && InTab(s, m, tab));
    }
}
