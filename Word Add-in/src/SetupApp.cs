using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BijoyUnicodeSetup
{
    internal static class Program
    {
        private const string ProgId = "BijoyUnicodeAddin.Connect";
        private const string Clsid = "{A8F3C210-6E4B-4B9E-9A1D-2F4C8E71B001}";
        private const string NetCategoryGuid = "{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}";
        private const string ResourceName = "BijoyUnicodeAddin.dll";

        internal static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BijoyUnicodeAddin");
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                string arg = args[0].Trim().ToLowerInvariant();
                if (arg == "/install" || arg == "-install")
                {
                    Install(DefaultInstallDir, "SolaimanLipi", null);
                    return 0;
                }
                if (arg == "/uninstall" || arg == "-uninstall")
                {
                    Uninstall(DefaultInstallDir, null);
                    return 0;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var langDlg = new LanguageDialog())
            {
                if (langDlg.ShowDialog() != DialogResult.OK) return 0;
                Application.Run(new NsisSetupForm(langDlg.SelectedLanguage == "Bangla"));
            }
            return 0;
        }

        internal static bool IsInstalled(string installDir)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Office\Word\Addins\" + ProgId))
            {
                return key != null && File.Exists(Path.Combine(installDir, "BijoyUnicodeAddin.dll"));
            }
        }

        internal static void Install(string installDir, string preferredFont, Action<int, string> onProgress)
        {
            if (onProgress != null) onProgress(15, "Creating folder: " + installDir);
            Directory.CreateDirectory(installDir);

            string dllPath = Path.Combine(installDir, "BijoyUnicodeAddin.dll");
            foreach (var oldFile in Directory.GetFiles(installDir, "*.old*"))
            {
                try { File.Delete(oldFile); } catch { }
            }

            if (File.Exists(dllPath))
            {
                try { File.Delete(dllPath); }
                catch { File.Move(dllPath, dllPath + ".old." + DateTime.Now.ToString("yyyyMMddHHmmss")); }
            }

            if (onProgress != null) onProgress(45, "Extracting BijoyUnicodeAddin.dll (78,500+ Bangla Dictionary)...");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new InvalidOperationException("Embedded add-in resource not found.");
                using (var fs = new FileStream(dllPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }
            }

            if (onProgress != null) onProgress(70, "Registering Word COM Add-in...");
            var asmName = AssemblyName.GetAssemblyName(dllPath);
            string codeBase = "file:///" + dllPath.Replace('\\', '/');
            string verStr = asmName.Version != null ? asmName.Version.ToString() : "0.0.0.0";

            using (var kProg = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ProgId))
            {
                kProg.SetValue(null, ProgId);
                using (var kClsid = kProg.CreateSubKey("CLSID")) { kClsid.SetValue(null, Clsid); }
            }

            RegisterClsid(@"Software\Classes\CLSID\" + Clsid, asmName.FullName, verStr, codeBase);
            RegisterClsid(@"Software\Classes\WOW6432Node\CLSID\" + Clsid, asmName.FullName, verStr, codeBase);

            if (onProgress != null) onProgress(85, "Installing SolaimanLipi & SutonnyMJ fonts...");
            LipiProCommon.FontInstaller.EnsureBundledFontsInstalled();

            if (onProgress != null) onProgress(94, "Saving Microsoft Word preferences...");
            using (var kAddin = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Office\Word\Addins\" + ProgId))
            {
                kAddin.SetValue("Description", "LipiPro: Right-click Convert & Bangla Tools");
                kAddin.SetValue("FriendlyName", "LipiPro Word Suite");
                kAddin.SetValue("LoadBehavior", 3, RegistryValueKind.DWord);
                kAddin.SetValue("PreferredUnicodeFont", string.IsNullOrEmpty(preferredFont) ? "SolaimanLipi" : preferredFont);
            }

            if (onProgress != null) onProgress(100, "Completed.");
        }

        private static void RegisterClsid(string basePath, string assemblyFullName, string version, string codeBase)
        {
            using (var kClsid = Registry.CurrentUser.CreateSubKey(basePath))
            {
                kClsid.SetValue(null, ProgId);
                using (var kInproc = kClsid.CreateSubKey("InprocServer32"))
                {
                    kInproc.SetValue(null, "mscoree.dll");
                    kInproc.SetValue("ThreadingModel", "Both");
                    kInproc.SetValue("Class", ProgId);
                    kInproc.SetValue("Assembly", assemblyFullName);
                    kInproc.SetValue("RuntimeVersion", "v4.0.30319");
                    kInproc.SetValue("CodeBase", codeBase);
                    using (var kVer = kInproc.CreateSubKey(version))
                    {
                        kVer.SetValue("Class", ProgId);
                        kVer.SetValue("Assembly", assemblyFullName);
                        kVer.SetValue("RuntimeVersion", "v4.0.30319");
                        kVer.SetValue("CodeBase", codeBase);
                    }
                }
                using (var kProg = kClsid.CreateSubKey("ProgId")) { kProg.SetValue(null, ProgId); }
                kClsid.CreateSubKey(@"Implemented Categories\" + NetCategoryGuid).Close();
            }
        }

        internal static void Uninstall(string installDir, Action<int, string> onProgress)
        {
            if (onProgress != null) onProgress(40, "Unregistering Word Add-in...");
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Office\Word\Addins\" + ProgId, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + ProgId, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\CLSID\" + Clsid, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\WOW6432Node\CLSID\" + Clsid, false);

            if (onProgress != null) onProgress(80, "Removing files...");
            if (Directory.Exists(installDir))
            {
                try { Directory.Delete(installDir, true); } catch { }
            }
            if (onProgress != null) onProgress(100, "Uninstalled.");
        }

        internal static Icon ExtractExeIcon()
        {
            try
            {
                var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) return ico;
            }
            catch { }
            return SystemIcons.Application;
        }
    }

    internal sealed class LanguageDialog : Form
    {
        private readonly ComboBox _cmb;
        public string SelectedLanguage { get { return _cmb.SelectedItem != null ? _cmb.SelectedItem.ToString() : "English"; } }

        public LanguageDialog()
        {
            Text = "Installer Language";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(340, 140);
            Font = new Font("Segoe UI", 9f);
            Icon = Program.ExtractExeIcon();

            var pic = new Panel { Location = new Point(16, 18), Size = new Size(36, 36) };
            pic.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("lipipro_logo.png"))
                {
                    if (st != null) using (var img = Image.FromStream(st)) e.Graphics.DrawImage(img, pic.ClientRectangle);
                }
            };

            var lbl = new Label { Text = "Please select a language.", Location = new Point(66, 20), Size = new Size(250, 22) };
            _cmb = new ComboBox { Location = new Point(66, 52), Size = new Size(250, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmb.Items.AddRange(new object[] { "English", "Bangla" });
            _cmb.SelectedIndex = 0;

            var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(150, 96), Size = new Size(80, 26) };
            var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(236, 96), Size = new Size(80, 26) };
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[] { pic, lbl, _cmb, btnOk, btnCancel });
        }
    }

    internal sealed class NsisSetupForm : Form
    {
        private readonly bool _bn;
        private int _step = 0; // 0=Welcome, 1=License, 2=Location, 3=Installing, 4=Finish

        private readonly Panel _topHeader;
        private readonly Label _hdrTitle, _hdrSub;
        private readonly Panel _leftGraphic;
        private readonly Panel _contentArea;
        private readonly Button _btnBack, _btnNext, _btnCancel;

        private Panel _pWelcome, _pLicense, _pLocation, _pInstall, _pFinish;
        private CheckBox _chkAccept;
        private TextBox _txtPath;
        private ComboBox _cmbFont;
        private ProgressBar _progBar;
        private ListBox _lstLog;
        private CheckBox _chkLaunchWord;

        public NsisSetupForm(bool bangla)
        {
            _bn = bangla;
            Text = "LipiPro Word Suite v2.0";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 390);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(240, 240, 240);
            Icon = Program.ExtractExeIcon();

            // Top Header (for steps 1, 2, 3)
            _topHeader = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White };
            var hdrLeftBox = new Panel { Location = new Point(0, 0), Size = new Size(146, 57), BackColor = Color.FromArgb(0, 114, 198) };
            hdrLeftBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("lipipro_logo.png"))
                {
                    if (st != null) using (var img = Image.FromStream(st)) e.Graphics.DrawImage(img, new Rectangle(12, 8, 40, 40));
                }
            };
            _hdrTitle = new Label { Location = new Point(158, 9), Size = new Size(346, 20), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            _hdrSub = new Label { Location = new Point(170, 30), Size = new Size(334, 20), ForeColor = Color.FromArgb(64, 64, 64) };
            var hdrLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(180, 180, 180) };
            _topHeader.Controls.AddRange(new Control[] { hdrLeftBox, _hdrTitle, _hdrSub, hdrLine });

            // Footer
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.FromArgb(240, 240, 240) };
            var ftrLine = new Label { Location = new Point(14, 0), Size = new Size(210, 18), Text = "LipiPro Word Suite v2.0", ForeColor = Color.Gray, Font = new Font("Segoe UI", 8f) };
            var divLine = new Panel { Location = new Point(226, 8), Size = new Size(280, 1), BackColor = Color.FromArgb(190, 190, 190) };
            _btnBack = new Button { Text = "< Back", Location = new Point(248, 12), Size = new Size(80, 25) };
            _btnBack.Click += (s, e) => { if (_step == 1 || _step == 2) ShowStep(_step - 1); };
            _btnNext = new Button { Text = "Next >", Location = new Point(332, 12), Size = new Size(84, 25) };
            _btnNext.Click += OnNext;
            _btnCancel = new Button { Text = "Cancel", Location = new Point(426, 12), Size = new Size(80, 25) };
            _btnCancel.Click += (s, e) => Close();
            footer.Controls.AddRange(new Control[] { ftrLine, divLine, _btnBack, _btnNext, _btnCancel });

            // Left Graphic Panel (for Welcome & Finish, NSIS Modern UI style)
            _leftGraphic = new Panel { Dock = DockStyle.Left, Width = 164, BackColor = Color.FromArgb(88, 66, 124) };
            _leftGraphic.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("lipipro_logo.png"))
                {
                    if (st != null) using (var img = Image.FromStream(st)) e.Graphics.DrawImage(img, new Rectangle(46, 28, 72, 72));
                }
                // Classic white laptop/download arrow graphic
                using (var pen = new Pen(Color.White, 3f))
                {
                    e.Graphics.DrawRectangle(pen, 26, 150, 112, 76);
                    e.Graphics.DrawLine(pen, 14, 232, 150, 232);
                }
                using (var br = new SolidBrush(Color.White))
                {
                    e.Graphics.FillRectangle(br, 74, 124, 16, 48);
                    e.Graphics.FillPolygon(br, new[] { new Point(60, 170), new Point(104, 170), new Point(82, 198) });
                }
            };

            _contentArea = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 240, 240) };
            BuildPages();

            Controls.Add(_contentArea);
            Controls.Add(_leftGraphic);
            Controls.Add(_topHeader);
            Controls.Add(footer);

            ShowStep(0);
        }

        private void BuildPages()
        {
            // 0: Welcome (white right panel)
            _pWelcome = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18) };
            var wt = new Label
            {
                Text = _bn ? "LipiPro সেটআপে স্বাগতম" : "Welcome to LipiPro Setup",
                Location = new Point(18, 20),
                Size = new Size(320, 42),
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold)
            };
            var wb = new Label
            {
                Text = _bn
                    ? "এই উইজার্ডটি আপনার Microsoft Word-এ LipiPro বাংলা কনভার্টার, বানান চেকার এবং SolaimanLipi ও SutonnyMJ ফন্ট ইনস্টল করবে।\n\nএগিয়ে যেতে Next বাটনে ক্লিক করুন।"
                    : "Setup will guide you through the installation of LipiPro.\n\nIt includes Right-Click Unicode <-> Classic Converter, 78,500+ word Bangla Spell Checker, and SolaimanLipi / SutonnyMJ fonts.\n\nClick Next to continue.",
                Location = new Point(18, 72),
                Size = new Size(318, 200)
            };
            _pWelcome.Controls.AddRange(new Control[] { wt, wb });

            // 1: License Agreement
            _pLicense = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            var lPrompt = new Label { Text = "Press Page Down to see the rest of the agreement.", Location = new Point(16, 12), Size = new Size(480, 18) };
            string licText = "GNU GENERAL PUBLIC LICENSE Version 3";
            using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE.txt"))
            {
                if (st != null) using (var sr = new StreamReader(st)) licText = sr.ReadToEnd();
            }
            var txtLic = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(16, 36),
                Size = new Size(488, 174),
                BackColor = Color.White,
                Font = new Font("Consolas", 8.5f),
                Text = licText.Replace("\n", "\r\n")
            };
            var lNote = new Label
            {
                Text = "If you accept the terms of the agreement, click I Agree to continue. You must accept the agreement to install LipiPro.",
                Location = new Point(16, 218),
                Size = new Size(488, 32)
            };
            _chkAccept = new CheckBox
            {
                Text = "I accept the terms of the License Agreement",
                Location = new Point(16, 254),
                Size = new Size(360, 22)
            };
            _chkAccept.CheckedChanged += (s, e) => { if (_step == 1) _btnNext.Enabled = _chkAccept.Checked; };
            _pLicense.Controls.AddRange(new Control[] { lPrompt, txtLic, lNote, _chkAccept });

            // 2: Choose Install Location
            _pLocation = new Panel { Dock = DockStyle.Fill };
            var locDesc = new Label
            {
                Text = "Setup will install LipiPro in the following folder. To install in a different folder, click Browse and select another folder. Click Install to start.",
                Location = new Point(16, 16),
                Size = new Size(488, 36)
            };
            var grpFolder = new GroupBox { Text = "Destination Folder", Location = new Point(16, 66), Size = new Size(488, 66) };
            _txtPath = new TextBox { Text = Program.DefaultInstallDir, Location = new Point(14, 26), Size = new Size(370, 24) };
            var btnBrowse = new Button { Text = "Browse...", Location = new Point(392, 25), Size = new Size(82, 25) };
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = _txtPath.Text })
                {
                    if (fbd.ShowDialog() == DialogResult.OK) _txtPath.Text = fbd.SelectedPath;
                }
            };
            grpFolder.Controls.AddRange(new Control[] { _txtPath, btnBrowse });

            var lblFont = new Label { Text = "Default Unicode Font:", Location = new Point(16, 148), Size = new Size(140, 22) };
            _cmbFont = new ComboBox { Location = new Point(160, 145), Size = new Size(180, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbFont.Items.AddRange(new object[] { "SolaimanLipi", "Nikosh", "Kalpurush", "Vrinda" });
            _cmbFont.SelectedIndex = 0;

            string avail = "N/A";
            try
            {
                var di = new DriveInfo(Path.GetPathRoot(_txtPath.Text));
                avail = string.Format("{0:N1} GB", di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0));
            }
            catch { }
            var lblSpace = new Label
            {
                Text = "Space required: 1.5 MB\r\nSpace available: " + avail,
                Location = new Point(16, 192),
                Size = new Size(300, 38)
            };
            _pLocation.Controls.AddRange(new Control[] { locDesc, grpFolder, lblFont, _cmbFont, lblSpace });

            // 3: Installing
            _pInstall = new Panel { Dock = DockStyle.Fill };
            _progBar = new ProgressBar { Location = new Point(16, 22), Size = new Size(488, 22), Minimum = 0, Maximum = 100 };
            _lstLog = new ListBox { Location = new Point(16, 56), Size = new Size(488, 200), BackColor = Color.White };
            _pInstall.Controls.AddRange(new Control[] { _progBar, _lstLog });

            // 4: Finish
            _pFinish = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var ft = new Label
            {
                Text = _bn ? "LipiPro ইনস্টল সম্পন্ন হয়েছে" : "Completing LipiPro Setup",
                Location = new Point(18, 20),
                Size = new Size(320, 42),
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold)
            };
            var fb = new Label
            {
                Text = "LipiPro has been installed on your computer.\n\nOpen Microsoft Word, select any text, and Right-Click -> Convert.\n\nClick Finish to close Setup.",
                Location = new Point(18, 72),
                Size = new Size(318, 120)
            };
            _chkLaunchWord = new CheckBox { Text = "Run Microsoft Word", Location = new Point(18, 204), Size = new Size(240, 22), Checked = true };
            _pFinish.Controls.AddRange(new Control[] { ft, fb, _chkLaunchWord });

            _contentArea.Controls.AddRange(new Control[] { _pWelcome, _pLicense, _pLocation, _pInstall, _pFinish });
        }

        private void ShowStep(int step)
        {
            _step = step;
            bool isWelcomeOrFinish = (step == 0 || step == 4);
            _topHeader.Visible = !isWelcomeOrFinish;
            _leftGraphic.Visible = isWelcomeOrFinish;

            _pWelcome.Visible = (step == 0);
            _pLicense.Visible = (step == 1);
            _pLocation.Visible = (step == 2);
            _pInstall.Visible = (step == 3);
            _pFinish.Visible = (step == 4);

            if (step == 0)
            {
                _btnBack.Visible = false;
                _btnNext.Enabled = true;
                _btnNext.Text = "Next >";
                _btnCancel.Enabled = true;
            }
            else if (step == 1)
            {
                _hdrTitle.Text = "License Agreement";
                _hdrSub.Text = "Please review the license terms before installing LipiPro.";
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Enabled = _chkAccept.Checked;
                _btnNext.Text = "Next >";
                _btnCancel.Enabled = true;
            }
            else if (step == 2)
            {
                _hdrTitle.Text = "Choose Install Location";
                _hdrSub.Text = "Choose the folder in which to install LipiPro.";
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Enabled = true;
                _btnNext.Text = "Install";
                _btnCancel.Enabled = true;
            }
            else if (step == 3)
            {
                _hdrTitle.Text = "Installing";
                _hdrSub.Text = "Please wait while LipiPro is being installed.";
                _btnBack.Visible = true;
                _btnBack.Enabled = false;
                _btnNext.Enabled = false;
                _btnCancel.Enabled = false;
            }
            else if (step == 4)
            {
                _btnBack.Visible = false;
                _btnNext.Enabled = true;
                _btnNext.Text = "Finish";
                _btnCancel.Enabled = false;
            }
        }

        private void OnNext(object sender, EventArgs e)
        {
            if (_step == 0 || _step == 1)
            {
                ShowStep(_step + 1);
            }
            else if (_step == 2)
            {
                string dir = string.IsNullOrWhiteSpace(_txtPath.Text) ? Program.DefaultInstallDir : _txtPath.Text.Trim();
                string font = _cmbFont.SelectedItem != null ? _cmbFont.SelectedItem.ToString() : "SolaimanLipi";
                ShowStep(3);
                _lstLog.Items.Clear();
                Application.DoEvents();

                try
                {
                    Program.Install(dir, font, (pct, msg) =>
                    {
                        _progBar.Value = Math.Min(100, Math.Max(0, pct));
                        _lstLog.Items.Add(msg);
                        _lstLog.TopIndex = _lstLog.Items.Count - 1;
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(150);
                    });
                    ShowStep(4);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Install error: " + ex.Message, "LipiPro Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ShowStep(2);
                }
            }
            else if (_step == 4)
            {
                if (_chkLaunchWord.Checked)
                {
                    try { Process.Start("winword.exe"); } catch { }
                }
                Close();
            }
        }
    }
}
