using System;
using System.Collections.Generic;
using System.Linq;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// Deleting and restoring a material.
    ///
    /// The delete is permanent from the user's side: the material leaves the materials screen, every
    /// sheet, every picker and every total, and the phone sync can never create it again. It is not a
    /// row deletion, and that is deliberate. A saved count, a movement, a transfer or a recipe that
    /// referenced the material keeps its numbers, its name and its unit, because the row is still
    /// there to answer for them - it is only flagged, and the flag hides it from the screens that
    /// build the future. Removing the row instead would leave every saved reference printing a blank
    /// name and a bare number, which is exactly the corruption he asked us to avoid.
    ///
    /// The folded name stays with the tombstone, so the phone adoption sees the name, knows it was
    /// deleted, and skips the row instead of creating the material a second time.
    /// </summary>
    public static class MaterialAdmin
    {
        public class Result
        {
            public bool Ok;
            public string Name = "";
            /// <summary>Why it was refused, in his words, ready for the dialog.</summary>
            public string Refused = "";
            /// <summary>What the delete costs, counted before it happens so the confirmation can say it.</summary>
            public int Recipes;
            public int Movements;
            public int Counts;
        }

        /// <summary>How much saved work points at this material. Read-only: the confirmation uses it.</summary>
        public static Result Impact(InventoryState s, Material m)
        {
            var r = new Result();
            if (s == null || m == null) { r.Refused = "الخامة مش موجودة"; return r; }
            r.Name = m.Name ?? "";
            r.Recipes = RecipeUses(s, m.Id);
            r.Movements = s.Movements.Count(x => x.MaterialId == m.Id);
            r.Counts = CountUses(s, m.Id);
            return r;
        }

        /// <summary>Deletes the material: out of every screen and total from now on, kept for what already points at it.</summary>
        public static Result Delete(InventoryState s, string id)
        {
            var m = InvMath.Material(s, id);
            if (m == null) { var miss = new Result(); miss.Refused = "الخامة مش موجودة"; return miss; }
            if (m.Deleted) { var again = new Result(); again.Name = m.Name ?? ""; again.Refused = "الخامة محذوفة أصلاً"; return again; }
            var r = Impact(s, m);
            m.Deleted = true;
            m.Active = false;
            r.Ok = true;
            return r;
        }

        /// <summary>
        /// Brings a tombstone back exactly as it was: same id, so every saved count and movement it
        /// already answers for lines up again. Refused when a live material now carries the same folded
        /// name, because two rows with one name would make the sheet and the phone match ambiguous.
        /// </summary>
        public static Result Restore(InventoryState s, string id)
        {
            var m = InvMath.Material(s, id);
            var r = new Result();
            if (m == null) { r.Refused = "الخامة مش موجودة"; return r; }
            if (!m.Deleted) { r.Name = m.Name ?? ""; r.Refused = "الخامة مش محذوفة"; return r; }
            r.Name = m.Name ?? "";
            var key = PhoneAdopt.Key(m.Name);
            var clash = s.Materials.FirstOrDefault(x => x != null && !x.Deleted && x.Id != m.Id && PhoneAdopt.Key(x.Name) == key);
            if (clash != null) { r.Refused = "فيه خامة شغالة بالاسم ده: " + clash.Name; return r; }
            m.Deleted = false;
            m.Active = true;
            r.Ok = true;
            return r;
        }

        /// <summary>A name already deleted, by the same folding the search and the phone use.</summary>
        public static Material TombstoneFor(InventoryState s, string name)
        {
            var key = PhoneAdopt.Key(name);
            if (key.Length == 0) return null;
            return s.Materials.FirstOrDefault(m => m != null && m.Deleted && PhoneAdopt.Key(m.Name) == key);
        }

        private static int RecipeUses(InventoryState s, string id)
        {
            var n = 0;
            foreach (var r in s.PrepRecipes)
            {
                if (r == null) continue;
                if (r.OutputMaterialId == id || (r.Inputs != null && r.Inputs.Any(x => x != null && x.MaterialId == id))) n++;
            }
            foreach (var r in s.ProductRecipes)
            {
                if (r != null && r.Lines != null && r.Lines.Any(x => x != null && x.MaterialId == id)) n++;
            }
            return n;
        }

        private static int CountUses(InventoryState s, string id)
        {
            var n = 0;
            foreach (var day in s.CountRecords)
            {
                if (day == null || day.Lines == null) continue;
                if (day.Lines.Any(x => x != null && x.MaterialId == id)) n++;
            }
            foreach (var byDate in s.Counts.Values)
            {
                if (byDate == null) continue;
                foreach (var day in byDate.Values)
                {
                    if (day == null || day.Lines == null) continue;
                    if (day.Lines.Any(x => x != null && x.MaterialId == id)) n++;
                }
            }
            return n;
        }
    }
}
