using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace WatheqScanner
{
    /// <summary>
    /// The modern window: the interface in ui\ (HTML, embedded in the .exe) drawn by WebView2, the Edge engine built into
    /// Windows. The page sends commands ({cmd, id, args}); this form answers ({type:'reply'}) and pushes the state
    /// ({type:'state'}) whenever something changes.
    /// </summary>
    internal sealed class WebForm : Form
    {
        public const string Origin = "https://scanner.invalid/";

        private readonly ScanEngine engine;
        private readonly AppSettings settings;
        private readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        private readonly Timer pollTimer = new Timer { Interval = 1000 };
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly Dictionary<string, byte[]> resources = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private bool ready, saving, forceClose;
        private TaskCompletionSource<bool> pageLoaded = new TaskCompletionSource<bool>();

        public ScanEngine Engine => engine;
        public Task PageLoaded => pageLoaded.Task;

        /// <summary>WebView2 is part of Windows 11 and of Windows 10 kept up to date; without it the classic window is used.</summary>
        public static bool RuntimeAvailable(out string version)
        {
            version = null;
            try
            {
                version = CoreWebView2Environment.GetAvailableBrowserVersionString();
                return !string.IsNullOrEmpty(version);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public WebForm(AppSettings settings)
        {
            this.settings = settings;
            engine = new ScanEngine(settings);
            Text = Ui.AppTitle;
            // no RightToLeftLayout here: mirroring the window would mirror the web view too; the page does its own RTL
            Size = new Size(1366, 820);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(244, 246, 249);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Controls.Add(web);

            LoadResources();
            engine.Changed += PushState;
            engine.PagesArrived += n => Post(new Dictionary<string, object> { ["type"] = "pageArrived", ["count"] = n });
            engine.SetupImageArrived += () => Post(new Dictionary<string, object> { ["type"] = "setupImage" });
            pollTimer.Tick += (s, e) => { if (ready && !saving) engine.Poll(); };
            Load += async (s, e) => await InitWebView();
        }

        private void LoadResources()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            foreach (string name in asm.GetManifestResourceNames())
            {
                string key = name.Replace('\\', '/');
                if (!key.StartsWith("ui/", StringComparison.OrdinalIgnoreCase)) continue;
                using (Stream s = asm.GetManifestResourceStream(name))
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    resources[key.Substring(3)] = ms.ToArray();
                }
            }
        }

        private async Task InitWebView()
        {
            try
            {
                // the web view's cache belongs to this computer, not to the program's folder (which gets copied around)
                string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WatheqScanner", "WebView2");
                Directory.CreateDirectory(dataDir);
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, dataDir);
                await web.EnsureCoreWebView2Async(env);
                CoreWebView2 core = web.CoreWebView2;

                CoreWebView2Settings s = core.Settings;
                s.AreDefaultContextMenusEnabled = false;
                s.AreDevToolsEnabled = Environment.GetEnvironmentVariable("WATHEQ_SCANNER_DEVTOOLS") == "1";
                s.AreBrowserAcceleratorKeysEnabled = false; // F5 scans, it does not reload the page
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
                s.IsPasswordAutosaveEnabled = false;
                s.IsGeneralAutofillEnabled = false;

                core.AddWebResourceRequestedFilter(Origin + "*", CoreWebView2WebResourceContext.All);
                core.WebResourceRequested += (o, e) => ServeResource(env, e);
                core.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(Origin, StringComparison.OrdinalIgnoreCase)) e.Cancel = true; };
                core.NewWindowRequested += (o, e) => e.Handled = true;
                core.NavigationCompleted += (o, e) => { ready = true; pageLoaded.TrySetResult(e.IsSuccess); };
                core.WebMessageReceived += OnWebMessage;
                core.Navigate(Origin + "index.html");
                pollTimer.Start();
            }
            catch (Exception ex)
            {
                pageLoaded.TrySetException(ex);
                Msg.Error(this, "تعذّر تشغيل الواجهة: " + ex.Message);
            }
        }

        private void ServeResource(CoreWebView2Environment env, CoreWebView2WebResourceRequestedEventArgs e)
        {
            string path = Uri.UnescapeDataString(new Uri(e.Request.Uri).AbsolutePath.TrimStart('/'));
            if (path.Length == 0) path = "index.html";
            if (resources.TryGetValue(path, out byte[] bytes))
                e.Response = env.CreateWebResourceResponse(new MemoryStream(bytes), 200, "OK",
                    "Content-Type: " + MimeType(path) + "\r\nCache-Control: no-store");
            else
                e.Response = env.CreateWebResourceResponse(null, 404, "Not Found", "");
        }

        private static string MimeType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".html": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js": return "text/javascript; charset=utf-8";
                case ".png": return "image/png";
                case ".woff2": return "font/woff2";
                default: return "application/octet-stream";
            }
        }

        // ------------------------------------------------------------------ messages

        private void Post(Dictionary<string, object> message)
        {
            // not gated on NavigationCompleted: the page asks for its state while it is still loading
            if (web.CoreWebView2 == null) return;
            web.CoreWebView2.PostWebMessageAsJson(json.Serialize(message));
        }

        private void PushState() => Post(new Dictionary<string, object> { ["type"] = "state", ["state"] = engine.State() });

        private void Reply(object id, object data) =>
            Post(new Dictionary<string, object> { ["type"] = "reply", ["id"] = id, ["ok"] = true, ["data"] = data });

        private void ReplyError(object id, string error) =>
            Post(new Dictionary<string, object> { ["type"] = "reply", ["id"] = id, ["ok"] = false, ["error"] = error });

        private async void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            Dictionary<string, object> msg;
            try { msg = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson); }
            catch { return; }
            object id = msg.TryGetValue("id", out object i) ? i : null;
            string cmd = msg.TryGetValue("cmd", out object c) ? c as string : null;
            var args = msg.TryGetValue("args", out object a) && a is Dictionary<string, object> d ? d : new Dictionary<string, object>();
            try
            {
                object result = await HandleCommand(cmd, args);
                Reply(id, result);
            }
            catch (Exception ex)
            {
                ReplyError(id, ex is InvalidOperationException || ex is ScannerException ? ex.Message : "حدث خطأ: " + ex.Message);
                if (!(ex is InvalidOperationException || ex is ScannerException)) LogError(ex);
            }
        }

        private async Task<object> HandleCommand(string cmd, Dictionary<string, object> args)
        {
            if (saving && cmd != "getState" && cmd != "preview")
                throw new InvalidOperationException("انتظر لحظة: جارٍ حفظ المستند.");

            switch (cmd)
            {
                case "getState":
                    PushState();
                    return null;

                case "startClient":
                    return engine.StartClient(Str(args, "name"), Bool(args, "force"));

                case "adoptPending":
                    engine.AdoptPending(Bool(args, "accept"));
                    return null;

                case "saveDocument":
                {
                    string type = Str(args, "type"), caseText = Str(args, "case"), date = Str(args, "date");
                    DateTime? docDate = DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dd)
                        ? dd : (DateTime?)null;
                    saving = true;
                    engine.Busy = true;
                    SavedDocument doc;
                    try
                    {
                        doc = await Task.Run(() => engine.Save(type, caseText, docDate));
                    }
                    finally
                    {
                        saving = false;
                        engine.Busy = false;
                    }
                    engine.AfterSave();
                    if (doc.Warnings.Count > 0)
                        Post(new Dictionary<string, object> { ["type"] = "toast", ["kind"] = "warn", ["text"] = "حُفظ المستند، لكن بقيت بعض الصور الأصلية في مجلد الوارد." });
                    return new Dictionary<string, object>
                    {
                        ["pages"] = doc.Pages, ["file"] = Path.GetFileName(doc.FullPath), ["number"] = doc.Number,
                        ["sizeMB"] = (int)Math.Ceiling(new FileInfo(doc.FullPath).Length / (1024.0 * 1024.0)),
                    };
                }

                case "discardDocument":
                    engine.Discard();
                    return null;

                case "finishClient":
                    return engine.FinishClient();

                case "rotatePage":
                    engine.Rotate(Int(args, "id"));
                    return null;

                case "movePage":
                    engine.Move(Int(args, "id"), Int(args, "delta"));
                    return null;

                case "removePage":
                    engine.Remove(Int(args, "id"));
                    return null;

                case "preview":
                    return engine.Preview(Int(args, "id"));

                case "scan":
                {
                    int count;
                    engine.Busy = true;
                    try { count = WiaScanner.Scan(settings.InboxFolder, settings); }
                    finally { engine.Busy = false; }
                    settings.Save();
                    if (count > 0 && !engine.SetupMode && engine.Session != null)
                    {
                        int added = engine.AddPages(engine.ReadyInboxFiles(ignoreStability: true));
                        if (added > 0) PushState();
                    }
                    return new Dictionary<string, object> { ["count"] = count };
                }

                case "addFiles":
                    return AddFiles();

                case "openDocument":
                {
                    int number = Int(args, "number");
                    SavedDocument doc = engine.Session?.Saved.FirstOrDefault(x => x.Number == number);
                    if (doc == null) throw new InvalidOperationException("المستند غير موجود.");
                    OpenWithShell(doc.FullPath);
                    return null;
                }

                case "openFolder":
                {
                    string which = Str(args, "which");
                    string path = which == "archive" ? settings.ArchiveFolder
                        : which == "client" && engine.Session != null ? engine.Session.Folder
                        : settings.InboxFolder;
                    Directory.CreateDirectory(path);
                    Process.Start("explorer.exe", "\"" + path + "\"");
                    return null;
                }

                case "openPath":
                {
                    string path = Str(args, "path");
                    if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
                    return null;
                }

                case "copyText":
                    Clipboard.SetText(Str(args, "text"));
                    return null;

                case "browseFolder":
                    using (var dlg = new FolderBrowserDialog { SelectedPath = Str(args, "current"), ShowNewFolderButton = true })
                        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.SelectedPath : null;

                case "saveSettings":
                    SaveSettings(args);
                    PushState();
                    return null;

                case "setupMode":
                    engine.SetSetupMode(Bool(args, "on"));
                    return null;

                case "setupDone":
                    settings.SetupDone = true;
                    settings.Save();
                    PushState();
                    return null;

                case "closeApp":
                    forceClose = Bool(args, "force");
                    BeginInvoke(new Action(Close));
                    return null;

                default:
                    throw new InvalidOperationException("أمر غير معروف: " + cmd);
            }
        }

        private object AddFiles()
        {
            if (engine.Session == null) throw new InvalidOperationException("ابدأ موكلًا أولًا.");
            using (var d = new OpenFileDialog
            {
                Title = "اختر صور الصفحات",
                Filter = "صور (*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp)|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp",
                Multiselect = true,
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return new Dictionary<string, object> { ["count"] = 0 };
                // copied into the inbox in name order (the originals stay where they are)
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                List<string> chosen = d.FileNames.OrderBy(f => Path.GetFileName(f), NaturalComparer.Instance).ToList();
                var copies = new List<string>();
                Directory.CreateDirectory(settings.InboxFolder);
                for (int k = 0; k < chosen.Count; k++)
                {
                    string dest = Path.Combine(settings.InboxFolder,
                        "file_" + stamp + "_" + (k + 1).ToString("000", CultureInfo.InvariantCulture) + "_" + Path.GetFileName(chosen[k]));
                    File.Copy(chosen[k], dest, false);
                    copies.Add(dest);
                }
                int added = engine.AddPages(copies);
                PushState();
                return new Dictionary<string, object> { ["count"] = added };
            }
        }

        private void SaveSettings(Dictionary<string, object> a)
        {
            string archive = Str(a, "archive").Trim(), inbox = Str(a, "inbox").Trim();
            if (archive.Length == 0 || inbox.Length == 0) throw new InvalidOperationException("اختر مجلد الأرشيف ومجلد الوارد.");
            string fa = Path.GetFullPath(archive).TrimEnd('\\') + "\\", fi = Path.GetFullPath(inbox).TrimEnd('\\') + "\\";
            if (fa.StartsWith(fi, StringComparison.OrdinalIgnoreCase) || fi.StartsWith(fa, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("يجب أن يكون مجلد الوارد منفصلًا عن مجلد الأرشيف (لا أحدهما داخل الآخر).");
            if (engine.Session != null && !string.Equals(archive, settings.ArchiveFolder, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("أنهِ الموكل الحالي قبل تغيير مجلد الأرشيف.");
            var types = (a.TryGetValue("types", out object t) && t is IEnumerable list && !(t is string)
                    ? list.Cast<object>().Select(x => ClientSession.NormalizeName(Convert.ToString(x, CultureInfo.InvariantCulture))).Where(x => x.Length > 0).Distinct().ToList()
                    : new List<string>());
            Directory.CreateDirectory(archive);
            Directory.CreateDirectory(inbox);
            settings.ArchiveFolder = archive;
            settings.InboxFolder = inbox;
            settings.JpegQuality = Math.Max(50, Math.Min(95, Int(a, "jpegQuality", settings.JpegQuality)));
            settings.ScanDpi = Math.Max(100, Math.Min(600, Int(a, "scanDpi", settings.ScanDpi)));
            settings.Grayscale = Bool(a, "grayscale");
            settings.KeepOriginals = Bool(a, "keepOriginals");
            if (types.Count > 0) settings.DocumentTypes = types;
            settings.Save();
        }

        // ------------------------------------------------------------------ helpers

        private static string Str(Dictionary<string, object> a, string key) =>
            a.TryGetValue(key, out object v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : "";

        private static bool Bool(Dictionary<string, object> a, string key) => a.TryGetValue(key, out object v) && v is bool b && b;

        private static int Int(Dictionary<string, object> a, string key, int fallback = 0) =>
            a.TryGetValue(key, out object v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

        private void OpenWithShell(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { throw new InvalidOperationException("تعذّر فتح الملف: " + ex.Message); }
        }

        private static void LogError(Exception ex)
        {
            try
            {
                File.AppendAllText(Path.Combine(AppSettings.AppFolder(), "errors.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + ex + Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }

        public Task<string> Eval(string script) => web.CoreWebView2.ExecuteScriptAsync(script);

        public async Task CapturePage(string pngPath)
        {
            using (var fs = new FileStream(pngPath, FileMode.Create, FileAccess.Write))
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // unsaved pages: the page asks what to do, in Arabic (it calls closeApp with force afterwards)
            if (!forceClose && ready && engine.Pages.Count > 0 && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Post(new Dictionary<string, object> { ["type"] = "confirmClose" });
                return;
            }
            pollTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
