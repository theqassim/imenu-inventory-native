using System;
using System.Windows;
using System.Windows.Threading;

namespace IMenu.Inventory.App
{
    public partial class App : Application
    {
        private DispatcherTimer _backup;

        /// <summary>One line for the banner: no stack, no newlines, short enough to read.</summary>
        private static string OneLine(Exception ex)
        {
            if (ex == null) return "";
            var m = (ex.Message ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (m.Length > 140) m = m.Substring(0, 140) + "…";
            return m;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            // A screen that throws used to end the whole program with no trace: he clicks and the window
            // is simply gone. Log it, keep the process alive, and say so in the red line under the title.
            DispatcherUnhandledException += (s1, e1) =>
            {
                CrashLog.Write("unhandled (screen)", e1.Exception);
                AppState.Error = "حصل خطأ في الشاشة، والبرنامج لسه شغال: " + OneLine(e1.Exception);
                e1.Handled = true;
                try
                {
                    var w = Application.Current.MainWindow as IMenu.Inventory.App.MainWindow;
                    // a failure on the welcome page must not leave him on it: go to the first real screen
                    if (w != null && w.Route == "intro") w.Navigate("dashboard");
                    else if (w != null) w.Refresh();
                }
                catch (Exception ex2) { CrashLog.Write("unhandled (redraw)", ex2); }
            };
            AppDomain.CurrentDomain.UnhandledException += (s2, e2) =>
                CrashLog.Write("unhandled (background thread)", e2.ExceptionObject as Exception);
            AppState.Init();
            Ui.Init();
            // the native SQLite driver has to sit beside the exe; say so in plain Arabic if it is not
            var interop = IMenu.Inventory.Core.CashierReader.InteropProblem();
            if (interop != null) AppState.Error = interop;
            SyncService.Start();
            Shortcut.EnsureOnDesktop();
            var win = new MainWindow();
            MainWindow = win;
            win.Show();

            _backup = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _backup.Tick += (s, a) => AppState.Backup();
            _backup.Start();
            Exit += (s2, e2) => SyncService.Stop();
        }
    }
}
