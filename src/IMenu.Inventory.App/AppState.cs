using System;
using System.IO;
using System.Text.Json;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>Loads and saves the app's own data file. The cashier DB is never touched.</summary>
    public static class AppState
    {
        public static InventoryState State { get; private set; }
        public static string DataDir { get; private set; }
        public static string DataFile { get; private set; }
        /// <summary>One-line result of the last action, shown inline under the page title (no popups).</summary>
        public static string Flash { get; set; }
        /// <summary>Failure text that stays on screen until the user dismisses it.</summary>
        public static string Error { get; set; }

        private static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = null
        };

        public static void Init()
        {
            DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "IMenuInventory");
            Directory.CreateDirectory(DataDir);
            DataFile = Path.Combine(DataDir, "inventory-data.json");
            State = Load();
            try
            {
                if (string.IsNullOrWhiteSpace(State.Settings.CashierDbPath) && File.Exists(IMenu.Inventory.Core.CashierReader.DefaultDbPath()))
                    State.Settings.CashierDbPath = IMenu.Inventory.Core.CashierReader.DefaultDbPath();
            }
            catch { }
        }

        public static InventoryState Load()
        {
            try
            {
                if (File.Exists(DataFile))
                {
                    var json = File.ReadAllText(DataFile);
                    var s = JsonSerializer.Deserialize<InventoryState>(json, Opts);
                    if (s != null)
                    {
                        if (s.Units == null || s.Units.Count == 0) s.Units = InventoryState.DefaultUnits();
                        InvMath.MigrateCounts(s);
                        return s;
                    }
                }
                // fall back to the newest backup
                var dir = Path.Combine(DataDir, "backups");
                if (Directory.Exists(dir))
                {
                    var files = Directory.GetFiles(dir, "inventory-*.json");
                    Array.Sort(files);
                    for (int i = files.Length - 1; i >= 0; i--)
                    {
                        try
                        {
                            var s = JsonSerializer.Deserialize<InventoryState>(File.ReadAllText(files[i]), Opts);
                            if (s != null) { InvMath.MigrateCounts(s); return s; }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return InventoryState.CreateEmpty();
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var tmp = DataFile + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(State, Opts));
                if (File.Exists(DataFile)) File.Delete(DataFile);
                File.Move(tmp, DataFile);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("save failed: " + ex.Message);
            }
        }

        public static void Backup()
        {
            try
            {
                if (!File.Exists(DataFile)) return;
                var dir = Path.Combine(DataDir, "backups");
                Directory.CreateDirectory(dir);
                var name = "inventory-" + DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss") + ".json";
                File.Copy(DataFile, Path.Combine(dir, name), true);
                var files = Directory.GetFiles(dir, "inventory-*.json");
                Array.Sort(files);
                for (int i = 0; i < files.Length - 5; i++)
                {
                    try { File.Delete(files[i]); } catch { }
                }
            }
            catch { }
        }

        public static void ResetToDemo()
        {
            State = DemoData.Build();
            Save();
        }

        public static void Wipe()
        {
            State = InventoryState.CreateEmpty();
            Save();
        }

        /// <summary>
        /// Writes a full copy to backups\before-reset-*.json first (that name is never rotated and never
        /// auto-restored), then starts from an empty state that keeps the settings and the units only.
        /// Throws if the backup could not be written, so nothing is cleared on a failed backup.
        /// </summary>
        public static string WipeWithBackup()
        {
            var dir = Path.Combine(DataDir, "backups");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "before-reset-" + DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss") + ".json");
            File.WriteAllText(path, JsonSerializer.Serialize(State, Opts));

            var fresh = InventoryState.CreateEmpty();
            fresh.Settings = State.Settings;
            if (State.Units != null && State.Units.Count > 0) fresh.Units = State.Units;
            fresh.Sync = new SyncState();
            State = fresh;
            Save();
            return path;
        }
    }
}
