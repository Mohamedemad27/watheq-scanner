using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace WatheqScanner
{
    /// <summary>Settings kept in settings.ini next to the .exe (portable: the whole folder can move on a USB stick).</summary>
    internal sealed class AppSettings
    {
        public static readonly string[] DefaultDocumentTypes =
        {
            "توكيل", "صحيفة دعوى", "حكم", "مذكرة", "إعلان", "تقرير خبير", "محضر جلسة",
            "عقد", "إيصال", "صورة بطاقة", "مستند آخر",
        };

        public string FilePath;
        public string ArchiveFolder;
        public string InboxFolder;
        public int JpegQuality = 80;
        public int ScanDpi = 200;
        public bool Grayscale;
        public bool KeepOriginals = true;
        public bool SetupDone; // the scanner-linking wizard was completed once
        public string ScannerDeviceId = "";
        public List<string> DocumentTypes = new List<string>(DefaultDocumentTypes);

        /// <summary>The folder next to the .exe when it can be written to, otherwise one in Documents.</summary>
        public static string AppFolder()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            if (IsWritable(exeDir)) return exeDir;
            string docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "وثّق - المسح الضوئي");
            Directory.CreateDirectory(docs);
            return docs;
        }

        public static AppSettings Load() => Load(Path.Combine(AppFolder(), "settings.ini"));

        public static AppSettings Load(string path)
        {
            string baseDir = Path.GetDirectoryName(path);
            var s = new AppSettings
            {
                FilePath = path,
                ArchiveFolder = Path.Combine(baseDir, "الأرشيف"),
                InboxFolder = Path.Combine(baseDir, "وارد السكانر"),
            };
            if (!File.Exists(path)) return s;

            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "ArchiveFolder": if (value.Length > 0) s.ArchiveFolder = ResolveFolder(value, baseDir, s.ArchiveFolder); break;
                    case "InboxFolder": if (value.Length > 0) s.InboxFolder = ResolveFolder(value, baseDir, s.InboxFolder); break;
                    case "JpegQuality": s.JpegQuality = Clamp(ParseInt(value, s.JpegQuality), 50, 95); break;
                    case "ScanDpi": s.ScanDpi = Clamp(ParseInt(value, s.ScanDpi), 100, 600); break;
                    case "Grayscale": s.Grayscale = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                    case "KeepOriginals": s.KeepOriginals = !(value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase)); break;
                    case "SetupDone": s.SetupDone = value == "1"; break;
                    case "ScannerDeviceId": s.ScannerDeviceId = value; break;
                    case "DocumentTypes":
                        var types = value.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0).Distinct().ToList();
                        if (types.Count > 0) s.DocumentTypes = types;
                        break;
                }
            }
            return s;
        }

        public void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# وثّق - المسح الضوئي: الإعدادات (يمكن تعديلها من زر «الإعدادات» في البرنامج)");
            sb.AppendLine("ArchiveFolder=" + Portable(ArchiveFolder));
            sb.AppendLine("InboxFolder=" + Portable(InboxFolder));
            sb.AppendLine("JpegQuality=" + JpegQuality.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("ScanDpi=" + ScanDpi.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("Grayscale=" + (Grayscale ? "1" : "0"));
            sb.AppendLine("KeepOriginals=" + (KeepOriginals ? "1" : "0"));
            sb.AppendLine("SetupDone=" + (SetupDone ? "1" : "0"));
            sb.AppendLine("ScannerDeviceId=" + ScannerDeviceId);
            sb.AppendLine("DocumentTypes=" + string.Join("|", DocumentTypes));
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
        }

        /// <summary>Adds a type typed by hand to the list, so it is offered next time.</summary>
        public bool RememberType(string type)
        {
            if (string.IsNullOrWhiteSpace(type) || DocumentTypes.Contains(type)) return false;
            DocumentTypes.Add(type);
            return true;
        }

        /// <summary>
        /// A folder from settings.ini. Relative paths are next to the program, so the folder can be copied to another
        /// computer as it is. A full path to a folder that does not exist here (written on another computer) is ignored,
        /// and the folder next to the program is used.
        /// </summary>
        private static string ResolveFolder(string value, string baseDir, string fallback)
        {
            try
            {
                if (!Path.IsPathRooted(value)) return Path.GetFullPath(Path.Combine(baseDir, value));
                return Directory.Exists(value) ? value : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>A folder inside the program's folder is written relative to it, so moving the program moves it too.</summary>
        private string Portable(string folder)
        {
            try
            {
                string baseDir = Path.GetFullPath(Path.GetDirectoryName(FilePath)).TrimEnd('\\') + "\\";
                string full = Path.GetFullPath(folder);
                return full.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase) ? full.Substring(baseDir.Length) : full;
            }
            catch
            {
                return folder;
            }
        }

        private static bool IsWritable(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static int ParseInt(string s, int fallback) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

        private static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
    }
}
