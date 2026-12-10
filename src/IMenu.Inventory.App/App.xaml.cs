using System;
using System.Windows;
using System.Windows.Threading;

namespace IMenu.Inventory.App
{
    public partial class App : Application
    {
        private DispatcherTimer _backup;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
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
