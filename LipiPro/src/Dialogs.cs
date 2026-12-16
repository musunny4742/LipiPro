using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BanglaKeyboard
{
    internal sealed class LayoutViewerForm : Form
    {
        private sealed class KeyCapInfo
        {
            public string KeyLabel;
            public string Normal;
            public string Shift;
            public int Kind; // 0=normal, 1=kar/vowel, 2=hasanta
            public KeyCapInfo(string k, string n, string s, int kind = 0)
            {
                KeyLabel = k; Normal = n; Shift = s; Kind = kind;
            }
        }

        public LayoutViewerForm(Icon appIcon)
        {
            Text = "LipiPro — Keyboard Layout Viewer";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 445);
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 9.5f);
            if (appIcon != null) Icon = appIcon;

            var tabs = new TabControl { Dock = DockStyle.Fill };

            // Tab 1: Lipi Classic & Unicode
            var tabLipi = new TabPage("Lipi Classic & Unicode");
            tabLipi.BackColor = Color.FromArgb(241, 245, 249);

            var lblHint = new Label
            {
                Text = "  Tip: Press 'g' (\u09CD) + Kar for Independent Vowels  (g+f = \u0986,  g+d = \u0987,  g+D = \u0988,  g+s = \u0989,  g+c = \u098F)   |   Dark = Normal   |   Blue = Shift",
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 64, 175),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            tabLipi.Controls.Add(lblHint);

            KeyCapInfo[,] rows =
            {
                {
                    new KeyCapInfo("Q", "\u0999", "\u0982"),
                    new KeyCapInfo("W", "\u09AF", "\u09DF"),
                    new KeyCapInfo("E", "\u09A1", "\u09A2"),
                    new KeyCapInfo("R", "\u09AA", "\u09AB"),
                    new KeyCapInfo("T", "\u099F", "\u09A0"),
                    new KeyCapInfo("Y", "\u099A", "\u099B"),
                    new KeyCapInfo("U", "\u099C", "\u099D"),
                    new KeyCapInfo("I", "\u09B9", "\u099E"),
                    new KeyCapInfo("O", "\u0997", "\u0998"),
                    new KeyCapInfo("P", "\u09DC", "\u09DD")
                },
                {
                    new KeyCapInfo("A", "\u09C3", "\u09B0\u09CD", 1),
                    new KeyCapInfo("S", "\u09C1", "\u09C2", 1),
                    new KeyCapInfo("D", "\u09BF", "\u09C0", 1),
                    new KeyCapInfo("F", "\u09BE", "\u0985", 1),
                    new KeyCapInfo("G", "\u09CD", "\u0964", 2),
                    new KeyCapInfo("H", "\u09AC", "\u09AD"),
                    new KeyCapInfo("J", "\u0995", "\u0996"),
                    new KeyCapInfo("K", "\u09A4", "\u09A5"),
                    new KeyCapInfo("L", "\u09A6", "\u09A7"),
                    new KeyCapInfo("\\", "\u09CE", "\u0983")
                },
                {
                    new KeyCapInfo("Z", "\u09CD\u09B0", "\u09CD\u09AF"),
                    new KeyCapInfo("X", "\u0993", "\u09CC", 1),
                    new KeyCapInfo("C", "\u09C7", "\u09C8", 1),
                    new KeyCapInfo("V", "\u09B0", "\u09B2"),
                    new KeyCapInfo("B", "\u09A8", "\u09A3"),
                    new KeyCapInfo("N", "\u09B8", "\u09B7"),
                    new KeyCapInfo("M", "\u09AE", "\u09B6"),
                    new KeyCapInfo("7", "\u09ED", "\u0981"),
                    new KeyCapInfo("4", "\u09EA", "\u09F3"),
                    new KeyCapInfo("0-9", "\u09E6-\u09EF", "")
                }
            };

            var board = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(241, 245, 249) };
            board.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int r = 0; r < 3; r++)
                {
                    for (int c = 0; c < 10; c++)
                    {
                        var info = rows[r, c];
                        int x = 18 + r * 18 + c * 70;
                        int y = 20 + r * 98;
                        DrawKeyCap(e.Graphics, new Rectangle(x, y, 64, 86), info);
                    }
                }
            };
            tabLipi.Controls.Add(board);
            board.BringToFront();

            // Tab 2: Phonetic
            var tabPhonetic = new TabPage("Phonetic");
            tabPhonetic.BackColor = Color.FromArgb(248, 250, 252);
            var txtGuide = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Nirmala UI", 11f),
                Text =
                    "\r\n  Vowels:      a = \u0986/\u09BE   |   i = \u0987/\u09BF   |   I / ee = \u0988/\u09C0   |   u = \u0989/\u09C1   |   U / oo = \u098A/\u09C2\r\n" +
                    "               e = \u098F/\u09C7   |   oi = \u0990/\u09C8  |   o = \u0985/\u09CB       |   O = \u0993/\u09CB   |   ou = \u0994/\u09CC\r\n\r\n" +
                    "  Consonants:  k=\u0995  kh=\u0996  g=\u0997  gh=\u0998  ng=\u0982\r\n" +
                    "               c/ch=\u099A  chh=\u099B  j=\u099C  jh=\u099D\r\n" +
                    "               T=\u099F  Th=\u09A0  D=\u09A1  Dh=\u09A2  N=\u09A3\r\n" +
                    "               t=\u09A4  th=\u09A5  d=\u09A6  dh=\u09A7  n=\u09A8\r\n" +
                    "               p=\u09AA  ph/f=\u09AB  b=\u09AC  bh/v=\u09AD  m=\u09AE\r\n" +
                    "               z=\u09AF  y=\u09DF  r=\u09B0  R=\u09DC  l=\u09B2  sh/S=\u09B6  Sh=\u09B7  s=\u09B8  h=\u09B9\r\n\r\n" +
                    "  Conjuncts:   ksh/kkh = \u0995\u09CD\u09B7  |  nt = \u09A8\u09CD\u09A4  |  nd = \u09A8\u09CD\u09A6  |  ndh = \u09A8\u09CD\u09A7  |  st = \u09B8\u09CD\u09A4  |  ngk = \u0999\u09CD\u0995\r\n" +
                    "  Example:     ami banglay gaan gai.  ->  \u0986\u09AE\u09BF \u09AC\u09BE\u0982\u09B2\u09BE\u09DF \u0997\u09BE\u09A8 \u0997\u09BE\u0987\u0964"
            };
            tabPhonetic.Controls.Add(txtGuide);

            tabs.TabPages.Add(tabLipi);
            tabs.TabPages.Add(tabPhonetic);
            Controls.Add(tabs);
        }

        private static void DrawKeyCap(Graphics g, Rectangle rc, KeyCapInfo info)
        {
            // Keycap bottom shadow lip
            var shadowRc = new Rectangle(rc.X, rc.Y + 3, rc.Width, rc.Height - 1);
            using (var sPath = RoundedRect(shadowRc, 8))
            using (var sBr = new SolidBrush(Color.FromArgb(203, 213, 225)))
            {
                g.FillPath(sBr, sPath);
            }

            // Keycap top surface
            var topRc = new Rectangle(rc.X, rc.Y, rc.Width, rc.Height - 3);
            Color fill = info.Kind == 2 ? Color.FromArgb(254, 243, 199)
                : (info.Kind == 1 ? Color.FromArgb(239, 246, 255) : Color.White);
            Color border = info.Kind == 2 ? Color.FromArgb(245, 158, 11)
                : (info.Kind == 1 ? Color.FromArgb(147, 197, 253) : Color.FromArgb(203, 213, 225));

            using (var path = RoundedRect(topRc, 8))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, 1.2f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            // English Key Label (top-left)
            using (var fKey = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var brKey = new SolidBrush(Color.FromArgb(100, 116, 139)))
            {
                g.DrawString(info.KeyLabel, fKey, brKey, topRc.X + 7, topRc.Y + 6);
            }

            // Shift Character (top-right, blue)
            if (!string.IsNullOrEmpty(info.Shift))
            {
                using (var fShift = new Font("Nirmala UI", 11f, FontStyle.Bold))
                using (var brShift = new SolidBrush(Color.FromArgb(37, 99, 235)))
                using (var sf = new StringFormat { Alignment = StringAlignment.Far })
                {
                    g.DrawString(info.Shift, fShift, brShift, new RectangleF(topRc.X + 6, topRc.Y + 24, topRc.Width - 12, 26), sf);
                }
            }

            // Normal Character (bottom-left, dark)
            using (var fNorm = new Font("Nirmala UI", info.Normal.Length > 2 ? 9.5f : 12.5f, FontStyle.Bold))
            using (var brNorm = new SolidBrush(Color.FromArgb(15, 23, 42)))
            {
                g.DrawString(info.Normal, fNorm, brNorm, topRc.X + 7, topRc.Bottom - 32);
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
    }

    internal sealed class ConverterForm : Form
    {
        private readonly TextBox _txtUni;
        private readonly TextBox _txtBijoy;

        public ConverterForm(Icon appIcon)
        {
            Text = "LipiPro — Lipi \u2194 Unicode Converter";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 480);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5f);
            if (appIcon != null) Icon = appIcon;

            var hdr = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(18, 30, 52) };
            var hdrLbl = new Label
            {
                Text = "Lipi Classic (SutonnyMJ) \u2194 Unicode Bengali Converter",
                Location = new Point(16, 13),
                Size = new Size(500, 24),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.White
            };
            hdr.Controls.Add(hdrLbl);

            var lblU = new Label { Text = "Unicode (SolaimanLipi / Nirmala UI):", Location = new Point(16, 62), Size = new Size(320, 20), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _txtUni = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(16, 86),
                Size = new Size(688, 130),
                Font = new Font("Nirmala UI", 11.5f),
                BorderStyle = BorderStyle.FixedSingle
            };

            var btnU2B = CreateBtn("Unicode \u2192 Classic", new Point(16, 226), true);
            btnU2B.Click += (s, e) => { _txtBijoy.Text = BijoyUnicodeAddin.BijoyUnicodeConverter.UnicodeToBijoy(_txtUni.Text); };

            var btnB2U = CreateBtn("Classic \u2192 Unicode", new Point(168, 226), true);
            btnB2U.Click += (s, e) => { _txtUni.Text = BijoyUnicodeAddin.BijoyUnicodeConverter.BijoyToUnicode(_txtBijoy.Text); };

            var btnCopyU = CreateBtn("Copy Unicode", new Point(320, 226), false);
            btnCopyU.Click += (s, e) => { if (!string.IsNullOrEmpty(_txtUni.Text)) Clipboard.SetText(_txtUni.Text); };

            var btnCopyB = CreateBtn("Copy Classic", new Point(450, 226), false);
            btnCopyB.Click += (s, e) => { if (!string.IsNullOrEmpty(_txtBijoy.Text)) Clipboard.SetText(_txtBijoy.Text); };

            var btnClear = CreateBtn("Clear", new Point(580, 226), false);
            btnClear.Click += (s, e) => { _txtUni.Clear(); _txtBijoy.Clear(); };

            var lblB = new Label { Text = "Lipi Classic (SutonnyMJ):", Location = new Point(16, 272), Size = new Size(320, 20), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _txtBijoy = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(16, 296),
                Size = new Size(688, 165),
                Font = new Font("SutonnyMJ", 13.5f),
                BorderStyle = BorderStyle.FixedSingle
            };

            Controls.AddRange(new Control[] { hdr, lblU, _txtUni, btnU2B, btnB2U, btnCopyU, btnCopyB, btnClear, lblB, _txtBijoy });
        }

        private static Button CreateBtn(string text, Point loc, bool primary)
        {
            var btn = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(140, 34),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9f, primary ? FontStyle.Bold : FontStyle.Regular)
            };
            btn.FlatAppearance.BorderSize = primary ? 0 : 1;
            if (primary)
            {
                btn.BackColor = Color.FromArgb(0, 103, 192);
                btn.ForeColor = Color.White;
            }
            else
            {
                btn.BackColor = Color.FromArgb(248, 250, 252);
                btn.ForeColor = Color.FromArgb(18, 30, 52);
                btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            }
            return btn;
        }
    }
}
