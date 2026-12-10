using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WatheqScanner
{
    /// <summary>Checks the program without a scanner: generated Arabic pages go through the same code as real scans.</summary>
    internal static class SelfTest
    {
        private static readonly List<string> Log = new List<string>();
        private static int failures;

        public static int Run(string outDir)
        {
            outDir = Path.GetFullPath(outDir);
            try
            {
                if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
                Directory.CreateDirectory(outDir);
                var settings = AppSettings.Load(Path.Combine(outDir, "settings.ini"));
                Directory.CreateDirectory(settings.InboxFolder);
                string inbox = settings.InboxFolder;

                // three A4 pages at 200 dpi, a landscape page with no DPI in the file, and a two-page TIFF
                var p1 = MakePage(Path.Combine(inbox, "Scan 1.png"), "صحيفة دعوى", 1, false, true);
                var p2 = MakePage(Path.Combine(inbox, "Scan 2.png"), "صحيفة دعوى", 2, false, true);
                var p3 = MakePage(Path.Combine(inbox, "Scan 10.png"), "صحيفة دعوى", 3, false, true);
                var land = MakePage(Path.Combine(inbox, "Scan 11.png"), "توكيل", 3, true, false);
                string tiff = Path.Combine(inbox, "Scan 12.tif");
                MakeTiff(tiff, "توكيل");

                Check("natural order puts «Scan 2» before «Scan 10»",
                    new[] { "Scan 10.png", "Scan 2.png", "Scan 1.png" }.OrderBy(x => x, NaturalComparer.Instance).SequenceEqual(new[] { "Scan 1.png", "Scan 2.png", "Scan 10.png" }));
                Check("unsafe characters become «-» in folder names", ClientSession.SafeName(" a/b:c*? ") == "a-b-c--");
                Check("TIFF frames are counted", PdfBuilder.CountFrames(tiff) == 2);

                ClientSession s = ClientSession.Open(settings.ArchiveFolder, "  أحمد   محمد علي ");
                Check("client name is normalized", s.ClientName == "أحمد محمد علي");

                SavedDocument d1 = s.SaveDocument(
                    new[] { p1, p2, p3 }.Select(f => new PageItem { ImagePath = f }).ToList(),
                    "صحيفة دعوى", "1234 لسنة 2025", new DateTime(2025, 3, 1), settings);
                string expected1 = Path.Combine(settings.ArchiveFolder, "أحمد محمد علي", "1234 لسنة 2025", "01 - صحيفة دعوى.pdf");
                Check("document 1 saved in the case folder", File.Exists(expected1) && d1.FullPath == expected1);
                Check("document 1 has 3 pages", PdfPageCount(expected1) == 3);
                CheckPdfStructure(expected1);
                Check("originals moved out of the inbox in order",
                    !File.Exists(p1) && File.Exists(Path.Combine(s.Folder, ClientSession.OriginalsFolderName, "01 - صحيفة دعوى", "003.png")));

                var tiffPages = new List<PageItem>
                {
                    new PageItem { ImagePath = tiff, Frame = 0 },
                    new PageItem { ImagePath = tiff, Frame = 1 },
                    new PageItem { ImagePath = land, Rotation = 90 },
                };
                SavedDocument d2 = s.SaveDocument(tiffPages, "توكيل", "", null, settings);
                Check("document 2 saved in the client folder", File.Exists(Path.Combine(s.Folder, "02 - توكيل.pdf")));
                Check("document 2 has 3 pages (2 TIFF frames + 1 PNG)", PdfPageCount(d2.FullPath) == 3);
                CheckPdfStructure(d2.FullPath);
                Check("inbox is empty after saving", Directory.GetFiles(inbox).Length == 0);

                string manifest = Path.Combine(s.Folder, ClientSession.ManifestName);
                string[] rows = File.ReadAllLines(manifest, Encoding.UTF8);
                Check("index has a header and 2 rows", rows.Length == 3);
                Check("index row 1 records type, case, pages and date",
                    rows.Length > 1 && rows[1].StartsWith("1,") && rows[1].Contains("صحيفة دعوى") && rows[1].Contains("1234 لسنة 2025") && rows[1].Contains(",3,2025-03-01,"));
                byte[] head = File.ReadAllBytes(manifest).Take(3).ToArray();
                Check("index starts with a UTF-8 BOM (Excel reads the Arabic)", head.SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));

                ClientSession again = ClientSession.Open(settings.ArchiveFolder, "أحمد محمد علي");
                Check("re-opening the client finds its 2 documents", again.Saved.Count == 2);
                Check("next document number is 3", again.NextNumber() == 3);
                Check("existing count is reported for the same name", ClientSession.ExistingDocumentCount(settings.ArchiveFolder, "أحمد  محمد علي") == 2);
                Check("a new name has no folder yet", ClientSession.ExistingDocumentCount(settings.ArchiveFolder, "محمود حسن") == -1);

                settings.Grayscale = true;
                var p4 = MakePage(Path.Combine(inbox, "gray.png"), "حكم", 1, false, true);
                SavedDocument d3 = again.SaveDocument(new List<PageItem> { new PageItem { ImagePath = p4 } }, "حكم", "", null, settings);
                Check("grayscale document saved as number 03", Path.GetFileName(d3.FullPath) == "03 - حكم.pdf");

                // the program's folder copied to another computer: its folders follow it
                string placeA = Path.Combine(outDir, "copy A"), placeB = Path.Combine(outDir, "copy B");
                Directory.CreateDirectory(placeA);
                Directory.CreateDirectory(placeB);
                AppSettings sa = AppSettings.Load(Path.Combine(placeA, "settings.ini"));
                Directory.CreateDirectory(sa.ArchiveFolder);
                Directory.CreateDirectory(sa.InboxFolder);
                sa.SetupDone = true;
                sa.Save();
                string ini = File.ReadAllText(Path.Combine(placeA, "settings.ini"), Encoding.UTF8);
                Check("settings keep the folders relative to the program", ini.Contains("InboxFolder=وارد السكانر\r\n") && ini.Contains("ArchiveFolder=الأرشيف\r\n") && !ini.Contains(placeA));
                File.Copy(Path.Combine(placeA, "settings.ini"), Path.Combine(placeB, "settings.ini"));
                AppSettings sb2 = AppSettings.Load(Path.Combine(placeB, "settings.ini"));
                Check("a copied program uses the folders next to it",
                    sb2.ArchiveFolder == Path.Combine(placeB, "الأرشيف") && sb2.InboxFolder == Path.Combine(placeB, "وارد السكانر") && sb2.SetupDone);
                File.WriteAllText(Path.Combine(placeB, "settings.ini"),
                    "ArchiveFolder=Q:\\مكتب آخر\\الأرشيف\r\nInboxFolder=" + Path.Combine(outDir, "not-here") + "\r\n", new UTF8Encoding(true));
                AppSettings sc = AppSettings.Load(Path.Combine(placeB, "settings.ini"));
                Check("full paths from another computer fall back to the folders next to the program",
                    sc.ArchiveFolder == Path.Combine(placeB, "الأرشيف") && sc.InboxFolder == Path.Combine(placeB, "وارد السكانر"));
                string custom = Path.Combine(outDir, "custom inbox");
                Directory.CreateDirectory(custom);
                sc.InboxFolder = custom;
                sc.Save();
                Check("a folder chosen elsewhere on this computer is kept as a full path", AppSettings.Load(sc.FilePath).InboxFolder == custom);

                long size1 = new FileInfo(expected1).Length;
                Log.Add("INFO  sizes: doc1 " + size1 / 1024 + " KB for 3 pages; doc2 " + new FileInfo(d2.FullPath).Length / 1024 +
                        " KB; doc3 (gray) " + new FileInfo(d3.FullPath).Length / 1024 + " KB");
                Check("a 3-page PDF stays small (under 3 MB)", size1 < 3 * 1024 * 1024);
            }
            catch (Exception ex)
            {
                failures++;
                Log.Add("FAIL  exception: " + ex);
            }
            Log.Add(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            File.WriteAllLines(Path.Combine(outDir, "selftest.log"), Log, new UTF8Encoding(false));
            return failures == 0 ? 0 : 1;
        }

        private static void Check(string name, bool ok)
        {
            if (!ok) failures++;
            Log.Add((ok ? "PASS  " : "FAIL  ") + name);
        }

        private static int PdfPageCount(string path)
        {
            string text = Encoding.ASCII.GetString(File.ReadAllBytes(path));
            return text.Split(new[] { "/Type /Page " }, StringSplitOptions.None).Length - 1;
        }

        /// <summary>Header, every xref offset pointing at its object, and startxref pointing at the xref table.</summary>
        private static void CheckPdfStructure(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text = Encoding.GetEncoding("ISO-8859-1").GetString(bytes);
            bool ok = text.StartsWith("%PDF-1.4\n") && text.TrimEnd().EndsWith("%%EOF");
            int sx = text.LastIndexOf("startxref\n", StringComparison.Ordinal);
            long xref = long.Parse(text.Substring(sx + 10, text.IndexOf('\n', sx + 10) - sx - 10));
            ok &= text.Substring((int)xref, 4) == "xref";
            string[] lines = text.Substring((int)xref).Split('\n');
            int count = int.Parse(lines[1].Split(' ')[1]);
            for (int obj = 1; obj < count; obj++)
            {
                long off = long.Parse(lines[2 + obj].Substring(0, 10));
                ok &= text.Substring((int)off).StartsWith(obj + " 0 obj\n", StringComparison.Ordinal);
            }
            Check("PDF structure is valid: " + Path.GetFileName(path), ok);
        }

        public static string MakePage(string path, string title, int number, bool landscape, bool dpiInFile)
        {
            int w = landscape ? 2339 : 1654, h = landscape ? 1654 : 2339;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                bmp.SetResolution(dpiInFile ? 200 : 96, dpiInFile ? 200 : 96);
                using (Graphics g = Graphics.FromImage(bmp)) DrawPage(g, w, h, title, number);
                bmp.Save(path, ImageFormat.Png);
            }
            return path;
        }

        private static void MakeTiff(string path, string title)
        {
            ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/tiff");
            using (var first = new Bitmap(1654, 2339, PixelFormat.Format24bppRgb))
            using (var second = new Bitmap(1654, 2339, PixelFormat.Format24bppRgb))
            using (var ep = new EncoderParameters(1))
            {
                first.SetResolution(200, 200);
                second.SetResolution(200, 200);
                using (Graphics g = Graphics.FromImage(first)) DrawPage(g, 1654, 2339, title, 1);
                using (Graphics g = Graphics.FromImage(second)) DrawPage(g, 1654, 2339, title, 2);
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.SaveFlag, (long)EncoderValue.MultiFrame);
                first.Save(path, codec, ep);
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.SaveFlag, (long)EncoderValue.FrameDimensionPage);
                first.SaveAdd(second, ep);
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.SaveFlag, (long)EncoderValue.Flush);
                first.SaveAdd(ep);
            }
        }

        private static void DrawPage(Graphics g, int w, int h, string title, int number)
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var rtl = new StringFormat(StringFormatFlags.DirectionRightToLeft) { Alignment = StringAlignment.Near };
            var center = new StringFormat(StringFormatFlags.DirectionRightToLeft) { Alignment = StringAlignment.Center };
            int margin = w / 12;
            using (var border = new Pen(Color.FromArgb(60, 60, 60), 4))
            using (var big = new Font("Arial", w / 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var body = new Font("Arial", w / 38f, GraphicsUnit.Pixel))
            {
                g.DrawRectangle(border, margin / 2, margin / 2, w - margin, h - margin);
                float y = margin * 1.2f;
                g.DrawString(title, big, Brushes.Black, new RectangleF(margin, y, w - 2 * margin, big.Height * 1.6f), center);
                y += big.Height * 2.2f;
                string[] lines =
                {
                    "مقدمة من السيد / أحمد محمد علي المقيم بالقاهرة",
                    "ضد السيد / محمود حسن إبراهيم",
                    "أمام محكمة القاهرة الابتدائية - الدائرة الخامسة مدني",
                    "الموضوع: المطالبة بمبلغ 120000 جنيه قيمة شيك",
                    "Case No. 1234 / 2025 - Cairo Court of First Instance",
                };
                foreach (string line in lines)
                {
                    g.DrawString(line, body, Brushes.Black, new RectangleF(margin, y, w - 2 * margin, body.Height * 1.5f), rtl);
                    y += body.Height * 2f;
                }
                using (var faint = new Pen(Color.FromArgb(200, 200, 200), 2))
                    for (float ly = y + 40; ly < h - margin * 2; ly += body.Height * 1.8f) g.DrawLine(faint, margin, ly, w - margin, ly);
                g.DrawString("صفحة " + number, body, Brushes.Black, new RectangleF(margin, h - margin * 1.6f, w - 2 * margin, body.Height * 1.5f), center);
            }
        }

        // ------------------------------------------------------------------ snapshot of the window

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        public static int Snapshot(string pngPath)
        {
            pngPath = Path.GetFullPath(pngPath);
            string data = Path.Combine(Path.GetDirectoryName(pngPath), "snapshot-data");
            if (Directory.Exists(data)) Directory.Delete(data, true);
            Directory.CreateDirectory(data);
            var settings = AppSettings.Load(Path.Combine(data, "settings.ini"));
            Directory.CreateDirectory(settings.InboxFolder);

            var form = new MainForm(settings) { StartPosition = FormStartPosition.Manual, Location = new Point(30, 30), Size = new Size(1360, 860) };
            form.DemoLayout();
            form.Show();
            Pump(300);

            form.DemoStart("أحمد محمد علي", "1234 لسنة 2025");
            var first = new List<string>
            {
                MakePage(Path.Combine(settings.InboxFolder, "Scan 1.png"), "توكيل", 1, false, true),
                MakePage(Path.Combine(settings.InboxFolder, "Scan 2.png"), "توكيل", 2, false, true),
            };
            form.DemoAddPages(first, "توكيل");
            form.DemoSave("توكيل");
            // the second document arrives the way the scanner software delivers it: files dropped in the inbox,
            // picked up by the window's own polling (written out of order, to check the page order by name)
            string staging = Path.Combine(data, "staging");
            Directory.CreateDirectory(staging);
            foreach (int n in new[] { 3, 1, 2 })
            {
                string staged = MakePage(Path.Combine(staging, "Scan 1" + n + ".png"), "صحيفة دعوى", n, false, true);
                File.Move(staged, Path.Combine(settings.InboxFolder, Path.GetFileName(staged)));
            }
            form.DemoAddPages(new string[0], "صحيفة دعوى");
            Pump(4000);
            if (form.DemoPageFiles != "Scan 11.png|Scan 12.png|Scan 13.png")
            {
                File.WriteAllText(pngPath + ".error.txt", "inbox polling gave pages [" + form.DemoPageFiles + "], expected Scan 11, 12, 13 in order");
                return 1;
            }

            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    IntPtr hdc = g.GetHdc();
                    PrintWindow(form.Handle, hdc, 2);
                    g.ReleaseHdc(hdc);
                }
                bmp.Save(pngPath, ImageFormat.Png);
            }
            return 0;
        }

        private static void Pump(int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(20);
            }
        }
    }
}
