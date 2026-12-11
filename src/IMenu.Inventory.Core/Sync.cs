using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IMenu.Inventory.Core
{
    public class SyncRow
    {
        public int N { get; set; }
        public string Name { get; set; } = "";
        public string Section { get; set; } = "";
        public string Unit { get; set; } = "";
        public string Main { get; set; } = "";
        public string Sub { get; set; } = "";
        public double Per { get; set; } = 1;
        public double? Qty { get; set; }
        public double? Added { get; set; }
        public double? Waste { get; set; }
        public double? Prev { get; set; }
        public bool Pinned { get; set; }
        public bool Total { get; set; }
        public string Components { get; set; } = "[]";

        /// <summary>
        /// diff = (prev + added) - qty - waste, per the phone's own note. Positive here means the expected
        /// amount was more than was counted, which is a shortage - the phone's sign, kept as it sends it.
        /// </summary>
        public double? Diff
        {
            get
            {
                if (!Qty.HasValue) return null;
                return Math.Round((Prev ?? 0) + (Added ?? 0) - Qty.Value - (Waste ?? 0), 3);
            }
        }

        /// <summary>
        /// The same difference in the app's own sign: counted minus expected, so a negative number is a
        /// shortage and a positive one a surplus. This is what every الفرق in the app means (the count
        /// sheet computes actual - expected), so the panel draws this one, not the phone's inverted Diff.
        /// </summary>
        public double? Surplus
        {
            get
            {
                if (!Qty.HasValue) return null;
                return Math.Round(Qty.Value + (Waste ?? 0) - (Prev ?? 0) - (Added ?? 0), 3);
            }
        }
    }

    /// <summary>
    /// One row of the phone's stocktake as the phone recorded it: the opening it saw, what came in,
    /// what was wasted, what it sold, and what it counted. The program shows these only where it has
    /// nothing of its own for that material on that day.
    /// </summary>
    public class PhoneRow
    {
        public double Opening { get; set; }
        public double Added { get; set; }
        public double Waste { get; set; }
        public double Sold { get; set; }
        public double Counted { get; set; }
    }

    public class ReceivedDay
    {
        public string DayKey { get; set; } = "";
        public string Date { get; set; } = "";
        public string DateRaw { get; set; } = "";
        public string Shift { get; set; } = "";
        public string Notes { get; set; } = "";
        public string Device { get; set; } = "";
        public int Rev { get; set; }
        public string Hash { get; set; } = "";
        public long ReceivedAtMs { get; set; }
        public string Source { get; set; } = "";      // wifi | bluetooth
        public int RowsCount { get; set; }
        public int QtyRows { get; set; }
        public List<SyncRow> Rows { get; set; } = new List<SyncRow>();

        /// <summary>
        /// The counted number of every row, already matched to a material of this program (see
        /// PhoneAdopt). Filled when the day arrives; empty on days that came before it existed, which
        /// the sheet fills in the first time it opens that day.
        /// </summary>
        public Dictionary<string, double> Actuals { get; set; } = new Dictionary<string, double>();

        /// <summary>The whole row per material: opening, added, waste, sold and the counted number.</summary>
        public Dictionary<string, PhoneRow> PhoneRows { get; set; } = new Dictionary<string, PhoneRow>();

        public DateTime ReceivedAt => DateTimeOffset.FromUnixTimeMilliseconds(ReceivedAtMs).LocalDateTime;
    }

    /// <summary>The document the phone posts (section 4 of the protocol note).</summary>
    public class SyncPayload
    {
        public int Schema { get; set; }
        public string Type { get; set; } = "";
        public string App { get; set; } = "";
        public string Device { get; set; } = "";
        public string Date { get; set; } = "";
        public string DateRaw { get; set; } = "";
        public string Shift { get; set; } = "";
        public string DayKey { get; set; } = "";
        public string Notes { get; set; } = "";
        public List<string> Sections { get; set; } = new List<string>();
        public List<SyncRow> Rows { get; set; } = new List<SyncRow>();
        public int RowsCount { get; set; }
        public int QtyRows { get; set; }
        public long SentAt { get; set; }
        public string Hash { get; set; } = "";
        public int Rev { get; set; }

        private static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static SyncPayload Parse(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                var root = doc.RootElement;
                var p = new SyncPayload();
                p.Schema = Int(root, "schema");
                p.Type = Str(root, "type");
                p.App = Str(root, "app");
                p.Device = Str(root, "device");
                p.Date = Str(root, "date");
                p.DateRaw = Str(root, "date_raw");
                p.Shift = Str(root, "shift");
                p.DayKey = Str(root, "day_key");
                p.Notes = Str(root, "notes");
                p.Hash = Str(root, "hash");
                p.Rev = Int(root, "rev");
                p.SentAt = Long(root, "sent_at");

                JsonElement sections;
                if (root.TryGetProperty("sections", out sections) && sections.ValueKind == JsonValueKind.Array)
                    foreach (var s in sections.EnumerateArray())
                        if (s.ValueKind == JsonValueKind.String) p.Sections.Add(s.GetString());

                JsonElement counts;
                if (root.TryGetProperty("counts", out counts) && counts.ValueKind == JsonValueKind.Object)
                {
                    p.RowsCount = Int(counts, "rows");
                    p.QtyRows = Int(counts, "qty_rows");
                }

                JsonElement rows;
                if (root.TryGetProperty("rows", out rows) && rows.ValueKind == JsonValueKind.Array)
                {
                    foreach (var r in rows.EnumerateArray())
                    {
                        var row = new SyncRow
                        {
                            N = Int(r, "n"),
                            Name = Str(r, "name"),
                            Section = Str(r, "section"),
                            Unit = Str(r, "unit"),
                            Qty = Num(r, "qty_num"),
                            Added = Num(r, "added_num"),
                            Waste = Num(r, "waste_num"),
                            Prev = Num(r, "prev_num")
                        };
                        JsonElement uj;
                        if (r.TryGetProperty("unit_json", out uj) && uj.ValueKind == JsonValueKind.Object)
                        {
                            row.Main = Str(uj, "main");
                            row.Sub = Str(uj, "sub");
                            var per = Num(uj, "per");
                            row.Per = per.HasValue && per.Value > 0 ? per.Value : 1;
                        }
                        JsonElement v;
                        if (r.TryGetProperty("pinned", out v) && v.ValueKind == JsonValueKind.True) row.Pinned = true;
                        if (r.TryGetProperty("total", out v) && v.ValueKind == JsonValueKind.True) row.Total = true;
                        if (r.TryGetProperty("components", out v) && v.ValueKind == JsonValueKind.Array) row.Components = v.GetRawText();
                        p.Rows.Add(row);
                    }
                }
                if (p.RowsCount == 0) p.RowsCount = p.Rows.Count;
                if (string.IsNullOrEmpty(p.DayKey)) p.DayKey = p.Date + "|" + p.Shift;
                return p;
            }
        }

        private static string Str(JsonElement o, string name)
        {
            JsonElement v;
            if (!o.TryGetProperty(name, out v)) return "";
            if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? "";
            if (v.ValueKind == JsonValueKind.Number) return v.GetRawText();
            return "";
        }

        private static int Int(JsonElement o, string name)
        {
            var n = Num(o, name);
            return n.HasValue ? (int)n.Value : 0;
        }

        private static long Long(JsonElement o, string name)
        {
            JsonElement v;
            if (!o.TryGetProperty(name, out v)) return 0;
            long l;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out l)) return l;
            if (v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), out l)) return l;
            return 0;
        }

        private static double? Num(JsonElement o, string name)
        {
            JsonElement v;
            if (!o.TryGetProperty(name, out v)) return null;
            if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
            if (v.ValueKind == JsonValueKind.String)
            {
                double d;
                if (double.TryParse(v.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            }
            return null;
        }
    }

    public class SyncReply
    {
        private static readonly JsonSerializerOptions Utf8 = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public bool Ok { get; set; } = true;
        public string DayKey { get; set; } = "";
        public int Rev { get; set; }
        public bool Stored { get; set; }
        public bool Duplicate { get; set; }
        public long ReceivedAt { get; set; }
        public string Error { get; set; }
        public int Status { get; set; } = 200;
        public List<long> RejectedReturns { get; set; } = new List<long>();

        public string ToJson()
        {
            if (!Ok)
                return "{\"ok\":false,\"error\":" + JsonSerializer.Serialize(Error ?? "", Utf8) + "}";
            return "{\"ok\":true,\"day_key\":" + JsonSerializer.Serialize(DayKey, Utf8) +
                   ",\"rev\":" + Rev +
                   ",\"stored\":" + (Stored ? "true" : "false") +
                   ",\"duplicate\":" + (Duplicate ? "true" : "false") +
                   ",\"received_at\":" + ReceivedAt +
                   (RejectedReturns.Count > 0 ? ",\"rejected_returns\":[" + string.Join(",", RejectedReturns) + "]" : "") + "}";
        }
    }

    public static class SyncStore
    {
        /// <summary>
        /// The four-row dedupe rule of section 5: one document per day_key, replaced on a newer rev,
        /// never appended. Returns the reply the phone expects.
        /// </summary>
        public static SyncReply Apply(InventoryState s, SyncPayload p, string source)
        {
            var reply = new SyncReply { DayKey = p.DayKey, Rev = p.Rev };
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            reply.ReceivedAt = now;

            if (string.IsNullOrEmpty(p.DayKey))
            {
                reply.Ok = false; reply.Status = 400; reply.Error = "مفيش day_key";
                return reply;
            }

            ReceivedDay existing;
            if (!s.Received.TryGetValue(p.DayKey, out existing))
            {
                var fresh = ToStored(p, source, now);
                PhoneAdopt.Apply(s, fresh);          // every row becomes a material and a counted number
                s.Received[p.DayKey] = fresh;
                reply.Stored = true; reply.Duplicate = false;
                return reply;
            }

            if (string.Equals(existing.Hash, p.Hash, StringComparison.OrdinalIgnoreCase))
            {
                existing.ReceivedAtMs = now;   // only note that it landed again
                reply.Duplicate = true; reply.Rev = existing.Rev;
                return reply;
            }

            if (p.Rev > existing.Rev)
            {
                var fresh = ToStored(p, source, now);
                PhoneAdopt.Apply(s, fresh);          // a newer copy of the day: adopt it again
                s.Received[p.DayKey] = fresh;
                reply.Stored = true; reply.Duplicate = false;
                return reply;
            }

            reply.Duplicate = true; reply.Rev = existing.Rev;
            return reply;
        }

        private static ReceivedDay ToStored(SyncPayload p, string source, long now)
        {
            return new ReceivedDay
            {
                DayKey = p.DayKey, Date = p.Date, DateRaw = p.DateRaw, Shift = p.Shift,
                Notes = p.Notes, Device = p.Device, Rev = p.Rev, Hash = p.Hash,
                ReceivedAtMs = now, Source = source,
                RowsCount = p.RowsCount, QtyRows = p.QtyRows, Rows = p.Rows
            };
        }
    }
}
