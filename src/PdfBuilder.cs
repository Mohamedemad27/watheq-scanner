using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace WatheqScanner
{
    /// <summary>
    /// Writes scanned pages as one PDF, one JPEG image per page (no external library). The page size follows the
    /// image's DPI, so an A4 sheet scanned at any resolution prints as A4. Pages above MaxDpi are scaled down, which
    /// keeps the file small enough to upload to Watheq (100 MB per file) without hurting OCR.
    /// </summary>
    internal static class PdfBuilder
    {
        public const int MaxDpi = 300;
        private const float A4ShortSideInches = 8.27f;

        public static int CountFrames(string path)
        {
            using (Image img = LoadImage(path))
            {
                try { return Math.Max(1, img.GetFrameCount(FrameDimension.Page)); }
                catch { return 1; }
            }
        }

        /// <summary>Loads an image without keeping the file locked (the scanner software may still own the folder).</summary>
        public static Image LoadImage(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            // GDI+ needs the stream for the life of the image: it is not disposed here on purpose
            return Image.FromStream(new MemoryStream(bytes), true, true);
        }

        public static void Build(IList<PageItem> pages, string outPath, string title, int jpegQuality, bool grayscale)
        {
            if (pages.Count == 0) throw new ArgumentException("No pages", nameof(pages));
            ImageCodecInfo jpegCodec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            int n = pages.Count;
            // objects: 1 catalog, 2 page tree, 3 info, then three per page: page, content stream, image
            var offsets = new long[3 + 3 * n];

            using (var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                void W(string s)
                {
                    byte[] b = Encoding.ASCII.GetBytes(s);
                    fs.Write(b, 0, b.Length);
                }
                void Obj(int number)
                {
                    offsets[number - 1] = fs.Position;
                    W(number.ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
                }

                W("%PDF-1.4\n");
                fs.Write(new byte[] { 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A }, 0, 6); // binary marker comment

                Obj(1);
                W("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
                Obj(2);
                W("<< /Type /Pages /Kids [" + string.Join(" ", Enumerable.Range(0, n).Select(i => (4 + 3 * i) + " 0 R")) +
                  "] /Count " + n + " >>\nendobj\n");
                Obj(3);
                W("<< /Producer (Watheq Scanner) /Title " + PdfText(title) +
                  " /CreationDate (D:" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ") >>\nendobj\n");

                for (int i = 0; i < n; i++)
                {
                    byte[] jpeg;
                    int widthPx, heightPx;
                    float dpiX, dpiY;
                    using (Bitmap page = RenderPage(pages[i], grayscale, MaxDpi))
                    {
                        widthPx = page.Width;
                        heightPx = page.Height;
                        dpiX = page.HorizontalResolution;
                        dpiY = page.VerticalResolution;
                        jpeg = EncodeJpeg(page, jpegCodec, jpegQuality);
                    }
                    double wPt = widthPx / (double)dpiX * 72.0;
                    double hPt = heightPx / (double)dpiY * 72.0;
                    int pageObj = 4 + 3 * i, contentObj = 5 + 3 * i, imageObj = 6 + 3 * i;

                    Obj(pageObj);
                    W("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + F(wPt) + " " + F(hPt) + "]" +
                      " /Resources << /XObject << /Im" + i + " " + imageObj + " 0 R >> /ProcSet [/PDF /ImageC] >>" +
                      " /Contents " + contentObj + " 0 R >>\nendobj\n");

                    string content = "q " + F(wPt) + " 0 0 " + F(hPt) + " 0 0 cm /Im" + i + " Do Q\n";
                    Obj(contentObj);
                    W("<< /Length " + content.Length + " >>\nstream\n" + content + "endstream\nendobj\n");

                    Obj(imageObj);
                    W("<< /Type /XObject /Subtype /Image /Width " + widthPx + " /Height " + heightPx +
                      " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + jpeg.Length + " >>\nstream\n");
                    fs.Write(jpeg, 0, jpeg.Length);
                    W("\nendstream\nendobj\n");
                }

                long xref = fs.Position;
                int size = offsets.Length + 1;
                W("xref\n0 " + size + "\n0000000000 65535 f \n");
                foreach (long off in offsets) W(off.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                W("trailer\n<< /Size " + size + " /Root 1 0 R /Info 3 0 R >>\nstartxref\n" +
                  xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
            }
        }

        /// <summary>The page as it goes into the PDF: white background, rotation applied, at most maxDpi.</summary>
        public static Bitmap RenderPage(PageItem page, bool grayscale, int maxDpi)
        {
            using (Image src = LoadImage(page.ImagePath))
            {
                if (page.Frame > 0) src.SelectActiveFrame(FrameDimension.Page, page.Frame);
                int w = src.Width, h = src.Height;
                float dpiX = src.HorizontalResolution, dpiY = src.VerticalResolution;
                if (!PlausibleDpi(dpiX) || !PlausibleDpi(dpiY))
                {
                    // no real DPI in the file: assume the short side is an A4 sheet
                    dpiX = dpiY = Math.Max(72f, Math.Min(600f, Math.Min(w, h) / A4ShortSideInches));
                }
                float scale = Math.Min(1f, maxDpi / Math.Max(dpiX, dpiY));
                int nw = Math.Max(1, (int)Math.Round(w * scale));
                int nh = Math.Max(1, (int)Math.Round(h * scale));

                var bmp = new Bitmap(nw, nh, PixelFormat.Format24bppRgb);
                bmp.SetResolution(dpiX * scale, dpiY * scale);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    using (var attrs = new ImageAttributes())
                    {
                        attrs.SetWrapMode(WrapMode.TileFlipXY); // no grey seam on the edges when scaling
                        if (grayscale) attrs.SetColorMatrix(GrayMatrix);
                        g.DrawImage(src, new Rectangle(0, 0, nw, nh), 0, 0, w, h, GraphicsUnit.Pixel, attrs);
                    }
                }
                switch (((page.Rotation % 360) + 360) % 360)
                {
                    case 90: bmp.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
                    case 180: bmp.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                    case 270: bmp.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
                }
                return bmp;
            }
        }

        private static bool PlausibleDpi(float dpi) => dpi >= 72f && dpi <= 1200f && Math.Abs(dpi - 96f) > 0.5f;

        private static readonly ColorMatrix GrayMatrix = new ColorMatrix(new[]
        {
            new[] { 0.299f, 0.299f, 0.299f, 0f, 0f },
            new[] { 0.587f, 0.587f, 0.587f, 0f, 0f },
            new[] { 0.114f, 0.114f, 0.114f, 0f, 0f },
            new[] { 0f, 0f, 0f, 1f, 0f },
            new[] { 0f, 0f, 0f, 0f, 1f },
        });

        private static byte[] EncodeJpeg(Bitmap bmp, ImageCodecInfo codec, int quality)
        {
            using (var ms = new MemoryStream())
            using (var ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                bmp.Save(ms, codec, ep);
                return ms.ToArray();
            }
        }

        private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>A PDF text string in UTF-16BE, so Arabic titles show in the reader's document properties.</summary>
        private static string PdfText(string s)
        {
            var sb = new StringBuilder("<FEFF");
            foreach (byte b in Encoding.BigEndianUnicode.GetBytes(s ?? "")) sb.Append(b.ToString("X2", CultureInfo.InvariantCulture));
            return sb.Append('>').ToString();
        }
    }
}
