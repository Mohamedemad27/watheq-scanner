using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace WatheqScanner
{
    /// <summary>One page of the document being scanned: an image file (or one frame of a multi-page TIFF).</summary>
    internal sealed class PageItem
    {
        public string ImagePath;
        public int Frame;
        public int Rotation; // 0, 90, 180, 270 (clockwise), applied when the PDF is written
    }

    /// <summary>A PDF already saved for the current client.</summary>
    internal sealed class SavedDocument
    {
        public int Number;
        public string FullPath;
        public string RelativePath;
        public string Type;
        public string Case;
        public int Pages;
        public List<string> Warnings = new List<string>();

        public override string ToString()
        {
            string text = Number.ToString("00", CultureInfo.InvariantCulture) + " - " + Type;
            if (!string.IsNullOrEmpty(Case)) text += "  [" + Case + "]";
            return text + "  (" + Pages + " ص)";
        }
    }

    internal static class Csv
    {
        public static string Line(params object[] fields) =>
            string.Join(",", fields.Select(f => Escape(Convert.ToString(f, CultureInfo.InvariantCulture) ?? ""))) + "\r\n";

        private static string Escape(string s) =>
            s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        public static List<string> Parse(string line)
        {
            var fields = new List<string>();
            var sb = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else sb.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            fields.Add(sb.ToString());
            return fields;
        }
    }

    /// <summary>Orders file names the way Windows Explorer does (scan 9 before scan 10).</summary>
    internal sealed class NaturalComparer : IComparer<string>
    {
        public static readonly NaturalComparer Instance = new NaturalComparer();

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string a, string b);

        public int Compare(string a, string b) => StrCmpLogicalW(a ?? "", b ?? "");
    }
}
