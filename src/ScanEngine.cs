using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;

namespace WatheqScanner
{
    /// <summary>A page of the current document, with its thumbnail ready for the page (data: URL).</summary>
    internal sealed class EnginePage
    {
        public int Id;
        public PageItem Item;
        public string Thumb;
    }

    /// <summary>
    /// Everything the modern window does, without the window: the client, the pages of the current document, the inbox
    /// folder, saving and the scanner-linking test. The window only shows <see cref="State"/> and calls these methods.
    /// </summary>
    internal sealed class ScanEngine
    {
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp" };
        public const string ExcludedFolderName = "_مستبعد";
        public const string SetupTestFolderName = "_تجربة";

        public readonly AppSettings Settings;
        public ClientSession Session;
        public readonly List<EnginePage> Pages = new List<EnginePage>();
        public bool Busy;
        public bool SetupMode { get; private set; }
        public int WaitingCount { get; private set; }

        public event Action Changed;
        public event Action<int> PagesArrived;
        public event Action SetupImageArrived;

        private readonly Dictionary<string, long> seenSizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> setupBaseline = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private List<Dictionary<string, object>> recentCache;
        private int nextId = 1;

        public ScanEngine(AppSettings settings)
        {
            Settings = settings;
        }

        // ------------------------------------------------------------------ state for the window

        public Dictionary<string, object> State()
        {
            Dictionary<string, object> client = null;
            if (Session != null)
            {
                client = new Dictionary<string, object>
                {
                    ["name"] = Session.ClientName,
                    ["folder"] = Session.Folder,
                    ["totalPages"] = Session.TotalPages,
                    ["docs"] = Session.Saved.Select(d => new Dictionary<string, object>
                    {
                        ["number"] = d.Number, ["type"] = d.Type, ["case"] = d.Case ?? "", ["pages"] = d.Pages, ["file"] = d.RelativePath,
                    }).ToList(),
                    ["cases"] = Session.Saved.Select(d => d.Case).Where(c => !string.IsNullOrEmpty(c)).Distinct().ToList(),
                };
            }
            return new Dictionary<string, object>
            {
                ["settings"] = new Dictionary<string, object>
                {
                    ["archive"] = Settings.ArchiveFolder,
                    ["inbox"] = Settings.InboxFolder,
                    ["jpegQuality"] = Settings.JpegQuality,
                    ["scanDpi"] = Settings.ScanDpi,
                    ["grayscale"] = Settings.Grayscale,
                    ["keepOriginals"] = Settings.KeepOriginals,
                    ["setupDone"] = Settings.SetupDone,
                    ["types"] = Settings.DocumentTypes,
                },
                ["client"] = client,
                ["pages"] = Pages.Select(p => new Dictionary<string, object> { ["id"] = p.Id, ["thumb"] = p.Thumb, ["rotation"] = p.Item.Rotation }).ToList(),
                ["waitingInbox"] = Session == null ? WaitingCount : 0,
                ["recent"] = Recent(),
            };
        }

        /// <summary>Clients already in the archive, latest first (to continue a file with one click).</summary>
        private List<Dictionary<string, object>> Recent()
        {
            if (recentCache != null) return recentCache;
            var list = new List<Dictionary<string, object>>();
            try
            {
                if (Directory.Exists(Settings.ArchiveFolder))
                {
                    foreach (string dir in Directory.GetDirectories(Settings.ArchiveFolder))
                    {
                        string name = Path.GetFileName(dir);
                        if (name.StartsWith("_")) continue;
                        string manifest = Path.Combine(dir, ClientSession.ManifestName);
                        int docs = File.Exists(manifest) ? Math.Max(0, File.ReadAllLines(manifest).Count(l => l.Trim().Length > 0) - 1) : 0;
                        DateTime modified = File.Exists(manifest) ? File.GetLastWriteTime(manifest) : Directory.GetLastWriteTime(dir);
                        list.Add(new Dictionary<string, object>
                        {
                            ["name"] = name, ["docs"] = docs, ["modified"] = modified.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), ["_t"] = modified.Ticks,
                        });
                    }
                }
            }
            catch { /* an unreadable archive just shows no recent clients */ }
            recentCache = list.OrderByDescending(d => (long)d["_t"]).Take(8).ToList();
            foreach (var d in recentCache) d.Remove("_t");
            return recentCache;
        }

        private void Notify() => Changed?.Invoke();

        // ------------------------------------------------------------------ client

