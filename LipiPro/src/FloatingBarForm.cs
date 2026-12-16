using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace BanglaKeyboard
{
    internal sealed class FloatingBarForm : Form
    {
        private static readonly Color BarBg = Color.FromArgb(243, 244, 246);
        private static readonly Color BarBorder = Color.FromArgb(209, 213, 219);
        private static readonly Color HoverBg = Color.FromArgb(229, 231, 235);
        private static readonly Color TextDark = Color.FromArgb(31, 41, 55);

        private readonly LowLevelKeyboardHook _hook;
        private readonly BijoyKeyEngine _bijoyEngine = new BijoyKeyEngine();
        private readonly PhoneticKeyEngine _phoneticEngine = new PhoneticKeyEngine();

        private KeyboardMode _mode = KeyboardMode.English;
        private KeyboardMode _lastBanglaMode = KeyboardMode.BijoyUnicode;

        private readonly ComboBox _cmbMode;
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem[] _trayModeItems = new ToolStripMenuItem[4];

        private Point _dragStart;
        private bool _dragging;
        private bool _updatingCombo;

        public FloatingBarForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(272, 28);
            Location = new Point((Screen.PrimaryScreen.WorkingArea.Width - Width) / 2, 4);
            BackColor = BarBg;
            DoubleBuffered = true;
            Icon = CreateAppIcon();

            using (var rgnPath = RoundedRect(new Rectangle(0, 0, Width, Height), 8))
            {
                Region = new Region(rgnPath);
            }

            // Drag handle: LipiPro logo + clean title
            var brandPanel = new Panel
            {
                Location = new Point(6, 3),
                Size = new Size(68, 22),
                BackColor = BarBg,
                Cursor = Cursors.SizeAll
            };
            brandPanel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("lipipro_logo.png"))
                {
                    if (stream != null)
                    {
                        using (var img = Image.FromStream(stream))
                        {
                            e.Graphics.DrawImage(img, new Rectangle(0, 2, 18, 18));
                        }
                    }
                }
                using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (var br = new SolidBrush(TextDark))
                {
                    e.Graphics.DrawString("LipiPro", f, br, 21, 3);
                }
            };
            brandPanel.MouseDown += StartDrag;
            brandPanel.MouseMove += DoDrag;
            brandPanel.MouseUp += EndDrag;

            // Native Windows Mode Dropdown
            _cmbMode = new ComboBox
            {
                Location = new Point(76, 3),
                Size = new Size(104, 22),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8f),
                BackColor = Color.White,
                ForeColor = TextDark
            };
            _cmbMode.Items.AddRange(new object[] { "English", "Lipi Classic", "Lipi Unicode", "Phonetic" });
            _cmbMode.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingCombo) return;
                SetMode((KeyboardMode)_cmbMode.SelectedIndex);
            };

            // Tools Menu (Layout + Converter)
            var toolsMenu = new ContextMenuStrip();
            toolsMenu.Items.Add("Keyboard Layout", null, (s, e) => new LayoutViewerForm(Icon).Show());
            toolsMenu.Items.Add("Lipi <-> Unicode Converter", null, (s, e) => new ConverterForm(Icon).Show());

            var btnTools = CreateToolButton("Tools", 184, 38);
            btnTools.Click += (s, e) => toolsMenu.Show(btnTools, new Point(0, btnTools.Height));

            var btnMin = CreateToolButton("_", 224, 20);
            btnMin.Click += (s, e) => Hide();

            var btnClose = CreateToolButton("X", 245, 20);
            btnClose.ForeColor = Color.FromArgb(185, 28, 28);
            btnClose.Click += (s, e) => Application.Exit();

            Controls.AddRange(new Control[] { brandPanel, _cmbMode, btnTools, btnMin, btnClose });

            // Tray Icon
            var trayMenu = new ContextMenuStrip();
            _trayModeItems[0] = new ToolStripMenuItem("English", null, (s, e) => SetMode(KeyboardMode.English));
            _trayModeItems[1] = new ToolStripMenuItem("Lipi Classic (SutonnyMJ)", null, (s, e) => SetMode(KeyboardMode.BijoyClassic));
            _trayModeItems[2] = new ToolStripMenuItem("Lipi Unicode", null, (s, e) => SetMode(KeyboardMode.BijoyUnicode));
            _trayModeItems[3] = new ToolStripMenuItem("Phonetic", null, (s, e) => SetMode(KeyboardMode.Phonetic));
            trayMenu.Items.AddRange(_trayModeItems);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Show LipiPro Bar", null, (s, e) => { Show(); BringToFront(); });
            trayMenu.Items.Add("Keyboard Layout", null, (s, e) => new LayoutViewerForm(Icon).Show());
            trayMenu.Items.Add("Lipi <-> Unicode Converter", null, (s, e) => new ConverterForm(Icon).Show());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Exit", null, (s, e) => Application.Exit());

            _trayIcon = new NotifyIcon
            {
                Icon = Icon,
                Text = "LipiPro (Ctrl+Alt+B / F12)",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => { Show(); BringToFront(); };

            _hook = new LowLevelKeyboardHook();
            _hook.OnKeyDownIntercept += HandleGlobalKey;

            SetMode(KeyboardMode.English);
        }

        private Button CreateToolButton(string text, int x, int w)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, 3),
                Size = new Size(w, 22),
                FlatStyle = FlatStyle.Flat,
                BackColor = BarBg,
                ForeColor = TextDark,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8f)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = HoverBg;
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (var pen = new Pen(BarBorder, 1f))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void StartDrag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = e.Location; }
        }

        private void DoDrag(object sender, MouseEventArgs e)
        {
            if (_dragging) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y);
        }

        private void EndDrag(object sender, MouseEventArgs e) { _dragging = false; }

        private void SetMode(KeyboardMode mode)
        {
            _mode = mode;
            if (mode != KeyboardMode.English) _lastBanglaMode = mode;
            _bijoyEngine.Reset();
            _phoneticEngine.Reset();

            _updatingCombo = true;
            _cmbMode.SelectedIndex = (int)mode;
            _updatingCombo = false;

            for (int i = 0; i < 4; i++)
            {
                _trayModeItems[i].Checked = ((int)mode == i);
            }
            _trayIcon.Text = "LipiPro: " + mode + " (Ctrl+Alt+B / F12)";
        }

        private bool HandleGlobalKey(Keys key, bool shift, bool ctrl, bool alt)
        {
            if (ctrl && alt && !shift)
            {
                if (key == Keys.B)
                {
                    BeginInvoke((Action)(() => SetMode(_mode == KeyboardMode.BijoyClassic ? KeyboardMode.English : KeyboardMode.BijoyClassic)));
                    return true;
                }
                if (key == Keys.V)
                {
                    BeginInvoke((Action)(() => SetMode(_mode == KeyboardMode.BijoyUnicode ? KeyboardMode.English : KeyboardMode.BijoyUnicode)));
                    return true;
                }
                if (key == Keys.P)
                {
                    BeginInvoke((Action)(() => SetMode(_mode == KeyboardMode.Phonetic ? KeyboardMode.English : KeyboardMode.Phonetic)));
                    return true;
                }
            }
            if (!ctrl && !alt && !shift && key == Keys.F12)
            {
                BeginInvoke((Action)(() =>
                {
                    SetMode(_mode == KeyboardMode.English ? _lastBanglaMode : KeyboardMode.English);
                }));
                return true;
            }

            if (_mode == KeyboardMode.English || ctrl || alt) return false;

            string toSend;
            int backspaces;
            bool handled = (_mode == KeyboardMode.Phonetic)
                ? _phoneticEngine.ProcessKey(key, shift, out toSend, out backspaces)
                : _bijoyEngine.ProcessKey(key, shift, _mode, out toSend, out backspaces);

            if (handled)
            {
                LowLevelKeyboardHook.SendUnicodeString(toSend, backspaces);
                return true;
            }
            return false;
        }

        private static Icon CreateAppIcon()
        {
            try
            {
                var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) return ico;
            }
            catch { }
            return SystemIcons.Application;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _hook.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            base.OnFormClosed(e);
        }

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new System.Threading.Mutex(true, "LipiProKeyboardSingleInstance", out createdNew))
            {
                if (!createdNew) return;
                LipiProCommon.FontInstaller.EnsureBundledFontsInstalled();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new FloatingBarForm());
            }
        }
    }
}
