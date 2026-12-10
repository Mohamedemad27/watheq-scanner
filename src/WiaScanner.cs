using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace WatheqScanner
{
    internal sealed class ScannerException : Exception
    {
        public ScannerException(string message) : base(message) { }
    }

    /// <summary>
    /// Scans through Windows Image Acquisition (built into Windows; works with most scanners that have a Windows driver).
    /// Each page is saved as PNG into the inbox folder, where the main window picks it up like any other scanned image.
    /// With a document feeder that has paper in it, every sheet in the feeder is scanned; otherwise one page from the glass.
    /// </summary>
    internal static class WiaScanner
    {
        private const string FormatPng = "{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}";
        private const int ScannerDeviceType = 1;

        // WIA property ids
        private const int DocumentHandlingCapabilities = 3086;
        private const int DocumentHandlingStatus = 3087;
        private const int DocumentHandlingSelect = 3088;
        private const int Pages = 3096;
        private const int CurrentIntent = 6146;
        private const int HorizontalResolution = 6147;
        private const int VerticalResolution = 6148;

        private const int Feeder = 1, Flatbed = 2, FeedReady = 1;
        private const int IntentColor = 1, IntentGrayscale = 2;

        private const int ErrorPaperEmpty = unchecked((int)0x80210003);
        private const int NoDeviceAvailable = unchecked((int)0x80210015);
        private const int UserCancelled = unchecked((int)0x80210064);

        public static int Scan(string targetFolder, AppSettings settings)
        {
            Type dialogType = Type.GetTypeFromProgID("WIA.CommonDialog");
            if (dialogType == null) throw new ScannerException("خدمة المسح في Windows (WIA) غير متاحة على هذا الجهاز.");
            Directory.CreateDirectory(targetFolder);

            dynamic dialog = Activator.CreateInstance(dialogType);
            dynamic device = Connect(dialog, settings);
            if (device == null) return 0;

            bool useFeeder = (GetInt(device.Properties, DocumentHandlingCapabilities) & Feeder) != 0
                             && (GetInt(device.Properties, DocumentHandlingStatus) & FeedReady) != 0;
            SetValue(device.Properties, DocumentHandlingSelect, useFeeder ? Feeder : Flatbed);
            if (useFeeder) SetValue(device.Properties, Pages, 1);

            int count = 0;
            while (true)
            {
                dynamic item = device.Items[1];
                SetValue(item.Properties, CurrentIntent, settings.Grayscale ? IntentGrayscale : IntentColor);
                SetValue(item.Properties, HorizontalResolution, settings.ScanDpi);
                SetValue(item.Properties, VerticalResolution, settings.ScanDpi);

                dynamic image;
                try
                {
                    image = dialog.ShowTransfer(item, FormatPng, true);
                }
                catch (COMException ex) when (ex.ErrorCode == ErrorPaperEmpty || ex.ErrorCode == UserCancelled)
                {
                    if (count == 0 && ex.ErrorCode == ErrorPaperEmpty) throw new ScannerException("لا يوجد ورق في ملقّم السكانر.");
                    break;
                }
                if (image == null) break;

                string path = Path.Combine(targetFolder,
                    "scan_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture) + ".png");
                image.SaveFile(path);
                count++;
                if (!useFeeder || count >= 500) break;
            }
            return count;
        }

        private static dynamic Connect(dynamic dialog, AppSettings settings)
        {
            // the scanner chosen last time, if it is still there
            if (!string.IsNullOrEmpty(settings.ScannerDeviceId))
            {
                try
                {
                    dynamic manager = Activator.CreateInstance(Type.GetTypeFromProgID("WIA.DeviceManager"));
                    foreach (dynamic info in manager.DeviceInfos)
                    {
                        if ((string)info.DeviceID == settings.ScannerDeviceId) return info.Connect();
                    }
                }
                catch (COMException) { }
            }

            try
            {
                dynamic device = dialog.ShowSelectDevice(ScannerDeviceType, false, true);
                if (device != null) settings.ScannerDeviceId = (string)device.DeviceID;
                return device;
            }
            catch (COMException ex) when (ex.ErrorCode == NoDeviceAvailable)
            {
                throw new ScannerException(
                    "لم يجد Windows سكانر متصلًا.\n\nتأكد أن السكانر يعمل ومتصل، وأن تعريفه مثبت. " +
                    "أو امسح من برنامج السكانر نفسه واحفظ الصور في مجلد الوارد، وسيلتقطها البرنامج تلقائيًا.");
            }
            catch (COMException ex) when (ex.ErrorCode == UserCancelled)
            {
                return null;
            }
        }

        private static int GetInt(dynamic properties, int id)
        {
            try
            {
                foreach (dynamic p in properties)
                {
                    if ((int)p.PropertyID == id) return Convert.ToInt32(p.Value, CultureInfo.InvariantCulture);
                }
            }
            catch (COMException) { }
            return 0;
        }

        /// <summary>Sets a WIA property if the scanner has it and accepts the value; a scanner that does not is left as it is.</summary>
        private static void SetValue(dynamic properties, int id, int value)
        {
            try
            {
                foreach (dynamic p in properties)
                {
                    if ((int)p.PropertyID == id)
                    {
                        p.Value = value;
                        return;
                    }
                }
            }
            catch (COMException) { }
            catch (ArgumentException) { }
        }
    }
}
