using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WatheqScanner
{
    /// <summary>
    /// Drives the modern window end to end, the way a person would, and saves a picture of each step:
    /// earlier clients on the first screen, start a client, choose the type, three scans dropped in the inbox,
    /// the page viewer, save, finish the client, and the scanner-linking wizard catching a test page.
    /// </summary>
    internal static class WebSnapshot
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public static int Run(string outDir)
        {
            outDir = Path.GetFullPath(outDir);
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);
            string data = Path.Combine(outDir, "data");
            Directory.CreateDirectory(data);
            var settings = AppSettings.Load(Path.Combine(data, "settings.ini"));
            settings.SetupDone = true;
            Directory.CreateDirectory(settings.InboxFolder);

            // two earlier clients, so the first screen offers «أكمل ملف موكل سابق»
            int seed = 0;
            foreach (var (name, docs) in new[] { ("محمود حسن إبراهيم", 2), ("شركة النيل للتجارة", 1) })
            {
                ClientSession s = ClientSession.Open(settings.ArchiveFolder, name);
                for (int k = 0; k < docs; k++)
                {
                    string page = SelfTest.MakePage(Path.Combine(data, "seed" + seed++ + ".png"), "مستند", 1, false, true);
                    s.SaveDocument(new List<PageItem> { new PageItem { ImagePath = page } }, k == 0 ? "توكيل" : "حكم", "", null, settings);
                }
            }

            var form = new WebForm(settings);
            form.WindowState = FormWindowState.Normal;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(20, 20);
            form.Size = new Size(1366, 800);
            int code = 1;
            var log = new List<string>();
            form.Shown += async (s, e) =>
            {
                try { code = await Drive(form, settings, outDir, log); }
                catch (Exception ex) { log.Add("FAIL  exception: " + ex); code = 1; }
                File.WriteAllLines(Path.Combine(outDir, "web-snapshot.log"), log, new UTF8Encoding(false));
                Application.Exit();
            };
            Application.Run(form);
            return code;
        }

        private static async Task<int> Drive(WebForm f, AppSettings st, string outDir, List<string> log)
        {
            await f.PageLoaded;
            await Task.Delay(1500); // fonts and the first state
            int failures = 0;
            void Check(string name, bool ok)
            {
                if (!ok) failures++;
                log.Add((ok ? "PASS  " : "FAIL  ") + name);
            }
            async Task<string> Js(string script)
            {
                string raw = await f.Eval(script);
                try { return Convert.ToString(Json.DeserializeObject(raw)) ?? ""; }
                catch { return raw ?? ""; }
            }
            async Task Shot(string name)
            {
                await Task.Delay(600);
                await f.CapturePage(Path.Combine(outDir, name));
            }
            async Task WaitFor(Func<bool> condition, int ms)
            {
                DateTime end = DateTime.Now.AddMilliseconds(ms);
                while (!condition() && DateTime.Now < end) await Task.Delay(150);
            }

            await Shot("1-client.png");
            Check("first screen offers the 2 earlier clients", await Js("document.querySelectorAll('.recent').length") == "2");

            await Js("startClient('أحمد محمد علي')");
            await WaitFor(() => f.Engine.Session != null, 5000);
            Check("client started from the page", f.Engine.Session?.ClientName == "أحمد محمد علي");
            await Shot("2-type.png");
            Check("type tiles shown", int.TryParse(await Js("document.querySelectorAll('.tile').length"), out int tiles) && tiles >= 10);

            await Js("pickType('صحيفة دعوى')");
            // three pages arrive the way the scanner software delivers them: files dropped in the inbox, out of order
            string staging = Path.Combine(outDir, "staging");
            Directory.CreateDirectory(staging);
            foreach (int n in new[] { 2, 1, 3 })
            {
                string p = SelfTest.MakePage(Path.Combine(staging, "Scan " + n + ".png"), "صحيفة دعوى", n, false, true);
                File.Move(p, Path.Combine(st.InboxFolder, Path.GetFileName(p)));
            }
            await WaitFor(() => f.Engine.Pages.Count == 3, 8000);
            Check("3 pages picked up from the inbox", f.Engine.Pages.Count == 3);
            Check("pages in name order", string.Join("|", f.Engine.Pages.Select(p => Path.GetFileName(p.Item.ImagePath))) == "Scan 1.png|Scan 2.png|Scan 3.png");
            await Task.Delay(800);
            Check("3 page cards on screen", await Js("document.querySelectorAll('.page:not(.waiting)').length") == "3");
            await Shot("3-scan.png");

            await Js("viewPage(" + f.Engine.Pages[1].Id + ")");
            await Task.Delay(1200);
            Check("page viewer shows page 2 of 3", (await Js("document.querySelector('.viewer-title') && document.querySelector('.viewer-title').textContent")) == "صفحة 2 من 3");
            await Shot("4-viewer.png");
            await Js("closeAllDialogs()");

            await Js("saveDocument()");
            await WaitFor(() => f.Engine.Session != null && f.Engine.Session.Saved.Count == 1, 15000);
            SavedDocument doc = f.Engine.Session?.Saved.FirstOrDefault();
            Check("document saved as «01 - صحيفة دعوى.pdf»", doc != null && File.Exists(doc.FullPath) && Path.GetFileName(doc.FullPath) == "01 - صحيفة دعوى.pdf");
            Check("PDF has 3 pages", doc != null && doc.Pages == 3);
            await Task.Delay(800);
            Check("«تم حفظ المستند» dialog shown", (await Js("document.querySelector('#modal-root .modal h2') && document.querySelector('#modal-root .modal h2').textContent")) == "تم حفظ المستند");
            await Shot("5-saved.png");

            await Js("document.querySelectorAll('#modal-root .choice')[1].click()"); // «انتهيت من هذا الموكل»
            await WaitFor(() => f.Engine.Session == null, 5000);
            Check("client finished from the dialog", f.Engine.Session == null);
            await Shot("6-finished.png");
            await Js("closeAllDialogs()");

            await Js("openSetup()");
            await Task.Delay(900);
            await Shot("7-setup.png");
            string test = SelfTest.MakePage(Path.Combine(staging, "test.png"), "تجربة", 1, false, true);
            File.Move(test, Path.Combine(st.InboxFolder, "test.png"));
            for (int k = 0; k < 25 && await Js("U.setupOk") != "True"; k++) await Task.Delay(400);
            Check("scanner-linking wizard caught the test page", await Js("U.setupOk") == "True");
            Check("test page set aside, not kept anywhere as a page",
                !File.Exists(Path.Combine(st.InboxFolder, "test.png")) &&
                File.Exists(Path.Combine(st.InboxFolder, ScanEngine.ExcludedFolderName, ScanEngine.SetupTestFolderName, "test.png")));
            await Shot("8-setup-ok.png");

            log.Add(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return failures == 0 ? 0 : 1;
        }
    }
}
