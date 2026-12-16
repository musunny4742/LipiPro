using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LipiProKeyboardSetup
{
    internal static class Program
    {
        private const string AppName = "LipiPro";
        private const string ExeResourceName = "LipiPro.exe";

        internal static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "LipiPro");
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                string arg = args[0].Trim().ToLowerInvariant();
                if (arg == "/uninstall" || arg == "-uninstall")
                {
                    Uninstall(DefaultInstallDir);
                    MessageBox.Show("LipiPro has been uninstalled.", "LipiPro Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        internal static void Install(string installDir, bool desktopShortcut, bool runAtStartup, Action<int, string> onProgress)
        {
            if (onProgress != null) onProgress(15, "Creating installation folder: " + installDir);
            Directory.CreateDirectory(installDir);

            foreach (var p in Process.GetProcessesByName("LipiPro"))
            {
                try { p.Kill(); p.WaitForExit(1000); } catch { }
            }

            string exePath = Path.Combine(installDir, "LipiPro.exe");
            if (File.Exists(exePath))
            {
                try { File.Delete(exePath); }
                catch { File.Move(exePath, exePath + ".old." + DateTime.Now.ToString("yyyyMMddHHmmss")); }
            }

            if (onProgress != null) onProgress(45, "Extracting LipiPro.exe (Keyboard + Converter + Fonts)...");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ExeResourceName))
            {
                if (stream == null) throw new InvalidOperationException("Embedded LipiPro.exe resource not found.");
                using (var fs = new FileStream(exePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }
            }

            if (onProgress != null) onProgress(68, "Installing SolaimanLipi & SutonnyMJ fonts...");
            LipiProCommon.FontInstaller.EnsureBundledFontsInstalled();

            if (onProgress != null) onProgress(82, "Creating shortcuts...");
            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                "LipiPro");
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, "LipiPro.lnk"), exePath, installDir, "LipiPro Bangla Keyboard");

            if (desktopShortcut)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, "LipiPro.lnk"), exePath, installDir, "LipiPro Bangla Keyboard");
            }

            if (onProgress != null) onProgress(92, "Configuring Windows startup & uninstall entry...");
            using (var runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (runAtStartup) runKey.SetValue("LipiPro", "\"" + exePath + "\"");
                else runKey.DeleteValue("LipiPro", false);
            }

            string uninstCopy = Path.Combine(installDir, "UninstallLipiPro.exe");
            try
            {
                string self = Application.ExecutablePath;
                if (!string.Equals(self, uninstCopy, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(self, uninstCopy, true);
                }
            }
            catch { }

            using (var uKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LipiPro"))
            {
                uKey.SetValue("DisplayName", "LipiPro Bangla Keyboard v2.0");
                uKey.SetValue("DisplayVersion", "2.0");
                uKey.SetValue("Publisher", "musunny4742");
                uKey.SetValue("InstallLocation", installDir);
                uKey.SetValue("DisplayIcon", exePath);
                uKey.SetValue("UninstallString", "\"" + uninstCopy + "\" /uninstall");
            }

            if (onProgress != null) onProgress(100, "Completed.");
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.WorkingDirectory = workingDir;
                shortcut.Description = description;
                shortcut.IconLocation = targetPath + ",0";
                shortcut.Save();
            }
            catch { }
        }

        internal static void Uninstall(string fallbackInstallDir)
        {
            string installDir = fallbackInstallDir;
            using (var uKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LipiPro"))
            {
                if (uKey != null)
                {
                    string loc = uKey.GetValue("InstallLocation") as string;
                    if (!string.IsNullOrEmpty(loc)) installDir = loc;
                }
            }

            foreach (var p in Process.GetProcessesByName("LipiPro"))
            {
                try { p.Kill(); p.WaitForExit(1000); } catch { }
            }
            using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (runKey != null) runKey.DeleteValue("LipiPro", false);
            }
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LipiPro", false);

            try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "LipiPro.lnk")); } catch { }
            try { Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "LipiPro"), true); } catch { }
            try { File.Delete(Path.Combine(installDir, "LipiPro.exe")); } catch { }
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
        private int _step = 0;
        private string _installedExe;

        private readonly Panel _topHeader;
        private readonly Label _hdrTitle, _hdrSub;
        private readonly Panel _leftGraphic;
        private readonly Panel _contentArea;
        private readonly Button _btnBack, _btnNext, _btnCancel;

        private Panel _pWelcome, _pLicense, _pLocation, _pInstall, _pFinish;
        private CheckBox _chkAccept, _chkDesktop, _chkStartup, _chkLaunch;
        private TextBox _txtPath;
        private ProgressBar _progBar;
        private ListBox _lstLog;

        public NsisSetupForm(bool bangla)
        {
            _bn = bangla;
            Text = "LipiPro Keyboard v2.0 Setup";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 390);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(240, 240, 240);
            Icon = Program.ExtractExeIcon();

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

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.FromArgb(240, 240, 240) };
            var ftrLine = new Label { Location = new Point(14, 0), Size = new Size(210, 18), Text = "(c) 2026 musunny4742 • LipiPro", ForeColor = Color.Gray, Font = new Font("Segoe UI", 8f) };
            var divLine = new Panel { Location = new Point(226, 8), Size = new Size(280, 1), BackColor = Color.FromArgb(190, 190, 190) };
            _btnBack = new Button { Text = "< Back", Location = new Point(248, 12), Size = new Size(80, 25) };
            _btnBack.Click += (s, e) => { if (_step == 1 || _step == 2) ShowStep(_step - 1); };
            _btnNext = new Button { Text = "Next >", Location = new Point(332, 12), Size = new Size(84, 25) };
            _btnNext.Click += OnNext;
            _btnCancel = new Button { Text = "Cancel", Location = new Point(426, 12), Size = new Size(80, 25) };
            _btnCancel.Click += (s, e) => Close();
            footer.Controls.AddRange(new Control[] { ftrLine, divLine, _btnBack, _btnNext, _btnCancel });

            _leftGraphic = new Panel { Dock = DockStyle.Left, Width = 164, BackColor = Color.FromArgb(88, 66, 124) };
            _leftGraphic.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("lipipro_logo.png"))
                {
                    if (st != null) using (var img = Image.FromStream(st)) e.Graphics.DrawImage(img, new Rectangle(46, 28, 72, 72));
                }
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
            _pWelcome = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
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
                    ? "এই উইজার্ডটি আপনার কম্পিউটারে LipiPro বাংলা কীবোর্ড (Lipi Classic, Lipi Unicode, Phonetic) এবং SolaimanLipi ও SutonnyMJ ফন্ট ইনস্টল করবে।\n\nএগিয়ে যেতে Next বাটনে ক্লিক করুন।"
                    : "Setup will guide you through the installation of LipiPro.\n\nIncludes Lipi Classic, Lipi Unicode, Phonetic typing modes, Layout Viewer, Converter, and SolaimanLipi / SutonnyMJ fonts.\n\nClick Next to continue.",
                Location = new Point(18, 72),
                Size = new Size(318, 200)
            };
            _pWelcome.Controls.AddRange(new Control[] { wt, wb });

            _pLicense = new Panel { Dock = DockStyle.Fill };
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
                Text = "If you accept the terms of the agreement, check the box below to continue. You must accept the agreement to install LipiPro.",
                Location = new Point(16, 218),
                Size = new Size(488, 32)
            };
            _chkAccept = new CheckBox { Text = "I accept the terms of the License Agreement", Location = new Point(16, 254), Size = new Size(360, 22) };
            _chkAccept.CheckedChanged += (s, e) => { if (_step == 1) _btnNext.Enabled = _chkAccept.Checked; };
            _pLicense.Controls.AddRange(new Control[] { lPrompt, txtLic, lNote, _chkAccept });

            _pLocation = new Panel { Dock = DockStyle.Fill };
            var locDesc = new Label
            {
                Text = "Setup will install LipiPro in the following folder. To install in a different folder, click Browse and select another folder.",
                Location = new Point(16, 14),
                Size = new Size(488, 34)
            };
            var grpFolder = new GroupBox { Text = "Destination Folder", Location = new Point(16, 56), Size = new Size(488, 64) };
            _txtPath = new TextBox { Text = Program.DefaultInstallDir, Location = new Point(14, 24), Size = new Size(370, 24) };
            var btnBrowse = new Button { Text = "Browse...", Location = new Point(392, 23), Size = new Size(82, 25) };
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = _txtPath.Text })
                {
                    if (fbd.ShowDialog() == DialogResult.OK) _txtPath.Text = fbd.SelectedPath;
                }
            };
            grpFolder.Controls.AddRange(new Control[] { _txtPath, btnBrowse });

            _chkDesktop = new CheckBox { Text = "Create Desktop Shortcut", Location = new Point(16, 134), Size = new Size(260, 22), Checked = true };
            _chkStartup = new CheckBox { Text = "Start LipiPro automatically with Windows", Location = new Point(16, 160), Size = new Size(320, 22), Checked = true };

            string avail = "N/A";
            try
            {
                var di = new DriveInfo(Path.GetPathRoot(_txtPath.Text));
                avail = string.Format("{0:N1} GB", di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0));
            }
            catch { }
            var lblSpace = new Label { Text = "Space required: 1.2 MB\r\nSpace available: " + avail, Location = new Point(16, 200), Size = new Size(300, 38) };
            _pLocation.Controls.AddRange(new Control[] { locDesc, grpFolder, _chkDesktop, _chkStartup, lblSpace });

            _pInstall = new Panel { Dock = DockStyle.Fill };
            _progBar = new ProgressBar { Location = new Point(16, 22), Size = new Size(488, 22), Minimum = 0, Maximum = 100 };
            _lstLog = new ListBox { Location = new Point(16, 56), Size = new Size(488, 200), BackColor = Color.White };
            _pInstall.Controls.AddRange(new Control[] { _progBar, _lstLog });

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
                Text = "LipiPro has been installed on your computer.\n\nShortcuts:\n• Ctrl+Alt+B : Lipi Classic\n• Ctrl+Alt+V : Lipi Unicode\n• Ctrl+Alt+P : Phonetic\n• F12 : Toggle English/Bangla",
                Location = new Point(18, 72),
                Size = new Size(318, 130)
            };
            _chkLaunch = new CheckBox { Text = "Run LipiPro now", Location = new Point(18, 212), Size = new Size(240, 22), Checked = true };
            _pFinish.Controls.AddRange(new Control[] { ft, fb, _chkLaunch });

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
                _installedExe = Path.Combine(dir, "LipiPro.exe");
                ShowStep(3);
                _lstLog.Items.Clear();
                Application.DoEvents();

                try
                {
                    Program.Install(dir, _chkDesktop.Checked, _chkStartup.Checked, (pct, msg) =>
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
                if (_chkLaunch.Checked && File.Exists(_installedExe))
                {
                    try { Process.Start(_installedExe); } catch { }
                }
                Close();
            }
        }
    }
}
