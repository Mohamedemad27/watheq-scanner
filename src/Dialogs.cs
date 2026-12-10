using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WatheqScanner
{
    internal static class Ui
    {
        public const string AppTitle = "وثّق — المسح الضوئي";
        public static readonly Font BaseFont = new Font("Segoe UI", 11f);
        public static readonly Font HeaderFont = new Font("Segoe UI", 13f, FontStyle.Bold);
        public static readonly Color Blue = Color.FromArgb(37, 99, 235);
        public static readonly Color Green = Color.FromArgb(22, 128, 61);
        public static readonly Color Red = Color.FromArgb(185, 28, 28);
        public static readonly Color Muted = Color.FromArgb(75, 85, 99);
        public static readonly Color Panel = Color.FromArgb(243, 244, 246);

        public static Button Button(string text, EventHandler onClick, Color? back = null)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 4, 10, 4),
                Margin = new Padding(4),
                UseVisualStyleBackColor = back == null,
            };
            if (back != null)
            {
                b.BackColor = back.Value;
                b.ForeColor = Color.White;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
            }
            if (onClick != null) b.Click += onClick;
            return b;
        }

        public static Label Header(string text) =>
            new Label { Text = text, Font = HeaderFont, AutoSize = true, Margin = new Padding(3, 6, 3, 6) };

        public static Label Text(string text) =>
            new Label { Text = text, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };

        /// <summary>Keeps a Windows path in left-to-right order inside Arabic text.</summary>
        public static string Ltr(string s) => "‪" + s + "‬";

        // Arabic counting: 1 and 2 have their own words, 3 to 10 take the plural, 11 and up the singular
        private static string Count(int n, string one, string two, string few, string many)
        {
            if (n == 1) return one;
            if (n == 2) return two;
            return n + " " + (n >= 3 && n <= 10 ? few : many);
        }

        public static string Pages(int n) => Count(n, "صفحة واحدة", "صفحتان", "صفحات", "صفحة");
        public static string Documents(int n) => Count(n, "مستند واحد", "مستندان", "مستندات", "مستندًا");
        public static string Images(int n) => Count(n, "صورة واحدة", "صورتان", "صور", "صورة");
    }

    internal static class Msg
    {
        private const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

        public static void Info(IWin32Window owner, string text) =>
            MessageBox.Show(owner, text, Ui.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, Rtl);

        public static void Warn(IWin32Window owner, string text) =>
            MessageBox.Show(owner, text, Ui.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, Rtl);

        public static void Error(IWin32Window owner, string text) =>
            MessageBox.Show(owner, text, Ui.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, Rtl);
    }

    /// <summary>A question with Arabic buttons (MessageBox would show Windows' own Yes/No in the system language).</summary>
    internal sealed class ChoiceDialog : Form
    {
        private int result = -1;

        /// <summary>Returns the index of the button pressed; closing the window counts as the last button.</summary>
        public static int Ask(IWin32Window owner, string text, params string[] buttons)
        {
            using (var f = new ChoiceDialog(text, buttons))
            {
                f.ShowDialog(owner);
                return f.result < 0 ? buttons.Length - 1 : f.result;
            }
        }

        private ChoiceDialog(string text, string[] buttons)
        {
            Text = Ui.AppTitle;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = Ui.BaseFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16);

            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            layout.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(620, 0), Margin = new Padding(0, 0, 0, 16) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                Button b = Ui.Button(buttons[i], (s, e) => { result = index; Close(); }, i == 0 ? Ui.Blue : (Color?)null);
                row.Controls.Add(b);
                if (i == 0) AcceptButton = b;
            }
            layout.Controls.Add(row);
            Controls.Add(layout);
        }
    }

    internal sealed class SettingsForm : Form
    {
        private readonly AppSettings settings;
        private readonly TextBox txtArchive, txtInbox, txtTypes;
        private readonly NumericUpDown numQuality;
        private readonly ComboBox cmbDpi;
        private readonly CheckBox chkGray, chkKeep;

        public SettingsForm(AppSettings settings, bool clientActive)
        {
            this.settings = settings;
            Text = "الإعدادات";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = Ui.BaseFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(14);

            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Fill };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            txtArchive = new TextBox { Width = 460, Text = settings.ArchiveFolder, Enabled = !clientActive };
            AddRow(t, "مجلد الأرشيف (تُحفظ فيه ملفات الموكلين)", txtArchive,
                Ui.Button("اختيار…", (s, e) => Browse(txtArchive), null));
            if (clientActive)
            {
                var note = new Label { Text = "لا يمكن تغيير مجلد الأرشيف أثناء العمل على موكل. أنهِ الموكل أولًا.", AutoSize = true, ForeColor = Ui.Muted };
                t.Controls.Add(note);
                t.SetColumnSpan(note, 3);
            }

            txtInbox = new TextBox { Width = 460, Text = settings.InboxFolder };
            AddRow(t, "مجلد الوارد (يحفظ فيه برنامج السكانر الصور)", txtInbox,
                Ui.Button("اختيار…", (s, e) => Browse(txtInbox), null));

            numQuality = new NumericUpDown { Minimum = 50, Maximum = 95, Value = settings.JpegQuality, Width = 90 };
            AddRow(t, "جودة الصور داخل PDF (50–95)", numQuality, null);

            cmbDpi = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
            cmbDpi.Items.AddRange(new object[] { "150", "200", "300" });
            cmbDpi.SelectedItem = settings.ScanDpi.ToString();
            if (cmbDpi.SelectedIndex < 0) cmbDpi.SelectedIndex = 1;
            AddRow(t, "دقة المسح من زر «مسح» (DPI)", cmbDpi, null);

            chkGray = new CheckBox { Text = "حفظ الصفحات بالرمادي (الملف أصغر)", Checked = settings.Grayscale, AutoSize = true };
            t.Controls.Add(chkGray);
            t.SetColumnSpan(chkGray, 3);
            chkKeep = new CheckBox { Text = "الاحتفاظ بصور السكانر الأصلية داخل مجلد الموكل", Checked = settings.KeepOriginals, AutoSize = true };
            t.Controls.Add(chkKeep);
            t.SetColumnSpan(chkKeep, 3);

            txtTypes = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Width = 460,
                Height = 190,
                Text = string.Join(Environment.NewLine, settings.DocumentTypes),
            };
            AddRow(t, "أنواع المستندات (نوع في كل سطر)", txtTypes, null);

            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
            Button ok = Ui.Button("حفظ", (s, e) => SaveAndClose(), Ui.Blue);
            Button cancel = Ui.Button("إلغاء", (s, e) => Close(), null);
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            t.Controls.Add(buttons);
            t.SetColumnSpan(buttons, 3);
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.Add(t);
        }

        private static void AddRow(TableLayoutPanel t, string label, Control input, Control extra)
        {
            t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            t.Controls.Add(input);
            if (extra != null) t.Controls.Add(extra);
            else t.Controls.Add(new Label { AutoSize = true });
        }

        private void Browse(TextBox box)
        {
            using (var d = new FolderBrowserDialog { SelectedPath = box.Text, ShowNewFolderButton = true })
            {
                if (d.ShowDialog(this) == DialogResult.OK) box.Text = d.SelectedPath;
            }
        }

        private void SaveAndClose()
        {
            string archive = txtArchive.Text.Trim();
            string inbox = txtInbox.Text.Trim();
            if (archive.Length == 0 || inbox.Length == 0)
            {
                Msg.Warn(this, "اختر مجلد الأرشيف ومجلد الوارد.");
                return;
            }
            string a = Path.GetFullPath(archive).TrimEnd('\\') + "\\";
            string b = Path.GetFullPath(inbox).TrimEnd('\\') + "\\";
            if (a.StartsWith(b, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a, StringComparison.OrdinalIgnoreCase))
            {
                Msg.Warn(this, "يجب أن يكون مجلد الوارد منفصلًا عن مجلد الأرشيف (لا أحدهما داخل الآخر).");
                return;
            }
            var types = txtTypes.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList();
            if (types.Count == 0) types = AppSettings.DefaultDocumentTypes.ToList();

            settings.ArchiveFolder = archive;
            settings.InboxFolder = inbox;
            settings.JpegQuality = (int)numQuality.Value;
            settings.ScanDpi = int.Parse((string)cmbDpi.SelectedItem);
            settings.Grayscale = chkGray.Checked;
            settings.KeepOriginals = chkKeep.Checked;
            settings.DocumentTypes = types;
            try
            {
                Directory.CreateDirectory(archive);
                Directory.CreateDirectory(inbox);
                settings.Save();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "تعذّر حفظ الإعدادات: " + ex.Message);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
