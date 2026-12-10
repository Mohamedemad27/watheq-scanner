using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WatheqScanner
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        /// <summary>
        /// WatheqScanner.exe                          the scanning window (modern; the classic one if WebView2 is missing)
        /// WatheqScanner.exe --classic                the classic window
        /// WatheqScanner.exe --selftest DIR           runs the whole flow on generated pages, writes DIR\selftest.log (exit code 0 = passed)
        /// WatheqScanner.exe --snapshot FILE.png      draws the classic window with sample pages into FILE.png
        /// WatheqScanner.exe --snapshot-web DIR       drives the modern window end to end and saves a picture of each step in DIR
        /// </summary>
        [STAThread]
        private static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length >= 2 && args[0] == "--selftest") return SelfTest.Run(args[1]);
            if (args.Length >= 2 && args[0] == "--snapshot") return SelfTest.Snapshot(args[1]);
            if (args.Length >= 2 && args[0] == "--snapshot-web") return WebSnapshot.Run(args[1]);
            bool classic = args.Contains("--classic");

            bool first;
            using (var single = new Mutex(true, "WatheqScanner-single-instance", out first))
            {
                if (!first)
                {
                    Msg.Warn(null, "البرنامج مفتوح بالفعل في نافذة أخرى.");
                    return 1;
                }
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => ReportError(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportError(e.ExceptionObject as Exception);
                AppSettings settings = AppSettings.Load();
                if (!classic && !WebForm.RuntimeAvailable(out _))
                {
                    Msg.Info(null,
                        "الواجهة الحديثة تحتاج مكوّن «Microsoft Edge WebView2»، وهو غير موجود على هذا الجهاز.\n\n" +
                        "سيعمل البرنامج الآن بالواجهة البسيطة، وكل شيء يُحفظ بنفس الطريقة.\n" +
                        "لتثبيت المكوّن (مجانًا من Microsoft): https://go.microsoft.com/fwlink/p/?LinkId=2124703");
                    classic = true;
                }
                if (classic) Application.Run(new MainForm(settings));
                else Application.Run(new WebForm(settings));
            }
            return 0;
        }

        private static void ReportError(Exception ex)
        {
            if (ex == null) return;
            try
            {
                File.AppendAllText(Path.Combine(AppSettings.AppFolder(), "errors.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine + Environment.NewLine,
                    new UTF8Encoding(true));
            }
            catch { }
            Msg.Error(null, "حدث خطأ غير متوقع: " + ex.Message + "\n\nسُجّل التفصيل في errors.log بجانب البرنامج. عملك المحفوظ لم يتأثر.");
        }
    }
}
