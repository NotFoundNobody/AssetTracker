using Core.Entities;
using UI.Localization;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using UI.Logging;

namespace UI
{
    internal static class Program
    {
        public static IServiceProvider? ServiceProvider { get; set; }
        public static User? UserData { get; set; }

        [STAThread]
        static void Main()
        {
            // Keep the app alive when something unexpected happens.
            Application.SetUnhandledExceptionMode(
                UnhandledExceptionMode.CatchException);

            Application.ThreadException += (_, e) =>
                HandleException(e.Exception, "UI thread");

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                    HandleException(ex, "AppDomain");
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                HandleException(e.Exception, "Background task");
                e.SetObserved();
            };

            // One running copy only: two copies on one
            // database can corrupt data and bypass checks.
            using var mutex = new Mutex(
                true, "AssetTracker.SingleInstance", out bool isFirst);

            if (!isFirst)
            {
                LocalizedMessageBox.Show(
                    "AssetTracker is already running.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new frmSplash());
        }

        public static void LogException(Exception exception, string source)
        {
            FileLoggerProvider.Write(
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} " +
                $"[Error] {source}: {exception}");
        }

        private static void HandleException(Exception exception, string source)
        {
            try
            {
                LogException(exception, source);

                LocalizedMessageBox.Show(
                    "Something went wrong, but the app will keep running.\n" +
                    "Details were written to the Logs folder.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch
            {
                // Nothing safe left to do here.
            }
        }
    }
}
