using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WatheqScanner
{
    /// <summary>
    /// The scanning window. A session per client: start the client, scan each paper document (every image that lands in
    /// the inbox folder becomes a page), save it as one PDF, repeat, then finish the client and start the next.
    /// </summary>
    internal sealed class MainForm : Form
    {
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp" };
        public const string ExcludedFolderName = "_مستبعد";
        private const long WatheqUploadLimit = 100L * 1024 * 1024;
        private static readonly Size ThumbSize = new Size(150, 200);

        private readonly AppSettings settings;
        private ClientSession session;
        private readonly List<PageItem> pages = new List<PageItem>();
        private readonly Dictionary<PageItem, Bitmap> thumbs = new Dictionary<PageItem, Bitmap>();
        private readonly Dictionary<string, long> seenSizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Timer inboxTimer = new Timer { Interval = 1000 };
        private bool busy;

        private Label lblArchive, lblInbox, lblClientState, lblDocInfo;
        private TextBox txtClient, txtCase;
        private Button btnClient, btnScan, btnAddFiles, btnRotate, btnUp, btnDown, btnRemove, btnSave, btnDiscard, btnSettings;
        private LinkLabel lnkClientFolder;
        private ListBox lstSaved;
        private ComboBox cmbType;
        private DateTimePicker dtpDate;
        private ListView lvPages;
        private ImageList thumbList;
        private PictureBox preview;
        private SplitContainer mainSplit, pagesSplit;
        private ToolStripStatusLabel lblStatus;

        public MainForm(AppSettings settings)
        {
            this.settings = settings;
            Text = Ui.AppTitle;
            RightToLeft = RightToLeft.Yes;
            Font = Ui.BaseFont;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1300, 840);
            MinimumSize = new Size(1050, 680);
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;

            BuildUi();
            RefreshFolderLabels();
            UpdateState();
            SetStatus("جاهز. ابدأ بكتابة اسم الموكل.");

            Shown += (s, e) =>
            {
                FixSplits();
                txtClient.Focus();
            };
            Resize += (s, e) => FixSplits();
            inboxTimer.Tick += (s, e) => PollInbox();
            inboxTimer.Start();
        }

        // ------------------------------------------------------------------ layout

        private void BuildUi()
        {
            var status = new StatusStrip { RightToLeft = RightToLeft.Yes, SizingGrip = false };
            lblStatus = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleRight };
            status.Items.Add(lblStatus);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // folders bar
            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, BackColor = Ui.Panel, Padding = new Padding(6), WrapContents = true };
            lblArchive = Ui.Text("");
            lblInbox = Ui.Text("");
            btnSettings = Ui.Button("الإعدادات", (s, e) => ShowSettings());
            top.Controls.Add(lblArchive);
            top.Controls.Add(Link("فتح", () => OpenFolder(settings.ArchiveFolder)));
            top.Controls.Add(Ui.Text("   |   "));
            top.Controls.Add(lblInbox);
            top.Controls.Add(Link("فتح", () => OpenFolder(settings.InboxFolder)));
            top.Controls.Add(Ui.Text("   "));
            top.Controls.Add(btnSettings);
            root.Controls.Add(top, 0, 0);

            // with RightToLeft, SplitContainer puts Panel1 on the right: the client panel
            mainSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, FixedPanel = FixedPanel.Panel1, SplitterWidth = 6 };
            mainSplit.Panel1.Controls.Add(BuildClientPanel());
            mainSplit.Panel2.Controls.Add(BuildDocumentPanel());
            root.Controls.Add(mainSplit, 0, 1);

            Controls.Add(root);
            Controls.Add(status);
            root.BringToFront();
        }

        private Control BuildClientPanel()
        {
            var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(10), BackColor = Color.White };
            for (int i = 0; i < 6; i++) p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            p.Controls.Add(Ui.Header("الموكل"));
            p.Controls.Add(Ui.Text("اسم الموكل (يصير اسم مجلده):"));
            txtClient = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15f) };
            txtClient.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && session == null) { e.SuppressKeyPress = true; ToggleClient(); }
            };
            p.Controls.Add(txtClient);
            btnClient = Ui.Button("بدء الموكل", (s, e) => ToggleClient(), Ui.Blue);
            btnClient.Dock = DockStyle.Fill;
            btnClient.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            p.Controls.Add(btnClient);
            lblClientState = new Label { AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(3, 6, 3, 10), MaximumSize = new Size(380, 0) };
            p.Controls.Add(lblClientState);
            p.Controls.Add(Ui.Header("مستندات هذا الموكل"));
            lstSaved = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, RightToLeft = RightToLeft.Yes };
            lstSaved.DoubleClick += (s, e) => { if (lstSaved.SelectedItem is SavedDocument d) OpenFile(d.FullPath); };
            p.Controls.Add(lstSaved);
            lnkClientFolder = Link("فتح مجلد الموكل", () => { if (session != null) OpenFolder(session.Folder); });
            p.Controls.Add(lnkClientFolder);
            return p;
        }

        private Control BuildDocumentPanel()
        {
            var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(10) };
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            p.Controls.Add(Ui.Header("المستند الحالي"));

            var fields = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            fields.Controls.Add(Ui.Text("نوع المستند:"));
            cmbType = new ComboBox
            {
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                MaxDropDownItems = 15,
                Margin = new Padding(3, 4, 12, 3),
            };
            fields.Controls.Add(cmbType);
            fields.Controls.Add(Ui.Text("القضية (اختياري):"));
            txtCase = new TextBox { Width = 170, Margin = new Padding(3, 4, 12, 3) };
            fields.Controls.Add(txtCase);
            fields.Controls.Add(Ui.Text("تاريخ المستند:"));
            dtpDate = new DateTimePicker { Width = 160, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Margin = new Padding(3, 4, 3, 3) };
            fields.Controls.Add(dtpDate);
            p.Controls.Add(fields);

            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            btnScan = Ui.Button("مسح من السكانر  (F5)", (s, e) => ScanFromScanner(), Ui.Blue);
            btnAddFiles = Ui.Button("إضافة صور من ملف…", (s, e) => AddFilesFromDialog());
            btnRotate = Ui.Button("تدوير ↻", (s, e) => RotateSelected());
            btnUp = Ui.Button("تقديم الصفحة", (s, e) => MoveSelected(-1));
            btnDown = Ui.Button("تأخير الصفحة", (s, e) => MoveSelected(+1));
            btnRemove = Ui.Button("حذف الصفحة", (s, e) => RemoveSelected());
            tools.Controls.AddRange(new Control[] { btnScan, btnAddFiles, btnRotate, btnUp, btnDown, btnRemove });
            p.Controls.Add(tools);

            // 32-bit: the selected thumbnail is tinted smoothly instead of covered with a dotted pattern
            thumbList = new ImageList { ImageSize = ThumbSize, ColorDepth = ColorDepth.Depth32Bit };
            lvPages = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.LargeIcon,
                LargeImageList = thumbList,
                MultiSelect = false,
                HideSelection = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true, // page 1 on the right
                BackColor = Color.FromArgb(229, 231, 235),
            };
            lvPages.SelectedIndexChanged += (s, e) => { UpdatePreview(); UpdateState(); };
            lvPages.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) RemoveSelected(); };
            lvPages.DoubleClick += (s, e) => { PageItem pg = SelectedPage(); if (pg != null) OpenFile(pg.ImagePath); };
            preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(209, 213, 219) };

            // thumbnails on the right (Panel1, mirrored), preview on the left
            pagesSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = 6 };
            pagesSplit.Panel1.Controls.Add(lvPages);
            pagesSplit.Panel2.Controls.Add(preview);
            p.Controls.Add(pagesSplit);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            btnSave = Ui.Button("حفظ المستند PDF  (Ctrl+S)", (s, e) => SaveDocument(), Ui.Green);
            btnSave.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            btnDiscard = Ui.Button("إلغاء المستند", (s, e) => DiscardDocument(true));
            lblDocInfo = new Label { AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(12, 12, 3, 3) };
            bar.Controls.Add(btnSave);
            bar.Controls.Add(btnDiscard);
            bar.Controls.Add(lblDocInfo);
            p.Controls.Add(bar);
            return p;
        }

        private void FixSplits()
        {
            try
            {
                int clientWidth = Math.Max(340, Math.Min(440, mainSplit.Width / 4));
                if (mainSplit.Width > clientWidth + 400) mainSplit.SplitterDistance = clientWidth;
                if (pagesSplit.Width > 300) pagesSplit.SplitterDistance = (int)(pagesSplit.Width * 0.58);
            }
            catch (InvalidOperationException) { }
        }

        private LinkLabel Link(string text, Action onClick)
        {
            var l = new LinkLabel { Text = text, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            l.LinkClicked += (s, e) => onClick();
            return l;
        }

        // ------------------------------------------------------------------ state

        private void UpdateState()
        {
            bool active = session != null;
            bool hasPages = pages.Count > 0;
            int sel = lvPages.SelectedIndices.Count > 0 ? lvPages.SelectedIndices[0] : -1;

            txtClient.ReadOnly = active;
            btnClient.Text = active ? "إنهاء الموكل" : "بدء الموكل";
            btnClient.BackColor = active ? Ui.Red : Ui.Blue;
            cmbType.Enabled = txtCase.Enabled = dtpDate.Enabled = active;
            btnScan.Enabled = btnAddFiles.Enabled = active;
            btnSave.Enabled = active && hasPages;
            btnDiscard.Enabled = hasPages;
            btnRotate.Enabled = btnRemove.Enabled = sel >= 0;
            btnUp.Enabled = sel > 0;
            btnDown.Enabled = sel >= 0 && sel < pages.Count - 1;
            lnkClientFolder.Enabled = active;

            lblClientState.Text = active
                ? "يعمل الآن على: " + session.ClientName
                : "اكتب اسم الموكل ثم اضغط «بدء الموكل» أو Enter.";
            lblDocInfo.Text = hasPages
                ? Ui.Pages(pages.Count) + " في هذا المستند"
                : active ? "امسح أوراق المستند، وستظهر الصفحات هنا تلقائيًا." : "";
        }

        private void RefreshFolderLabels()
        {
            lblArchive.Text = "الأرشيف: " + Ui.Ltr(settings.ArchiveFolder);
            lblInbox.Text = "مجلد الوارد من السكانر: " + Ui.Ltr(settings.InboxFolder);
        }

        private void SetStatus(string text) => lblStatus.Text = DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture) + "  " + text;

        private void ReloadTypes()
        {
            string current = cmbType.Text;
            cmbType.Items.Clear();
            cmbType.Items.AddRange(settings.DocumentTypes.Cast<object>().ToArray());
            cmbType.Text = current;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5 && btnScan.Enabled) { ScanFromScanner(); return true; }
            if (keyData == (Keys.Control | Keys.S) && btnSave.Enabled) { SaveDocument(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ client

        private void ToggleClient()
        {
            if (session == null) StartClient();
            else FinishClient();
        }

        private void StartClient()
        {
            string name = ClientSession.NormalizeName(txtClient.Text);
            if (name.Length == 0)
            {
                Msg.Warn(this, "اكتب اسم الموكل أولًا.");
                txtClient.Focus();
                return;
            }
            busy = true;
            try
            {
                Directory.CreateDirectory(settings.ArchiveFolder);
                int existing = ClientSession.ExistingDocumentCount(settings.ArchiveFolder, name);
                if (existing >= 0)
                {
                    int choice = ChoiceDialog.Ask(this,
                        "يوجد في الأرشيف موكل بنفس الاسم «" + name + "» " +
                        (existing == 0 ? "وليس في ملفه مستندات بعد." : "وفي ملفه " + Ui.Documents(existing) + ".") + "\n\n" +
                        "إن كان هو نفس الموكل، أكمل في ملفه. وإن كان شخصًا آخر بنفس الاسم، عدّل الاسم وأضف ما يميّزه " +
                        "(اسم الجد أو المدينة مثلًا).",
                        "نفس الموكل: أكمل في ملفه", "شخص آخر: سأعدّل الاسم");
                    if (choice != 0)
                    {
                        txtClient.Focus();
                        txtClient.SelectAll();
                        return;
                    }
                }

                session = ClientSession.Open(settings.ArchiveFolder, name);
                txtClient.Text = session.ClientName;
                txtCase.Text = "";
                cmbType.Text = "";
                dtpDate.Checked = false;
                ReloadTypes();
                lstSaved.Items.Clear();
                foreach (SavedDocument d in session.Saved) lstSaved.Items.Add(d);
                SetStatus(existing >= 0 ? "استكمال الموكل: " + session.ClientName : "موكل جديد: " + session.ClientName);

                // images that reached the inbox before this client was started
                List<string> waiting = ReadyInboxFiles(ignoreStability: true);
                if (waiting.Count > 0)
                {
                    int choice = ChoiceDialog.Ask(this,
                        "وصلت إلى مجلد الوارد " + Ui.Images(waiting.Count) + " قبل بدء هذا الموكل.\n\nهل هي من أوراق «" + session.ClientName + "»؟",
                        "نعم، أضفها للمستند الحالي", "لا، انقلها إلى «_مستبعد»");
                    if (choice == 0) AddPages(waiting);
                    else foreach (string f in waiting) MoveToExcluded(f);
                }
            }
            catch (Exception ex)
            {
                session = null;
                Msg.Error(this, "تعذّر بدء الموكل: " + ex.Message);
            }
            finally
            {
                busy = false;
                UpdateState();
            }
            if (session != null) cmbType.Focus();
        }

        private void FinishClient()
        {
            if (session == null) return;
            if (pages.Count > 0)
            {
                int choice = ChoiceDialog.Ask(this,
                    "المستند الحالي (" + Ui.Pages(pages.Count) + ") لم يُحفظ بعد.",
                    "احفظه ثم أنهِ الموكل", "احذف صفحاته وأنهِ الموكل", "تراجع");
                if (choice == 2) return;
                if (choice == 0 && !SaveDocument()) return;
                if (choice == 1) DiscardDocument(false);
            }
            string summary = "انتهى الموكل «" + session.ClientName + "»: " + Ui.Documents(session.Saved.Count) + "، " + Ui.Pages(session.TotalPages) + ".";
            session = null;
            txtClient.Text = "";
            txtCase.Text = "";
            cmbType.Text = "";
            lstSaved.Items.Clear();
            ClearPreview();
            UpdateState();
            SetStatus(summary + "  اكتب اسم الموكل التالي.");
            txtClient.Focus();
        }

        // ------------------------------------------------------------------ inbox

        private static bool IsImage(string path) =>
            ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        /// <summary>Images in the inbox that are complete (the scanner finished writing them) and not yet pages.</summary>
        private List<string> ReadyInboxFiles(bool ignoreStability)
        {
            var ready = new List<string>();
            string inbox = settings.InboxFolder;
            try { Directory.CreateDirectory(inbox); }
            catch { return ready; }

            var inDocument = new HashSet<string>(pages.Select(p => p.ImagePath), StringComparer.OrdinalIgnoreCase);
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in Directory.GetFiles(inbox))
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

        private void PollInbox()
        {
            if (busy) return;
            busy = true;
            try
            {
                List<string> ready = ReadyInboxFiles(ignoreStability: false);
                if (ready.Count == 0) return;
                if (session == null)
                {
                    SetStatus("في مجلد الوارد " + Ui.Images(ready.Count) + " تنتظر بدء موكل.");
                    return;
                }
                AddPages(ready);
            }
            catch (Exception ex)
            {
                SetStatus("خطأ في قراءة مجلد الوارد: " + ex.Message);
            }
            finally
            {
                busy = false;
            }
        }

        private void AddPages(IEnumerable<string> files)
        {
            int added = 0;
            foreach (string f in files)
            {
                int frames;
                try { frames = PdfBuilder.CountFrames(f); }
                catch
                {
                    MoveToExcluded(f);
                    SetStatus("ملف تالف أو ليس صورة، نُقل إلى «_مستبعد»: " + Path.GetFileName(f));
                    continue;
                }
                for (int k = 0; k < frames; k++)
                {
                    var page = new PageItem { ImagePath = f, Frame = k };
                    pages.Add(page);
                    thumbs[page] = MakeThumb(page);
                    added++;
                }
            }
            if (added == 0) return;
            RefreshPageList(pages.Count - 1);
            SetStatus("أُضيفت " + Ui.Pages(added) + ". المستند الآن " + Ui.Pages(pages.Count) + ".");
        }

        private void MoveToExcluded(string path)
        {
            try
            {
                string dir = Path.Combine(settings.InboxFolder, ExcludedFolderName);
                Directory.CreateDirectory(dir);
                string dest = Path.Combine(dir, Path.GetFileName(path));
                for (int k = 2; File.Exists(dest); k++)
                    dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(path) + " (" + k + ")" + Path.GetExtension(path));
                File.Move(path, dest);
            }
            catch
            {
                ignored.Add(path); // cannot move it: at least never pick it up again
            }
        }

        // ------------------------------------------------------------------ scanning

        private void ScanFromScanner()
        {
            if (session == null) return;
            busy = true;
            int count = 0;
            try
            {
                Cursor = Cursors.WaitCursor;
                count = WiaScanner.Scan(settings.InboxFolder, settings);
                settings.Save();
            }
            catch (ScannerException ex)
            {
                Msg.Warn(this, ex.Message + "\n\nمجلد الوارد: " + settings.InboxFolder);
            }
            catch (Exception ex)
            {
                Msg.Error(this,
                    "تعذّر المسح من السكانر: " + ex.Message + "\n\n" +
                    "يمكنك المسح من برنامج السكانر نفسه وحفظ الصور في مجلد الوارد، وسيلتقطها البرنامج تلقائيًا:\n" + settings.InboxFolder);
            }
            finally
            {
                Cursor = Cursors.Default;
                busy = false;
            }
            if (count > 0)
            {
                busy = true;
                try { AddPages(ReadyInboxFiles(ignoreStability: true)); }
                finally { busy = false; }
            }
        }

        private void AddFilesFromDialog()
        {
            if (session == null) return;
            using (var d = new OpenFileDialog
            {
                Title = "اختر صور الصفحات بالترتيب",
                Filter = "صور (*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp)|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp",
                Multiselect = true,
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                // copied into the inbox (the originals stay where they are), in name order
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                List<string> chosen = d.FileNames.OrderBy(f => Path.GetFileName(f), NaturalComparer.Instance).ToList();
                busy = true;
                var copies = new List<string>();
                try
                {
                    Directory.CreateDirectory(settings.InboxFolder);
                    for (int i = 0; i < chosen.Count; i++)
                    {
                        string dest = Path.Combine(settings.InboxFolder,
                            "file_" + stamp + "_" + (i + 1).ToString("000", CultureInfo.InvariantCulture) + "_" + Path.GetFileName(chosen[i]));
                        File.Copy(chosen[i], dest, false);
                        copies.Add(dest);
                    }
                    AddPages(copies);
                }
                catch (Exception ex)
                {
                    Msg.Error(this, "تعذّر إضافة الصور: " + ex.Message);
                }
                finally
                {
                    busy = false;
                }
            }
        }

        // ------------------------------------------------------------------ pages

        private PageItem SelectedPage() =>
            lvPages.SelectedItems.Count > 0 ? (PageItem)lvPages.SelectedItems[0].Tag : null;

        private void RefreshPageList(int select)
        {
            lvPages.BeginUpdate();
            lvPages.Items.Clear();
            thumbList.Images.Clear();
            for (int i = 0; i < pages.Count; i++)
            {
                thumbList.Images.Add(thumbs[pages[i]]);
                lvPages.Items.Add(new ListViewItem("صفحة " + (i + 1), i) { Tag = pages[i] });
            }
            lvPages.EndUpdate();
            if (select >= 0 && select < pages.Count)
            {
                lvPages.Items[select].Selected = true;
                lvPages.Items[select].Focused = true;
                lvPages.EnsureVisible(select);
            }
            else
            {
                ClearPreview();
            }
            UpdateState();
        }

        private Bitmap MakeThumb(PageItem page)
        {
            var canvas = new Bitmap(ThumbSize.Width, ThumbSize.Height);
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.FromArgb(229, 231, 235));
                try
                {
                    using (Bitmap small = RenderScaled(page, ThumbSize.Width - 8, ThumbSize.Height - 8))
                    {
                        int x = (ThumbSize.Width - small.Width) / 2, y = (ThumbSize.Height - small.Height) / 2;
                        g.FillRectangle(Brushes.Gray, x + 2, y + 2, small.Width, small.Height);
                        g.DrawImage(small, x, y, small.Width, small.Height);
                    }
                }
                catch
                {
                    g.DrawString("؟", Ui.HeaderFont, Brushes.Red, 60, 80);
                }
            }
            // the page list is mirrored (RightToLeftLayout, so page 1 is on the right), which mirrors its images too:
            // flip the thumbnail here so it shows the right way round
            canvas.RotateFlip(RotateFlipType.RotateNoneFlipX);
            return canvas;
        }

        /// <summary>The page with its rotation, scaled to fit the box (for thumbnails and the preview).</summary>
        private static Bitmap RenderScaled(PageItem page, int maxW, int maxH)
        {
            using (Image src = PdfBuilder.LoadImage(page.ImagePath))
            {
                if (page.Frame > 0) src.SelectActiveFrame(System.Drawing.Imaging.FrameDimension.Page, page.Frame);
                bool sideways = page.Rotation == 90 || page.Rotation == 270;
                int boxW = sideways ? maxH : maxW, boxH = sideways ? maxW : maxH;
                double scale = Math.Min(1.0, Math.Min(boxW / (double)src.Width, boxH / (double)src.Height));
                int w = Math.Max(1, (int)(src.Width * scale)), h = Math.Max(1, (int)(src.Height * scale));
                var bmp = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(src, 0, 0, w, h);
                }
                if (page.Rotation == 90) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
                else if (page.Rotation == 180) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone);
                else if (page.Rotation == 270) bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
                return bmp;
            }
        }

        private void UpdatePreview()
        {
            PageItem page = SelectedPage();
            if (page == null) return;
            try
            {
                Bitmap big = RenderScaled(page, 1600, 1600);
                Image old = preview.Image;
                preview.Image = big;
                old?.Dispose();
            }
            catch (Exception ex)
            {
                SetStatus("تعذّر عرض الصفحة: " + ex.Message);
            }
        }

        private void ClearPreview()
        {
            Image old = preview.Image;
            preview.Image = null;
            old?.Dispose();
        }

        private void RotateSelected()
        {
            PageItem page = SelectedPage();
            if (page == null) return;
            page.Rotation = (page.Rotation + 90) % 360;
            thumbs[page].Dispose();
            thumbs[page] = MakeThumb(page);
            RefreshPageList(pages.IndexOf(page));
        }

        private void MoveSelected(int delta)
        {
            PageItem page = SelectedPage();
            if (page == null) return;
            int i = pages.IndexOf(page), j = i + delta;
            if (j < 0 || j >= pages.Count) return;
            pages[i] = pages[j];
            pages[j] = page;
            RefreshPageList(j);
        }

        private void RemoveSelected()
        {
            PageItem page = SelectedPage();
            if (page == null) return;
            int i = pages.IndexOf(page);
            pages.Remove(page);
            thumbs[page].Dispose();
            thumbs.Remove(page);
            if (!pages.Any(p => string.Equals(p.ImagePath, page.ImagePath, StringComparison.OrdinalIgnoreCase)))
                MoveToExcluded(page.ImagePath);
            RefreshPageList(Math.Min(i, pages.Count - 1));
            SetStatus("حُذفت الصفحة (صورتها في «_مستبعد» داخل مجلد الوارد).");
        }

        private void ClearPages()
        {
            foreach (Bitmap b in thumbs.Values) b.Dispose();
            thumbs.Clear();
            pages.Clear();
            RefreshPageList(-1);
        }

        // ------------------------------------------------------------------ documents

        private bool SaveDocument()
        {
            if (session == null || pages.Count == 0) return false;
            string type = ClientSession.NormalizeName(cmbType.Text);
            if (type.Length == 0)
            {
                Msg.Warn(this, "اختر نوع المستند قبل الحفظ (توكيل، صحيفة دعوى، حكم…).");
                cmbType.Focus();
                cmbType.DroppedDown = true;
                return false;
            }
            busy = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                SavedDocument doc = session.SaveDocument(pages.ToList(), type, txtCase.Text,
                    dtpDate.Checked ? dtpDate.Value.Date : (DateTime?)null, settings);
                if (settings.RememberType(type))
                {
                    settings.Save();
                    ReloadTypes();
                }
                foreach (string w in doc.Warnings)
                {
                    // an image that could not be moved stays in the inbox: never take it as a page again
                    string path = w.Substring(0, w.IndexOf(": ", StringComparison.Ordinal));
                    ignored.Add(path);
                }
                ClearPages();
                lstSaved.Items.Add(doc);
                lstSaved.SelectedItem = doc;
                cmbType.Text = "";
                dtpDate.Checked = false;
                SetStatus("حُفظ: " + doc.RelativePath + " (" + Ui.Pages(doc.Pages) + "). امسح المستند التالي.");

                long size = new FileInfo(doc.FullPath).Length;
                if (size > WatheqUploadLimit)
                    Msg.Warn(this, "حجم الملف " + (size / (1024 * 1024)) + " ميغابايت، أكبر من حد الرفع في وثّق (100 ميغابايت).\n" +
                                   "قسّم المستند إلى ملفين، أو فعّل «الرمادي» أو اخفض الجودة من الإعدادات.");
                if (doc.Warnings.Count > 0)
                    Msg.Warn(this, "حُفظ المستند، لكن تعذّر نقل بعض الصور الأصلية:\n" + string.Join("\n", doc.Warnings));
                return true;
            }
            catch (Exception ex)
            {
                Msg.Error(this, "تعذّر حفظ المستند: " + ex.Message);
                return false;
            }
            finally
            {
                Cursor = Cursors.Default;
                busy = false;
                UpdateState();
            }
        }

        private void DiscardDocument(bool confirm)
        {
            if (pages.Count == 0) return;
            if (confirm && ChoiceDialog.Ask(this,
                    "حذف كل صفحات المستند الحالي (" + Ui.Pages(pages.Count) + ")؟\n\nالصور لا تُمسح نهائيًا: تُنقل إلى مجلد «_مستبعد» داخل مجلد الوارد.",
                    "احذف الصفحات", "تراجع") != 0) return;
            foreach (string f in pages.Select(p => p.ImagePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList()) MoveToExcluded(f);
            ClearPages();
            SetStatus("أُلغي المستند.");
        }

        // ------------------------------------------------------------------ misc

        private void ShowSettings()
        {
            using (var f = new SettingsForm(settings, session != null))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            RefreshFolderLabels();
            ReloadTypes();
            SetStatus("حُفظت الإعدادات.");
        }

        private void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex) { Msg.Error(this, ex.Message); }
        }

        private void OpenFile(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { Msg.Error(this, ex.Message); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (pages.Count > 0 && e.CloseReason == CloseReason.UserClosing)
            {
                int choice = ChoiceDialog.Ask(this,
                    "المستند الحالي (" + Ui.Pages(pages.Count) + ") لم يُحفظ بعد.",
                    "احفظه ثم اخرج", "اخرج دون حفظ (تبقى الصور في مجلد الوارد)", "تراجع");
                if (choice == 2 || (choice == 0 && !SaveDocument()))
                {
                    e.Cancel = true;
                    return;
                }
            }
            inboxTimer.Stop();
            base.OnFormClosing(e);
        }

        // ------------------------------------------------------------------ for the self-test snapshot

        internal void DemoStart(string clientName, string caseText)
        {
            txtClient.Text = clientName;
            session = ClientSession.Open(settings.ArchiveFolder, clientName);
            ReloadTypes();
            foreach (SavedDocument d in session.Saved) lstSaved.Items.Add(d);
            txtCase.Text = caseText;
            UpdateState();
        }

        internal void DemoAddPages(IEnumerable<string> files, string type)
        {
            AddPages(files);
            cmbType.Text = type;
            UpdateState();
        }

        internal bool DemoSave(string type)
        {
            cmbType.Text = type;
            return SaveDocument();
        }

        internal int DemoPageCount => pages.Count;

        internal string DemoPageFiles => string.Join("|", pages.Select(p => Path.GetFileName(p.ImagePath)));

        internal void DemoLayout()
        {
            WindowState = FormWindowState.Normal;
            FixSplits();
        }
    }
}
