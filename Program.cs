using System;
using System.IO;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                LogCrash("ThreadException", e.Exception);
                Environment.Exit(1);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                LogCrash("UnhandledException", e.ExceptionObject as Exception);
            };

            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
            if (args.Length > 0 && args[0].Trim().Length > 0) configPath = args[0];

            using (AimbotEngine engine = new AimbotEngine(configPath))
            {
                engine.Start();
                Application.Run(new MainForm(engine));
            }
        }

        private static void LogCrash(string source, Exception ex)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                string text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + source + "]" + Environment.NewLine
                    + (ex == null ? "(null)" : ex.ToString()) + Environment.NewLine + Environment.NewLine;
                File.AppendAllText(path, text);
            }
            catch { }
        }

        private static void EnableDpiAwareness()
        {
            try
            {
                if (NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch (EntryPointNotFoundException) { }
            try { NativeMethods.SetProcessDPIAware(); } catch { }
        }
    }
}
