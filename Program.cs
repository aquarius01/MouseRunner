using System;
using System.Threading;
using System.Windows.Forms;

namespace MouseRunner
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // Tryb pomocniczy: zapis ikony aplikacji do pliku .ico (używany przy budowaniu).
            if (args.Length == 2 && args[0] == "--export-icon")
            {
                IconFactory.ExportIco(args[1]);
                return 0;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "MouseRunner_SingleInstance_7F3A", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("MouseRunner już działa – znajdziesz go w zasobniku systemowym.",
                        "MouseRunner", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
            return 0;
        }
    }
}