        /// <summary>Starts (or continues) a client. With an existing folder and no <paramref name="force"/>, only asks.</summary>
        public Dictionary<string, object> StartClient(string name, bool force)
        {
            name = ClientSession.NormalizeName(name);
            if (name.Length == 0) throw new InvalidOperationException("اكتب اسم الموكل أولًا.");
            if (Session != null) throw new InvalidOperationException("أنهِ الموكل الحالي أولًا.");
            Directory.CreateDirectory(Settings.ArchiveFolder);
            int existing = ClientSession.ExistingDocumentCount(Settings.ArchiveFolder, name);
            if (existing >= 0 && !force)
                return new Dictionary<string, object> { ["exists"] = true, ["docs"] = existing };

            Session = ClientSession.Open(Settings.ArchiveFolder, name);
            recentCache = null;
            int pending = ReadyInboxFiles(ignoreStability: true).Count;
            Notify();
            return new Dictionary<string, object> { ["exists"] = false, ["name"] = Session.ClientName, ["pending"] = pending };
        }

        /// <summary>Images that reached the inbox before the client was started: theirs, or set aside.</summary>
        public void AdoptPending(bool accept)
        {
            List<string> files = ReadyInboxFiles(ignoreStability: true);
            if (accept && Session != null) AddPages(files);
            else foreach (string f in files) MoveAside(f, ExcludedFolderName);
            Notify();
        }

        public Dictionary<string, object> FinishClient()
        {
            if (Session == null) throw new InvalidOperationException("لا يوجد موكل مفتوح.");
            if (Pages.Count > 0) throw new InvalidOperationException("احفظ المستند الحالي أو ألغِه أولًا.");
            var summary = new Dictionary<string, object>
            {
                ["name"] = Session.ClientName, ["docs"] = Session.Saved.Count, ["pages"] = Session.TotalPages, ["folder"] = Session.Folder,
            };
            Session = null;
            recentCache = null;
            Notify();
            return summary;
        }

        // ------------------------------------------------------------------ inbox

