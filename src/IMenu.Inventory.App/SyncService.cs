using System;
using System.Diagnostics;
using System.Windows;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>Owns the sync server for the life of the app and applies incoming days.</summary>
    public static class SyncService
    {
        private static readonly object Gate = new object();
        public static SyncServer Server { get; private set; }
        public static string Status { get; private set; } = "متوقف";

        /// <summary>Raised (on the UI thread) after a day is stored or seen again.</summary>
        public static event Action<ReceivedDay, bool> Received;

        public static void Start()
        {
            Stop();
            var s = AppState.State;
            if (!s.Settings.SyncEnabled) { Status = "متوقف من الإعدادات"; return; }
            Server = new SyncServer
            {
                DisplayName = string.IsNullOrWhiteSpace(s.Settings.SyncDisplayName) ? "LAB-PC" : s.Settings.SyncDisplayName,
                PairKey = s.Settings.SyncPairKey ?? "",
                ShiftKey = EnsureShiftKey(s),
                BtComPort = s.Settings.BtComPort ?? "",
                Log = m => Debug.WriteLine("[sync] " + m)
            };
            Server.Handler = Handle;
            Server.ShiftHandler = HandleShift;
            Server.Start();
            Status = string.IsNullOrEmpty(Server.LastError) ? "شغال على بورت " + SyncServer.Port : "خطأ: " + Server.LastError;
        }

        public static void Stop()
        {
            try { if (Server != null) Server.Stop(); } catch { }
            Server = null;
        }

        public static string EnsureShiftKey(IMenu.Inventory.Core.InventoryState s)
        {
            if (string.IsNullOrEmpty(s.Settings.ShiftKey)) { s.Settings.ShiftKey = NewKey(); AppState.Save(); }
            return s.Settings.ShiftKey;
        }

        public static string NewKey()
        {
            var bytes = new byte[8];
            using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider()) rng.GetBytes(bytes);
            const string alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
            var sb = new System.Text.StringBuilder();
            foreach (var b in bytes) sb.Append(alphabet[b % alphabet.Length]);
            return sb.ToString().Insert(4, "-");
        }

        private static SyncReply HandleShift(ShiftDay shift, string source)
        {
            SyncReply reply;
            lock (Gate)
            {
                reply = ShiftStore.Apply(AppState.State, shift, source);
                if (reply.Stored) AppState.Save();
            }
            return reply;
        }

        private static SyncReply Handle(SyncPayload payload, string source)
        {
            SyncReply reply;
            ReceivedDay stored = null;
            bool duplicate;
            lock (Gate)
            {
                reply = SyncStore.Apply(AppState.State, payload, source);
                duplicate = reply.Duplicate;
                if (reply.Stored || reply.Duplicate)
                {
                    AppState.State.Settings.LastPhoneReceiveAt = DateTime.Now;
                    AppState.State.Received.TryGetValue(payload.DayKey, out stored);
                    AppState.Save();
                }
            }
            if (stored != null)
            {
                var handler = Received;
                if (handler != null)
                    Application.Current.Dispatcher.BeginInvoke(new Action(() => handler(stored, duplicate)));
            }
            return reply;
        }

        /// <summary>Adds the Windows Firewall rules the phone needs (private networks only).</summary>
        public static string AddFirewallRules()
        {
            try
            {
                var exe = Process.GetCurrentProcess().MainModule.FileName;
                foreach (var proto in new[] { "TCP", "UDP" })
                {
                    var psi = new ProcessStartInfo("netsh",
                        "advfirewall firewall add rule name=\"I-Menu Inventory (" + proto + " 41235)\" dir=in action=allow protocol=" + proto +
                        " localport=41235 profile=private program=\"" + exe + "\"")
                    { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                    using (var p = Process.Start(psi)) { p.WaitForExit(8000); }
                }
                return "اتضافت قواعد الفايروول للشبكة الخاصة";
            }
            catch (Exception ex)
            {
                return "مش قادر يضيف القاعدة (لازم تشغل البرنامج كمسؤول مرة واحدة): " + ex.Message;
            }
        }
    }
}
