using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("BroserLite")]
[assembly: AssemblyDescription("BroserLite — Navegador GNOME Ultra-Leve com AdBlock Nativo")]
[assembly: AssemblyCompany("BroserLite Project")]
[assembly: AssemblyProduct("BroserLite")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace BroserLite
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length >= 2 && args[0] == "--export-icon")
            {
                IconGenerator.SaveIconFile(args[1]);
                return;
            }

            try { SetProcessDPIAware(); }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string initialUrl = (args != null && args.Length > 0 && !args[0].StartsWith("--"))
                ? args[0]
                : null;

            Application.Run(new MainForm(initialUrl));
        }
    }
}