        private static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        /// <summary>Images in the inbox that the scanner finished writing and that are not pages yet, in name order.</summary>
        public List<string> ReadyInboxFiles(bool ignoreStability)
        {
            var ready = new List<string>();
            try { Directory.CreateDirectory(Settings.InboxFolder); }
            catch { return ready; }

            var inDocument = new HashSet<string>(Pages.Select(p => p.Item.ImagePath), StringComparer.OrdinalIgnoreCase);
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in Directory.GetFiles(Settings.InboxFolder))
            {
                if (!IsImage(f) || inDocument.Contains(f) || ignored.Contains(f)) continue;
                present.Add(f);
                long size;
                DateTime written;
                try
                {
                    var fi = new FileInfo(f);
                    size = fi.Length;
                    written = fi.LastWriteTimeUtc;
                }
                catch { continue; }
                bool steady = (seenSizes.TryGetValue(f, out long before) && before == size) || (DateTime.UtcNow - written).TotalSeconds > 2;
                seenSizes[f] = size;
                if (size > 0 && (ignoreStability || steady) && CanOpenExclusively(f)) ready.Add(f);
            }
            foreach (string gone in seenSizes.Keys.Where(k => !present.Contains(k)).ToList()) seenSizes.Remove(gone);
            ready.Sort((a, b) => NaturalComparer.Instance.Compare(Path.GetFileName(a), Path.GetFileName(b)));
            return ready;
        }

        private static bool CanOpenExclusively(string path)
        {
            try
            {
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) return true;
            }
            catch { return false; }
        }

        /// <summary>Called every second by the window: new scans become pages (or answer the scanner-linking test).</summary>
        public void Poll()
        {
            if (Busy) return;
            Busy = true;
            try
            {
                List<string> ready = ReadyInboxFiles(ignoreStability: false);
                if (SetupMode)
                {
                    var fresh = ready.Where(f => !setupBaseline.Contains(f)).ToList();
                    if (fresh.Count == 0) return;
                    foreach (string f in fresh) MoveAside(f, Path.Combine(ExcludedFolderName, SetupTestFolderName));
                    SetupImageArrived?.Invoke();
                    return;
                }
                if (Session == null)
                {
                    if (ready.Count != WaitingCount)
                    {
                        WaitingCount = ready.Count;
                        Notify();
                    }
                    return;
                }
                if (ready.Count == 0) return;
                int added = AddPages(ready);
                if (added > 0)
                {
                    Notify();
                    PagesArrived?.Invoke(added);
                }
            }
            finally
            {
                Busy = false;
            }
        }

        public int AddPages(IEnumerable<string> files)
        {
            int added = 0;
            foreach (string f in files)
            {
                int frames;
                try { frames = PdfBuilder.CountFrames(f); }
                catch
                {
                    MoveAside(f, ExcludedFolderName); // damaged, or not really an image
                    continue;
                }
                for (int k = 0; k < frames; k++)
                {
                    var page = new EnginePage { Id = nextId++, Item = new PageItem { ImagePath = f, Frame = k } };
                    page.Thumb = Imaging.DataUrl(page.Item, 240, 320, 72);
                    Pages.Add(page);
                    added++;
                }
            }
            return added;
        }

        public void SetSetupMode(bool on)
        {
            SetupMode = on;
            // images already waiting do not count as the test page: only one that arrives from now on
            setupBaseline = on
                ? new HashSet<string>(ReadyInboxFiles(ignoreStability: true), StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Moves a file out of the inbox (never deletes it). One that cannot be moved is never picked up again.</summary>
        public void MoveAside(string path, string subFolder)
        {
            try
            {
                string dir = Path.Combine(Settings.InboxFolder, subFolder);
                Directory.CreateDirectory(dir);
                string dest = Path.Combine(dir, Path.GetFileName(path));
                for (int k = 2; File.Exists(dest); k++)
                    dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + " (" + k + ")" + Path.GetExtension(path));
                File.Move(path, dest);
            }
            catch
            {
                ignored.Add(path);
            }
        }

        // ------------------------------------------------------------------ pages

        private EnginePage Find(int id) => Pages.FirstOrDefault(p => p.Id == id) ?? throw new InvalidOperationException("الصفحة غير موجودة.");

        public void Rotate(int id)
        {
            EnginePage p = Find(id);
            p.Item.Rotation = (p.Item.Rotation + 90) % 360;
            p.Thumb = Imaging.DataUrl(p.Item, 240, 320, 72);
            Notify();
        }

        public void Move(int id, int delta)
        {
            EnginePage p = Find(id);
            int i = Pages.IndexOf(p), j = i + delta;
            if (j < 0 || j >= Pages.Count) return;
            Pages[i] = Pages[j];
            Pages[j] = p;
            Notify();
        }

        public void Remove(int id)
        {
            EnginePage p = Find(id);
            Pages.Remove(p);
            if (!Pages.Any(q => string.Equals(q.Item.ImagePath, p.Item.ImagePath, StringComparison.OrdinalIgnoreCase)))
                MoveAside(p.Item.ImagePath, ExcludedFolderName);
            Notify();
        }

        public string Preview(int id) => Imaging.DataUrl(Find(id).Item, 1500, 1500, 82);

        public void Discard()
        {
            foreach (string f in Pages.Select(p => p.Item.ImagePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
                MoveAside(f, ExcludedFolderName);
            Pages.Clear();
            Notify();
        }

        /// <summary>Writes the PDF. Safe to call off the window's thread: the inbox is not polled meanwhile.</summary>
        public SavedDocument Save(string type, string caseText, DateTime? documentDate)
        {
            if (Session == null) throw new InvalidOperationException("ابدأ موكلًا أولًا.");
            if (Pages.Count == 0) throw new InvalidOperationException("لا توجد صفحات لحفظها.");
            SavedDocument doc = Session.SaveDocument(Pages.Select(p => p.Item).ToList(), type, caseText, documentDate, Settings);
            foreach (string w in doc.Warnings)
            {
                int cut = w.IndexOf(": ", StringComparison.Ordinal);
                if (cut > 0) ignored.Add(w.Substring(0, cut)); // stayed in the inbox: never take it as a page again
            }
            if (Settings.RememberType(type)) Settings.Save();
            Pages.Clear();
            recentCache = null;
            return doc;
        }

        public void AfterSave() => Notify();
    }

    /// <summary>Scaled page images for the window, with the page's rotation, as JPEG data: URLs.</summary>
    internal static class Imaging
    {
        private static readonly ImageCodecInfo Jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);

        public static string DataUrl(PageItem page, int maxW, int maxH, int quality)
        {
            using (Bitmap bmp = RenderScaled(page, maxW, maxH))
            using (var ms = new MemoryStream())
            using (var ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                bmp.Save(ms, Jpeg, ep);
                return "data:image/jpeg;base64," + Convert.ToBase64String(ms.ToArray());
            }
        }

        public static Bitmap RenderScaled(PageItem page, int maxW, int maxH)
        {
            using (Image src = PdfBuilder.LoadImage(page.ImagePath))
            {
                if (page.Frame > 0) src.SelectActiveFrame(FrameDimension.Page, page.Frame);
                bool sideways = page.Rotation == 90 || page.Rotation == 270;
                int boxW = sideways ? maxH : maxW, boxH = sideways ? maxW : maxH;
                double scale = Math.Min(1.0, Math.Min(boxW / (double)src.Width, boxH / (double)src.Height));
                int w = Math.Max(1, (int)(src.Width * scale)), h = Math.Max(1, (int)(src.Height * scale));
                var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, 0, 0, w, h);
                }
                if (page.Rotation == 90) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
                else if (page.Rotation == 180) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone);
                else if (page.Rotation == 270) bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
                return bmp;
            }
        }
    }
}
