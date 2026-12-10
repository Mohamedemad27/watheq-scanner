using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WatheqScanner
{
    /// <summary>
    /// The client being scanned: a folder named after them in the archive, the PDFs saved in it so far, and its index
    /// «فهرس المستندات.csv» (one row per document; later used to import the folder into Watheq).
    /// </summary>
    internal sealed class ClientSession
    {
        public const string ManifestName = "فهرس المستندات.csv";
        public const string OriginalsFolderName = "_الصور الأصلية";
        private const string ManifestHeader = "الرقم,الملف,النوع,القضية,عدد الصفحات,تاريخ المستند,وقت المسح\r\n";

        public readonly string ClientName;
        public readonly string Folder;
        public readonly List<SavedDocument> Saved = new List<SavedDocument>();

        private ClientSession(string name, string folder)
        {
            ClientName = name;
            Folder = folder;
        }

        private string ManifestPath => Path.Combine(Folder, ManifestName);

        public int TotalPages => Saved.Sum(d => d.Pages);

        public static string NormalizeName(string s) => Regex.Replace(s ?? "", @"\s+", " ").Trim();

        /// <summary>A name Windows accepts as a folder or file name.</summary>
        public static string SafeName(string s)
        {
            s = NormalizeName(s);
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(Array.IndexOf(invalid, c) >= 0 ? '-' : c);
            string r = sb.ToString().Trim(' ', '.');
            if (r.Length > 80) r = r.Substring(0, 80).Trim(' ', '.');
            return r.Length == 0 ? "بدون اسم" : r;
        }

        public static string FolderFor(string archive, string name) => Path.Combine(archive, SafeName(name));

        /// <summary>How many documents a client already has in the archive; -1 when there is no folder for that name.</summary>
        public static int ExistingDocumentCount(string archive, string name)
        {
            string folder = FolderFor(archive, name);
            if (!Directory.Exists(folder)) return -1;
            var s = new ClientSession(NormalizeName(name), folder);
            s.LoadManifest();
            return s.Saved.Count;
        }

        /// <summary>Starts a client, or continues one already in the archive.</summary>
        public static ClientSession Open(string archive, string name)
        {
            string n = NormalizeName(name);
            if (n.Length == 0) throw new ArgumentException("اسم الموكل فارغ.");
            string folder = FolderFor(archive, n);
            Directory.CreateDirectory(folder);
            var s = new ClientSession(n, folder);
            s.LoadManifest();
            return s;
        }

        private void LoadManifest()
        {
            if (!File.Exists(ManifestPath)) return;
            foreach (string line in File.ReadAllLines(ManifestPath, Encoding.UTF8).Skip(1))
            {
                if (line.Trim().Length == 0) continue;
                List<string> f = Csv.Parse(line);
                if (f.Count < 5 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)) continue;
                int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pageCount);
                Saved.Add(new SavedDocument
                {
                    Number = number,
                    RelativePath = f[1],
                    FullPath = Path.Combine(Folder, f[1]),
                    Type = f[2],
                    Case = f[3],
                    Pages = pageCount,
                });
            }
        }

        /// <summary>The next document number: after the index and after any numbered PDF already in the folder.</summary>
        public int NextNumber()
        {
            int max = Saved.Count == 0 ? 0 : Saved.Max(d => d.Number);
            if (Directory.Exists(Folder))
            {
                foreach (string f in Directory.GetFiles(Folder, "*.pdf", SearchOption.AllDirectories))
                {
                    Match m = Regex.Match(Path.GetFileName(f), @"^(\d+) - ");
                    if (m.Success && int.TryParse(m.Groups[1].Value, out int k)) max = Math.Max(max, k);
                }
            }
            return max + 1;
        }

        /// <summary>
        /// Writes the pages as one PDF in the client's folder (or its case sub-folder), adds a row to the index, then
        /// moves the scanner's images into «_الصور الأصلية» (or deletes them, if the settings say so).
        /// </summary>
        public SavedDocument SaveDocument(IList<PageItem> pages, string type, string caseText, DateTime? documentDate, AppSettings settings)
        {
            if (pages == null || pages.Count == 0) throw new InvalidOperationException("لا توجد صفحات في المستند.");
            type = NormalizeName(type);
            caseText = NormalizeName(caseText);
            if (type.Length == 0) throw new InvalidOperationException("نوع المستند فارغ.");

            string targetFolder = caseText.Length == 0 ? Folder : Path.Combine(Folder, SafeName(caseText));
            Directory.CreateDirectory(targetFolder);

            int number = NextNumber();
            string baseName = number.ToString("00", CultureInfo.InvariantCulture) + " - " + SafeName(type);
            string pdfPath = Path.Combine(targetFolder, baseName + ".pdf");
            for (int k = 2; File.Exists(pdfPath); k++) pdfPath = Path.Combine(targetFolder, baseName + " (" + k + ").pdf");

            // write to a temporary name first: a half-written PDF never carries the real name
            string tmp = pdfPath + ".tmp";
            try
            {
                PdfBuilder.Build(pages, tmp, type + " - " + ClientName, settings.JpegQuality, settings.Grayscale);
                File.Move(tmp, pdfPath);
            }
            catch
            {
                TryDelete(tmp);
                throw;
            }

            var doc = new SavedDocument
            {
                Number = number,
                FullPath = pdfPath,
                RelativePath = pdfPath.Substring(Folder.Length).TrimStart(Path.DirectorySeparatorChar),
                Type = type,
                Case = caseText,
                Pages = pages.Count,
            };
            File.AppendAllText(ManifestPath,
                (File.Exists(ManifestPath) ? "" : ManifestHeader) +
                Csv.Line(number, doc.RelativePath, type, caseText, pages.Count,
                    documentDate.HasValue ? documentDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
                new UTF8Encoding(true)); // BOM only when the file is created, so Excel reads the Arabic
            Saved.Add(doc);

            // the scanner's images: kept beside the PDF in scan order, or deleted
            List<string> files = pages.Select(p => p.ImagePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string originals = Path.Combine(Folder, OriginalsFolderName, Path.GetFileNameWithoutExtension(pdfPath));
            for (int i = 0; i < files.Count; i++)
            {
                try
                {
                    if (settings.KeepOriginals)
                    {
                        Directory.CreateDirectory(originals);
                        string dest = Path.Combine(originals, (i + 1).ToString("000", CultureInfo.InvariantCulture) + Path.GetExtension(files[i]).ToLowerInvariant());
                        File.Move(files[i], dest);
                    }
                    else
                    {
                        File.Delete(files[i]);
                    }
                }
                catch (Exception ex)
                {
                    doc.Warnings.Add(files[i] + ": " + ex.Message);
                }
            }
            return doc;
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
