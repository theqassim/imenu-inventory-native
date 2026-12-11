using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace IMenu.Inventory.Core
{
    public enum StoreKind { Factory, Restaurant }

    public class Unit
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string SubName { get; set; }
        public double SubPer { get; set; }
        public bool Builtin { get; set; }

        public string Caption()
        {
            if (SubPer > 0) return Name + " ← " + SubName;
            return Name + " (مفرد)";
        }
    }

    public class Material
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; } = "base";      // base | operating
        public string UnitId { get; set; }
        public double Price { get; set; }
        public double Alert { get; set; }
        public double LossPct { get; set; }
        public string Section { get; set; } = "";
        public bool Active { get; set; } = true;

        /// <summary>
        /// Deleted from the program by the user. The row stays in the list on purpose: a saved count,
        /// a movement or a recipe that referenced it keeps resolving its name and its unit, so nothing
        /// already saved changes shape when a material goes. A deleted row never reaches the sheet, a
        /// picker, a total or the phone adoption - it only appears in the محذوفة list, where it can be
        /// brought back.
        /// </summary>
        public bool Deleted { get; set; }

        public bool IsOperating => Kind == "operating";
    }

    public class Product
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public double Price { get; set; }
        public string Category { get; set; } = "";
    }

    public class RecipeLine
    {
        public string MaterialId { get; set; }
        public double Qty { get; set; }
        public double? LossPct { get; set; }
    }

    public class PrepRecipe
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string OutputMaterialId { get; set; }
        public double OutputQty { get; set; }
        public List<RecipeLine> Inputs { get; set; } = new List<RecipeLine>();
    }

    public class ProductRecipe
    {
        public string Id { get; set; }
        public long ProductId { get; set; }
        public string ProductName { get; set; }
        public List<RecipeLine> Lines { get; set; } = new List<RecipeLine>();
        public bool Confirmed { get; set; } = true;
        public string Source { get; set; } = "manual";
    }

    public class Suggestion
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; }
        public List<RecipeLine> Lines { get; set; } = new List<RecipeLine>();
    }

    public class Movement
    {
        public string Id { get; set; }
        public string Kind { get; set; }        // supply | prep | transfer | sale | saleReturn | waste | count
        public string MaterialId { get; set; }
        public StoreKind Store { get; set; }
        public double Qty { get; set; }
        public string Date { get; set; }        // yyyy-MM-dd
        public DateTime Ts { get; set; } = DateTime.Now;
        public string Note { get; set; } = "";
        public long? OrderId { get; set; }
        public long? ProductId { get; set; }
        public string Reason { get; set; } = "";
        public string Ref { get; set; } = "";
        public string Shift { get; set; } = "";
    }

    public class CountRow
    {
        public string MaterialId { get; set; }
        public string Name { get; set; }
        public string UnitLabel { get; set; }
        public double Opening { get; set; }
        public double Ins { get; set; }
        public double Outs { get; set; }
        public double Waste { get; set; }
        public double Expected { get; set; }
        public double? Actual { get; set; }
        public double Diff { get; set; }
        public bool Counted { get; set; }
    }

    public class CountTotals
    {
        public double Shortage { get; set; }
        public double Surplus { get; set; }
        public int Counted { get; set; }
        public int Items { get; set; }
    }

    public class CountDay
    {
        /// <summary>Also the ref its count movements carry, so saving clears only this record.</summary>
        public string Id { get; set; } = "";
        public string Date { get; set; } = "";
        public string StoreKey { get; set; } = "";             // factory | restaurant
        /// <summary>Closed cashier shifts this count covers. Empty = the whole day, as older records are.</summary>
        public List<string> ShiftIds { get; set; } = new List<string>();
        public string ShiftLabel { get; set; } = "";           // "#12 + #13"
        public string Window { get; set; } = "";               // "08:00 → 22:40"
        public List<CountRow> Lines { get; set; } = new List<CountRow>();
        public CountTotals Totals { get; set; } = new CountTotals();
        public DateTime SavedAt { get; set; } = DateTime.Now;
        public string Note { get; set; } = "";

        [System.Text.Json.Serialization.JsonIgnore]
        public bool WholeDay => ShiftIds == null || ShiftIds.Count == 0;
    }

    public class SyncedOrder
    {
        public string Date { get; set; }
        public double Total { get; set; }
        public string Shift { get; set; } = "";
        public string ShiftRef { get; set; } = "";
    }

    public class SyncState
    {
        public Dictionary<string, SyncedOrder> Orders { get; set; } = new Dictionary<string, SyncedOrder>();
        public Dictionary<string, SyncedOrder> Returns { get; set; } = new Dictionary<string, SyncedOrder>();
        public DateTime? LastRun { get; set; }
    }

    public class Settings
    {
        public string CashierDbPath { get; set; } = "";
        public string Branch { get; set; } = "";
        public string Currency { get; set; } = "ج.م";
        public string Theme { get; set; } = "dark";
        public DateTime? LastSyncAt { get; set; }

        /// <summary>The welcome screen: on by default, skipped for the rest of the day once seen.</summary>
        public bool IntroEnabled { get; set; } = true;

        /// <summary>"yyyy-MM-dd" of the last day the intro was finished or skipped. Empty = never seen.</summary>
        public string IntroSeenOn { get; set; } = "";

        // phone sync (local network first, Bluetooth only when there is no network)
        public bool SyncEnabled { get; set; } = true;
        public string SyncDisplayName { get; set; } = "LAB-PC";
        public string SyncPairKey { get; set; } = "";
        public string BtComPort { get; set; } = "";
        public DateTime? LastPhoneReceiveAt { get; set; }
        public bool ShortcutCreated { get; set; }
        /// <summary>Key the cashier must send with every shift post. Generated on first run.</summary>
        public string ShiftKey { get; set; } = "";
    }

    public class InventoryState
    {
        public int Version { get; set; } = 1;
        public Settings Settings { get; set; } = new Settings();
        public List<Unit> Units { get; set; } = new List<Unit>();
        public List<Material> Materials { get; set; } = new List<Material>();
        public List<Product> Products { get; set; } = new List<Product>();
        public List<PrepRecipe> PrepRecipes { get; set; } = new List<PrepRecipe>();
        public List<ProductRecipe> ProductRecipes { get; set; } = new List<ProductRecipe>();
        public List<Suggestion> Suggestions { get; set; } = new List<Suggestion>();
        public List<Movement> Movements { get; set; } = new List<Movement>();
        /// <summary>Every saved daily count, one record per shift selection. Empty selection = a whole-day count.</summary>
        public List<CountDay> CountRecords { get; set; } = new List<CountDay>();

        /// <summary>Where older files kept one count per day per store. Read once by MigrateCounts, then left empty.</summary>
        public Dictionary<string, Dictionary<string, CountDay>> Counts { get; set; } = new Dictionary<string, Dictionary<string, CountDay>>();
        public Dictionary<string, CountDay> MonthCloses { get; set; } = new Dictionary<string, CountDay>();
        public SyncState Sync { get; set; } = new SyncState();

        /// <summary>Daily stocktakes received from the phone, one per day_key.</summary>
        public Dictionary<string, ReceivedDay> Received { get; set; } = new Dictionary<string, ReceivedDay>();

        /// <summary>Closed cashier shifts received over the network, one per shift_id.</summary>
        public Dictionary<string, ShiftDay> Shifts { get; set; } = new Dictionary<string, ShiftDay>();

        public static InventoryState CreateEmpty()
        {
            var s = new InventoryState();
            s.Units = DefaultUnits();
            return s;
        }

        public static List<Unit> DefaultUnits()
        {
            return new List<Unit>
            {
                new Unit { Id = "u_kg", Name = "كجم", SubName = "جرام", SubPer = 1000, Builtin = true },
                new Unit { Id = "u_l", Name = "لتر", SubName = "ملي", SubPer = 1000, Builtin = true },
                new Unit { Id = "u_ctn", Name = "كرتونة", SubName = "قطعة", SubPer = 24, Builtin = true },
                new Unit { Id = "u_pc", Name = "قطعة", SubPer = 0, Builtin = true },
                new Unit { Id = "u_g", Name = "جرام", SubPer = 0, Builtin = true },
                new Unit { Id = "u_ml", Name = "ملي", SubPer = 0, Builtin = true },
                new Unit { Id = "u_chicken", Name = "فرخة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_bag", Name = "كيس", SubPer = 0, Builtin = false },
                new Unit { Id = "u_bundle", Name = "ربطة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_net", Name = "شبكة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_btl", Name = "زجاجة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_box", Name = "علبة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_sack", Name = "شيكارة", SubPer = 0, Builtin = false },
                new Unit { Id = "u_jerry", Name = "جركن", SubPer = 0, Builtin = false }
            };
        }
    }

    public static class InvMath
    {
        public static double Round(double v) => Math.Round(v, 3);
        public static double Round2(double v) => Math.Round(v, 2);
        public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");

        public static string ShiftDate(string date, int days)
        {
            var d = DateTime.ParseExact(date, "yyyy-MM-dd", null);
            return d.AddDays(days).ToString("yyyy-MM-dd");
        }

        public static Material Material(InventoryState s, string id) => s.Materials.FirstOrDefault(m => m.Id == id);

        /// <summary>The materials the program still works with: everything the user has not deleted.</summary>
        public static List<Material> Live(InventoryState s) => s.Materials.Where(m => m != null && !m.Deleted).ToList();

        /// <summary>The tombstones, newest last, as the محذوفة list shows them.</summary>
        public static List<Material> Deleted(InventoryState s) => s.Materials.Where(m => m != null && m.Deleted).ToList();
        public static Unit Unit(InventoryState s, string id) => s.Units.FirstOrDefault(u => u.Id == id) ?? s.Units.FirstOrDefault();

        /// <summary>
        /// What a search compares: no diacritics, one shape for alef/ya/ta-marbuta, no tatweel, lower case.
        /// So "توميه" finds "تومية" and "كيلو" finds "كجم" only when the text says so.
        /// </summary>
        public static string FoldText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (var raw in text)
            {
                var c = raw;
                if (c >= '\u064B' && c <= '\u0652') continue;   // tashkeel
                if (c == '\u0640') continue;                      // tatweel
                if (c == '\u0623' || c == '\u0625' || c == '\u0622' || c == '\u0671') c = '\u0627';
                else if (c == '\u0649') c = '\u064A';
                else if (c == '\u0629') c = '\u0647';
                else if (c == '\u0624') c = '\u0648';
                else if (c == '\u0626') c = '\u064A';
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>Every word in the query has to appear in the text. An empty query matches everything.</summary>
        public static bool SearchHit(string text, string query)
        {
            var q = FoldText(query).Trim();
            if (q.Length == 0) return true;
            var hay = FoldText(text);
            foreach (var word in q.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                if (!WordHit(hay, word)) return false;
            return true;
        }

        /// <summary>
        /// One query word against the folded text: as typed, or with its definite article dropped, so
        /// "البطاطس" finds "بطاطس". The other direction needs nothing - "بطاطس" is already inside
        /// "البطاطس" as a substring. Only a word long enough to still have two letters left is trimmed,
        /// so a two-letter query cannot turn into a match-everything.
        /// </summary>
        private static bool WordHit(string hay, string word)
        {
            if (hay.IndexOf(word, StringComparison.Ordinal) >= 0) return true;
            if (word.Length >= 4 && word.StartsWith("ال", StringComparison.Ordinal))
                return hay.IndexOf(word.Substring(2), StringComparison.Ordinal) >= 0;
            return false;
        }

        /// <summary>The unit a material is counted in, or null when the id is empty or unknown.</summary>
        public static Unit UnitOfMaterial(InventoryState s, string materialId)
        {
            var m = string.IsNullOrEmpty(materialId) ? null : Material(s, materialId);
            return m == null ? null : Unit(s, m.UnitId);
        }

        /// <summary>What a prep recipe can produce: the operating materials. Empty means no recipe can be made yet.</summary>
        public static List<Material> OperatingMaterials(InventoryState s)
            => s.Materials.Where(m => m.IsOperating && !m.Deleted).ToList();

        public static string UnitLabel(InventoryState s, Material m)
        {
            var u = m == null ? null : Unit(s, m.UnitId);
            return u == null ? "" : u.Name;
        }

        public static string FmtQty(InventoryState s, Material m, double qty)
        {
            var u = m == null ? null : Unit(s, m.UnitId);
            var n = Round(qty);
            if (u == null) return n.ToString("0.###");
            var sign = n < 0 ? "-" : "";
            n = Math.Abs(n);
            if (u.SubPer > 0)
            {
                var whole = (int)Math.Floor(n + 1e-9);
                var sub = (int)Math.Round((n - whole) * u.SubPer);
                if (sub == (int)u.SubPer) { whole += 1; sub = 0; }
                if (whole > 0 && sub > 0) return sign + whole + " " + u.Name + " و" + sub + " " + u.SubName;
                if (whole > 0) return sign + whole + " " + u.Name;
                if (sub > 0) return sign + sub + " " + u.SubName;
                return "0 " + u.Name;
            }
            return sign + (Math.Abs(n - Math.Round(n)) < 0.001 ? Math.Round(n).ToString("0") : n.ToString("0.###")) + " " + u.Name;
        }

        public static string FmtNum(double n) => Round2(n).ToString("#,##0.##");
        public static string Money(InventoryState s, double v) => FmtNum(v) + " " + s.Settings.Currency;

        public static double Balance(InventoryState s, string materialId, StoreKind store)
            => Round(s.Movements.Where(m => m.MaterialId == materialId && m.Store == store).Sum(m => m.Qty));

        public static double BalanceBefore(InventoryState s, string materialId, StoreKind store, string date)
            => Round(s.Movements.Where(m => m.MaterialId == materialId && m.Store == store && string.CompareOrdinal(m.Date, date) < 0).Sum(m => m.Qty));

        public class DayNet { public double Ins; public double Outs; public double Waste; }

        public static DayNet NetOn(InventoryState s, string materialId, StoreKind store, string date)
        {
            var r = new DayNet();
            foreach (var m in s.Movements)
            {
                if (m.MaterialId != materialId || m.Store != store || m.Date != date || m.Kind == "count") continue;
                if (m.Kind == "waste") { r.Waste += -m.Qty; continue; }
                if (m.Qty >= 0) r.Ins += m.Qty; else r.Outs += -m.Qty;
            }
            r.Ins = Round(r.Ins); r.Outs = Round(r.Outs); r.Waste = Round(r.Waste);
            return r;
        }

        public static double LossOf(Material m, RecipeLine line)
        {
            var v = line != null && line.LossPct.HasValue ? line.LossPct.Value : (m != null ? m.LossPct : 0);
            return v > 0 ? v : 0;
        }

        public static double StoreValue(InventoryState s, StoreKind store)
            => Round(s.Materials.Where(m => m != null && !m.Deleted).Sum(m => Math.Max(0, Balance(s, m.Id, store)) * m.Price));

        public static void Push(InventoryState s, Movement mv)
        {
            if (string.IsNullOrEmpty(mv.Id)) mv.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
            s.Movements.Add(mv);
        }

        public static Movement AddSupply(InventoryState s, string materialId, double qty, double? price, string supplier, string date, string note = "")
        {
            var m = Material(s, materialId);
            if (m == null || qty <= 0) return null;
            if (price.HasValue && price.Value > 0) m.Price = price.Value;
            var mv = new Movement
            {
                Kind = "supply", MaterialId = materialId, Store = StoreKind.Factory,
                Qty = Round(qty), Date = date ?? Today(), Note = note, Reason = supplier ?? ""
            };
            Push(s, mv);
            return mv;
        }

        public static string Transfer(InventoryState s, string materialId, double qty, string date, string note = "")
        {
            var m = Material(s, materialId);
            if (m == null || qty <= 0) return null;
            var refId = Guid.NewGuid().ToString("N").Substring(0, 10);
            Push(s, new Movement { Kind = "transfer", MaterialId = materialId, Store = StoreKind.Factory, Qty = Round(-qty), Date = date ?? Today(), Ref = refId, Note = note });
            Push(s, new Movement { Kind = "transfer", MaterialId = materialId, Store = StoreKind.Restaurant, Qty = Round(qty), Date = date ?? Today(), Ref = refId, Note = note });
            return refId;
        }

        public static Movement AddWaste(InventoryState s, string materialId, double qty, StoreKind store, string reason, string date, string note = "")
        {
            var m = Material(s, materialId);
            if (m == null || qty <= 0) return null;
            var mv = new Movement { Kind = "waste", MaterialId = materialId, Store = store, Qty = Round(-qty), Date = date ?? Today(), Reason = reason ?? "", Note = note ?? "" };
            Push(s, mv);
            return mv;
        }

        public class PrepResult { public bool Ok; public string Error; public List<string> Short = new List<string>(); }

        /// <summary>What one input line takes from the store for a run: qty x factor x (1 + loss%), loss from the line, else the material.</summary>
        public static double PrepNeed(InventoryState s, RecipeLine inp, double factor)
        {
            var m = Material(s, inp.MaterialId);
            return Round(inp.Qty * factor * (1 + LossOf(m, inp) / 100.0));
        }

        /// <summary>Returns the chain (Arabic names) if saving this recipe would make a material depend on itself, else null.</summary>
        public static string PrepCycle(InventoryState s, string recipeId, string outputId, IEnumerable<RecipeLine> inputs)
        {
            // edges: output material -> its input materials, from every saved recipe except the one being saved, plus the new one
            var edges = new Dictionary<string, List<string>>();
            foreach (var r in s.PrepRecipes)
            {
                if (r.Id == recipeId) continue;
                if (!edges.ContainsKey(r.OutputMaterialId)) edges[r.OutputMaterialId] = new List<string>();
                edges[r.OutputMaterialId].AddRange(r.Inputs.Select(i => i.MaterialId));
            }
            if (!edges.ContainsKey(outputId)) edges[outputId] = new List<string>();
            edges[outputId].AddRange(inputs.Select(i => i.MaterialId));

            // is outputId reachable from one of its own inputs?
            Func<string, string> nm = id => { var m = Material(s, id); return m != null ? m.Name : id; };
            foreach (var start in inputs.Select(i => i.MaterialId).Distinct())
            {
                var seen = new HashSet<string>();
                var stack = new Stack<List<string>>();
                stack.Push(new List<string> { outputId, start });
                while (stack.Count > 0)
                {
                    var path = stack.Pop();
                    var last = path[path.Count - 1];
                    if (last == outputId) return string.Join(" ← ", path.Select(nm));
                    if (!seen.Add(last)) continue;
                    List<string> next;
                    if (!edges.TryGetValue(last, out next)) continue;
                    foreach (var n in next.Distinct())
                        stack.Push(new List<string>(path) { n });
                }
            }
            return null;
        }

        public static PrepResult RunPrep(InventoryState s, PrepRecipe rec, double outputQty, string date)
        {
            var res = new PrepResult();
            if (rec == null) { res.Error = "الوصفة غير موجودة"; return res; }
            if (outputQty <= 0) { res.Error = "الكمية الناتجة لازم تكون أكبر من صفر"; return res; }
            var factor = outputQty / (rec.OutputQty <= 0 ? 1 : rec.OutputQty);
            foreach (var inp in rec.Inputs)
            {
                var need = PrepNeed(s, inp, factor);
                if (Balance(s, inp.MaterialId, StoreKind.Factory) + 1e-9 < need)
                {
                    var mm = Material(s, inp.MaterialId);
                    res.Short.Add((mm != null ? mm.Name : inp.MaterialId) + " ناقص " + FmtNum(need));
                }
            }
            if (res.Short.Count > 0) { res.Error = "مفيش رصيد كافي في المصنع"; return res; }
            var runId = Guid.NewGuid().ToString("N").Substring(0, 10);
            foreach (var inp in rec.Inputs)
                Push(s, new Movement { Kind = "prep", MaterialId = inp.MaterialId, Store = StoreKind.Factory, Qty = Round(-PrepNeed(s, inp, factor)), Date = date ?? Today(), Ref = runId });
            Push(s, new Movement { Kind = "prep", MaterialId = rec.OutputMaterialId, Store = StoreKind.Factory, Qty = Round(outputQty), Date = date ?? Today(), Ref = runId });
            res.Ok = true;
            return res;
        }

        public static ProductRecipe RecipeForProduct(InventoryState s, long productId)
            => s.ProductRecipes.FirstOrDefault(r => r.ProductId == productId && r.Confirmed && r.Lines.Count > 0);

        public class SyncResult { public int Created; public double Revenue; public List<Product> Missing = new List<Product>(); }

        public static SyncResult SyncSales(InventoryState s, IEnumerable<CashierOrder> orders, IEnumerable<CashierReturn> returns, string date)
        {
            var res = new SyncResult();
            var missing = new Dictionary<long, Product>();
            foreach (var o in orders)
            {
                var key = o.Id.ToString();
                if (s.Sync.Orders.ContainsKey(key)) continue;
                var d = string.IsNullOrEmpty(o.CreatedAt) ? date : o.CreatedAt.Substring(0, Math.Min(10, o.CreatedAt.Length));
                res.Revenue += o.Total;
                foreach (var it in o.Items)
                {
                    var rec = RecipeForProduct(s, it.ProductId);
                    if (rec == null)
                    {
                        if (!missing.ContainsKey(it.ProductId))
                            missing[it.ProductId] = s.Products.FirstOrDefault(p => p.Id == it.ProductId) ?? new Product { Id = it.ProductId, Name = it.Name };
                        continue;
                    }
                    foreach (var ln in rec.Lines)
                    {
                        var m = Material(s, ln.MaterialId);
                        if (m == null) continue;
                        var eff = ln.Qty * (1 + LossOf(m, ln) / 100.0);
                        Push(s, new Movement
                        {
                            Kind = "sale", MaterialId = ln.MaterialId, Store = StoreKind.Restaurant,
                            Qty = Round(-eff * it.Qty), Date = d, OrderId = o.Id, ProductId = it.ProductId
                        });
                        res.Created++;
                    }
                }
                s.Sync.Orders[key] = new SyncedOrder { Date = d, Total = o.Total };
            }
            foreach (var r in returns)
            {
                var key = "r" + r.Id;
                if (s.Sync.Returns.ContainsKey(key)) continue;
                // a return counts only when its sale was recorded here
                if (!s.Sync.Orders.ContainsKey(r.OrderId.ToString())) continue;
                foreach (var it in r.Items)
                {
                    var rec = RecipeForProduct(s, it.ProductId);
                    if (rec == null) continue;
                    foreach (var ln in rec.Lines)
                    {
                        if (Material(s, ln.MaterialId) == null) continue;
                        Push(s, new Movement
                        {
                            Kind = "saleReturn", MaterialId = ln.MaterialId, Store = StoreKind.Restaurant,
                            Qty = Round(ln.Qty * it.Qty), Date = string.IsNullOrEmpty(r.Date) ? date : r.Date, OrderId = r.OrderId
                        });
                    }
                }
                s.Sync.Returns[key] = new SyncedOrder { Date = date };
            }
            s.Sync.LastRun = DateTime.Now;
            s.Settings.LastSyncAt = DateTime.Now;
            res.Missing = missing.Values.ToList();
            return res;
        }

        public static (double Total, int Count) SalesDay(InventoryState s, string date)
        {
            double total = 0; int n = 0;
            foreach (var kv in s.Sync.Orders)
                if (kv.Value.Date == date) { total += kv.Value.Total; n++; }
            return (Round(total), n);
        }

        public static List<CountRow> StocktakeLines(InventoryState s, StoreKind store, string date)
            => StocktakeLines(s, store, date, null, null);

        /// <summary>
        /// One row per active material. No shift selection keeps the whole-day numbers exactly as before.
        /// With a selection, sales follow their own shift number and every other movement follows the
        /// clock window of the selected shifts. The opening also carries the adjustments of the other
        /// counts saved on the same day, so a second count starts from the last physical count.
        /// </summary>
        public static List<CountRow> StocktakeLines(InventoryState s, StoreKind store, string date, IList<string> shiftIds, string ignoreCountRef = null,
            IDictionary<string, PhoneRow> phone = null)
        {
            var span = Span(s, shiftIds);
            var scoped = span.Any;
            var list = new List<CountRow>();
            foreach (var m in s.Materials.Where(x => x.Active && !x.Deleted))
            {
                var opening = Round(BalanceBefore(s, m.Id, store, date) + CountedBefore(s, m.Id, store, date, ignoreCountRef));
                var d = scoped ? NetOnShifts(s, m.Id, store, date, span) : NetOn(s, m.Id, store, date);
                // The phone's row stands in only where the program has nothing of its own for this
                // material on this day: its قبل for a material with no opening, and its وارد/هالك/المبيع
                // for a material with no movement at all. Where the program has its own numbers they win,
                // and the difference against the phone's count is the real فرق he wants to see.
                PhoneRow p = null;
                if (phone != null) phone.TryGetValue(m.Id, out p);
                if (p != null)
                {
                    if (Math.Abs(opening) < 0.0005) opening = Round(p.Opening);
                    if (Math.Abs(d.Ins) < 0.0005 && Math.Abs(d.Outs) < 0.0005 && Math.Abs(d.Waste) < 0.0005)
                    {
                        d.Ins = Round(p.Added); d.Outs = Round(p.Sold); d.Waste = Round(p.Waste);
                    }
                }
                // Each of the four inputs is rounded once to a step the unit can print, and المتوقع is
                // computed from those rounded numbers, so the row adds up as printed. Without this a
                // half chicken would print as 1 in one cell and 2 in the next and the row would stop
                // reconciling the moment the sheet stopped showing decimals.
                var unit = Unit(s, m.UnitId);
                var per = unit != null ? unit.SubPer : 0;
                opening = DailyReport.PrintRounded(opening, per);
                d.Ins = DailyReport.PrintRounded(d.Ins, per);
                d.Outs = DailyReport.PrintRounded(d.Outs, per);
                d.Waste = DailyReport.PrintRounded(d.Waste, per);
                list.Add(new CountRow
                {
                    MaterialId = m.Id, Name = m.Name, UnitLabel = UnitLabel(s, m),
                    Opening = opening, Ins = d.Ins, Outs = d.Outs, Waste = d.Waste,
                    Expected = DailyReport.PrintRounded(opening + d.Ins - d.Outs - d.Waste, per)
                });
            }
            return list;
        }

        /// <summary>The newest stocktake the phone sent for a date, or null when it sent none.</summary>
        public static ReceivedDay PhoneDay(InventoryState s, string date)
        {
            ReceivedDay best = null;
            if (s == null || s.Received == null) return null;
            foreach (var kv in s.Received)
            {
                var d = kv.Value;
                if (d == null || d.Date != date) continue;
                if (best == null || d.ReceivedAt > best.ReceivedAt) best = d;
            }
            return best;
        }

        /// <summary>What the other counts of the same day already moved this material by (a physical count, not a sale).</summary>
        private static double CountedBefore(InventoryState s, string materialId, StoreKind store, string date, string ignoreRef)
        {
            double sum = 0;
            foreach (var m in s.Movements)
            {
                if (m.Kind != "count" || m.MaterialId != materialId || m.Store != store || m.Date != date) continue;
                if (!string.IsNullOrEmpty(ignoreRef) && m.Ref == ignoreRef) continue;
                sum += m.Qty;
            }
            return Round(sum);
        }

        /// <summary>Movements that belong to the selected shifts: sales and returns by their shift number, everything else by the clock window.</summary>
        public static DayNet NetOnShifts(InventoryState s, string materialId, StoreKind store, string date, ShiftSpan span)
        {
            var r = new DayNet();
            foreach (var m in s.Movements)
            {
                if (m.MaterialId != materialId || m.Store != store || m.Date != date || m.Kind == "count") continue;
                bool take;
                if (m.Kind == "sale" || m.Kind == "saleReturn")
                    take = !string.IsNullOrEmpty(m.Shift) && span.Numbers.Contains(m.Shift);
                else
                    take = span.Timed && m.Ts >= span.From && m.Ts <= span.To;
                if (!take) continue;
                if (m.Kind == "waste") { r.Waste += -m.Qty; continue; }
                if (m.Qty >= 0) r.Ins += m.Qty; else r.Outs += -m.Qty;
            }
            r.Ins = Round(r.Ins); r.Outs = Round(r.Outs); r.Waste = Round(r.Waste);
            return r;
        }

        /// <summary>The shifts a count covers, with the label and the clock window they share.</summary>
        public class ShiftSpan
        {
            public List<ShiftDay> Shifts = new List<ShiftDay>();
            public HashSet<string> Numbers = new HashSet<string>();
            public DateTime From = DateTime.MinValue;
            public DateTime To = DateTime.MaxValue;
            /// <summary>True only when every selected shift had readable open and close times.</summary>
            public bool Timed;
            public string Label = "";
            public string Window = "";
            public bool Any => Shifts.Count > 0;
        }

        public static DateTime? TimeOf(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var t = text.Trim();
            DateTime d;
            if (DateTime.TryParseExact(t, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParseExact(t, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(t, out d)) return d;
            return null;
        }

        public static ShiftSpan Span(InventoryState s, IEnumerable<string> shiftIds)
        {
            var sp = new ShiftSpan();
            if (s.Shifts == null) return sp;
            foreach (var id in Normalize(shiftIds))
            {
                ShiftDay d;
                if (!s.Shifts.TryGetValue(id, out d) || d == null) continue;
                sp.Shifts.Add(d);
                if (!string.IsNullOrEmpty(d.ShiftNumber)) sp.Numbers.Add(d.ShiftNumber);
            }
            sp.Shifts = sp.Shifts.OrderBy(x => string.IsNullOrEmpty(x.OpenedAt) ? "9" : x.OpenedAt, StringComparer.Ordinal).ToList();
            sp.Label = LabelOf(sp.Shifts);
            bool anyFrom = false, anyTo = false;
            foreach (var d in sp.Shifts)
            {
                var o = TimeOf(d.OpenedAt);
                var c = TimeOf(d.ClosedAt);
                if (o.HasValue) { if (!anyFrom || o.Value < sp.From) sp.From = o.Value; anyFrom = true; }
                if (c.HasValue) { if (!anyTo || c.Value > sp.To) sp.To = c.Value; anyTo = true; }
            }
            sp.Timed = anyFrom && anyTo && sp.Shifts.Count > 0;
            sp.Window = sp.Timed ? sp.From.ToString("HH:mm") + " → " + sp.To.ToString("HH:mm") : "";
            return sp;
        }

        public static string LabelOf(IEnumerable<ShiftDay> shifts)
        {
            var parts = new List<string>();
            foreach (var sh in shifts.Where(x => x != null))
                parts.Add("#" + (string.IsNullOrEmpty(sh.ShiftNumber) ? sh.ShiftId : sh.ShiftNumber));
            return string.Join(" + ", parts);
        }

        /// <summary>Same set of shifts, whatever the order they were picked in.</summary>
        public static List<string> Normalize(IEnumerable<string> shiftIds)
            => (shiftIds ?? Enumerable.Empty<string>()).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();

        public static bool SameSelection(CountDay c, List<string> want)
            => Normalize(c == null ? null : c.ShiftIds).SequenceEqual(want);

        /// <summary>Every count saved for that store and day, oldest first. Empty selection records are the whole day.</summary>
        public static List<CountDay> CountsOn(InventoryState s, StoreKind store, string date)
        {
            var list = new List<CountDay>();
            if (s.CountRecords == null) return list;
            foreach (var c in s.CountRecords)
                if (c != null && c.Date == date && c.StoreKey == StoreKey(store)) list.Add(c);
            return list.OrderBy(c => c.SavedAt).ToList();
        }

        /// <summary>The day's main count: the whole-day one when it exists, else the newest.</summary>
        public static CountDay CountOf(InventoryState s, StoreKind store, string date)
        {
            var all = CountsOn(s, store, date);
            if (all.Count == 0) return null;
            var whole = all.LastOrDefault(c => c.WholeDay);
            return whole ?? all[all.Count - 1];
        }

        /// <summary>The record saved for exactly this shift selection, or null.</summary>
        public static CountDay CountFor(InventoryState s, StoreKind store, string date, IEnumerable<string> shiftIds)
        {
            var want = Normalize(shiftIds);
            foreach (var c in CountsOn(s, store, date))
                if (SameSelection(c, want)) return c;
            return null;
        }

        /// <summary>Moves a file written before shift-scoped counts (one count per day per store) into CountRecords.</summary>
        public static void MigrateCounts(InventoryState s)
        {
            if (s == null) return;
            if (s.CountRecords == null) s.CountRecords = new List<CountDay>();
            if (s.Counts == null) { s.Counts = new Dictionary<string, Dictionary<string, CountDay>>(); return; }
            foreach (var date in s.Counts.Keys.ToList())
            {
                var per = s.Counts[date];
                if (per == null) continue;
                foreach (var kv in per)
                {
                    var c = kv.Value;
                    if (c == null) continue;
                    if (s.CountRecords.Any(x => x != null && x.Date == date && x.StoreKey == kv.Key && x.SavedAt == c.SavedAt)) continue;
                    if (string.IsNullOrEmpty(c.Id)) c.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
                    c.Date = date;
                    c.StoreKey = kv.Key;
                    if (c.ShiftIds == null) c.ShiftIds = new List<string>();
                    s.CountRecords.Add(c);
                }
            }
            s.Counts = new Dictionary<string, Dictionary<string, CountDay>>();
        }

        public static void ClearCount(InventoryState s, StoreKind store, string date)
            => s.Movements.RemoveAll(m => m.Kind == "count" && m.Store == store && m.Date == date);

        /// <summary>Clears only the movements one saved count owns.</summary>
        public static void ClearCountRef(InventoryState s, string refId)
        {
            if (string.IsNullOrEmpty(refId)) return;
            s.Movements.RemoveAll(m => m.Kind == "count" && m.Ref == refId);
        }

        public static CountDay SaveCount(InventoryState s, StoreKind store, string date, Dictionary<string, double?> actuals, string note = "")
            => SaveCount(s, store, date, actuals, null, note);

        /// <summary>
        /// Saves one count for a day. A shift selection is a record of its own and sits beside the others;
        /// saving clears only that selection's own movements, never another selection's. Each count
        /// movement is the gap between the physical number and the expected one, and a later count's
        /// opening carries the earlier counts of the same day, so two counts of one day cannot double count.
        /// </summary>
        public static CountDay SaveCount(InventoryState s, StoreKind store, string date, Dictionary<string, double?> actuals, IList<string> shiftIds, string note = "")
        {
            if (s.CountRecords == null) s.CountRecords = new List<CountDay>();
            var want = Normalize(shiftIds);
            var existing = CountFor(s, store, date, want);
            var recordId = existing != null && !string.IsNullOrEmpty(existing.Id) ? existing.Id : Guid.NewGuid().ToString("N").Substring(0, 10);

            ClearCountRef(s, recordId);
            var phoneDay = store == StoreKind.Restaurant ? PhoneDay(s, date) : null;
            var lines = StocktakeLines(s, store, date, want, recordId, phoneDay == null ? null : phoneDay.PhoneRows);
            var span = Span(s, want);
            var day = new CountDay
            {
                Id = recordId, Date = date, StoreKey = StoreKey(store),
                ShiftIds = want, ShiftLabel = span.Label, Window = span.Window,
                Note = note ?? "", SavedAt = DateTime.Now
            };
            foreach (var ln in lines)
            {
                double? raw = actuals.ContainsKey(ln.MaterialId) ? actuals[ln.MaterialId] : null;
                var m = Material(s, ln.MaterialId);
                var row = ln;
                row.Counted = raw.HasValue;
                if (raw.HasValue)
                {
                    row.Actual = Round(raw.Value);
                    row.Diff = Round(raw.Value - ln.Expected);
                    var value = Round(row.Diff * (m != null ? m.Price : 0));
                    if (row.Diff < 0) day.Totals.Shortage += value; else day.Totals.Surplus += value;
                    day.Totals.Counted++;
                    // A count movement is the gap between the physical number and the expected one at that
                    // moment, so counts of the same day chain: each one starts from the previous physical
                    // number and they never add up to more than the last one said.
                    Push(s, new Movement
                    {
                        Kind = "count", MaterialId = ln.MaterialId, Store = store, Qty = row.Diff, Date = date,
                        Ref = recordId, Note = "expected=" + ln.Expected + ";actual=" + row.Actual
                    });
                }
                day.Totals.Items++;
                day.Lines.Add(row);
            }
            day.Totals.Shortage = Round(day.Totals.Shortage);
            day.Totals.Surplus = Round(day.Totals.Surplus);
            if (existing != null) s.CountRecords[s.CountRecords.IndexOf(existing)] = day;
            else s.CountRecords.Add(day);
            return day;
        }

        public static string StoreKey(StoreKind store) => store == StoreKind.Factory ? "factory" : "restaurant";

        public class MonthClose
        {
            public string Month;
            public Dictionary<StoreKind, List<CountRow>> Rows = new Dictionary<StoreKind, List<CountRow>>();
            public Dictionary<StoreKind, double> Value = new Dictionary<StoreKind, double>();
            public Dictionary<StoreKind, double> WasteValue = new Dictionary<StoreKind, double>();
        }

        public static MonthClose MonthlyClose(InventoryState s, string month)
        {
            var firstNext = NextMonthFirst(month);
            var mc = new MonthClose { Month = month };
            foreach (StoreKind store in new[] { StoreKind.Factory, StoreKind.Restaurant })
            {
                var rows = new List<CountRow>();
                double value = 0, wasteValue = 0;
                foreach (var m in s.Materials.Where(x => x != null && !x.Deleted))
                {
                    var qty = BalanceBefore(s, m.Id, store, firstNext);
                    var waste = s.Movements.Where(x => x.Kind == "waste" && x.MaterialId == m.Id && x.Store == store && x.Date.StartsWith(month)).Sum(x => Math.Abs(x.Qty));
                    value += qty * m.Price;
                    wasteValue += waste * m.Price;
                    rows.Add(new CountRow { MaterialId = m.Id, Name = m.Name, Expected = Round(qty), Waste = Round(waste), Diff = Round(waste * m.Price) });
                }
                mc.Rows[store] = rows;
                mc.Value[store] = Round(value);
                mc.WasteValue[store] = Round(wasteValue);
            }
            return mc;
        }

        public static string NextMonthFirst(string month)
        {
            var parts = month.Split('-');
            int y = int.Parse(parts[0]), m = int.Parse(parts[1]);
            if (m == 12) { y++; m = 1; } else m++;
            return y + "-" + m.ToString("00") + "-01";
        }

        public class LowItem { public string MaterialId; public string Name; public StoreKind Store; public double Balance; public double Alert; }

        public static List<LowItem> LowStock(InventoryState s)
        {
            var list = new List<LowItem>();
            foreach (var m in s.Materials.Where(x => x != null && !x.Deleted))
            {
                if (m.Alert <= 0) continue;
                foreach (var store in new[] { StoreKind.Factory, StoreKind.Restaurant })
                {
                    var b = Balance(s, m.Id, store);
                    if (b <= m.Alert) list.Add(new LowItem { MaterialId = m.Id, Name = m.Name, Store = store, Balance = b, Alert = m.Alert });
                }
            }
            return list;
        }

        public static List<Product> ProductsWithoutRecipe(InventoryState s)
            => s.Products.Where(p => RecipeForProduct(s, p.Id) == null).ToList();

        public class DashboardData
        {
            public string Date;
            public double SalesTotal; public int SalesCount;
            public double Consumption; public double WasteValue;
            public double RestaurantValue; public double FactoryValue;
            public double Shortage; public double Surplus;
            public bool CountedRestaurant; public bool CountedFactory;
            public List<LowItem> Low; public List<Product> NoRecipe;
        }

        public static DashboardData Dashboard(InventoryState s, string date)
        {
            var d = new DashboardData { Date = date };
            var sales = SalesDay(s, date);
            d.SalesTotal = sales.Total; d.SalesCount = sales.Count;
            foreach (var m in s.Movements.Where(x => x.Date == date))
            {
                var mat = Material(s, m.MaterialId);
                var price = mat != null ? mat.Price : 0;
                if (m.Kind == "sale") d.Consumption += Math.Abs(m.Qty) * price;
                if (m.Kind == "waste") d.WasteValue += Math.Abs(m.Qty) * price;
            }
            d.Consumption = Round(d.Consumption);
            d.WasteValue = Round(d.WasteValue);
            d.RestaurantValue = StoreValue(s, StoreKind.Restaurant);
            d.FactoryValue = StoreValue(s, StoreKind.Factory);
            var rc = CountOf(s, StoreKind.Restaurant, date);
            var fc = CountOf(s, StoreKind.Factory, date);
            d.CountedRestaurant = rc != null; d.CountedFactory = fc != null;
            if (rc != null) { d.Shortage = rc.Totals.Shortage; d.Surplus = rc.Totals.Surplus; }
            d.Low = LowStock(s);
            d.NoRecipe = ProductsWithoutRecipe(s);
            return d;
        }
    }

    public class CashierOrderItem
    {
        public long ProductId { get; set; }
        public string Name { get; set; }
        public double Qty { get; set; }
    }

    public class CashierOrder
    {
        public long Id { get; set; }
        public double Total { get; set; }
        public string CreatedAt { get; set; }
        public List<CashierOrderItem> Items { get; set; } = new List<CashierOrderItem>();
    }

    public class CashierReturn
    {
        public long Id { get; set; }
        public long OrderId { get; set; }
        public string Date { get; set; }
        public List<CashierOrderItem> Items { get; set; } = new List<CashierOrderItem>();
    }

    public class CashierData
    {
        public bool Ok;
        public string Error;
        public List<Product> Products = new List<Product>();
        public List<CashierOrder> Orders = new List<CashierOrder>();
        public List<CashierReturn> Returns = new List<CashierReturn>();
        public List<Suggestion> Suggestions = new List<Suggestion>();
    }
}
