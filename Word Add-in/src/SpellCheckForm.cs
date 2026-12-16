using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BijoyUnicodeAddin
{
    public sealed class SpellIssue
    {
        public int Start;
        public int End;
        public string OriginalText;
        public string UnicodeWord;
        public bool IsBijoy;
    }

    public sealed class SpellCheckForm : Form
    {
        private static readonly Color NavyDark = Color.FromArgb(18, 30, 52);
        private static readonly Color AccentBlue = Color.FromArgb(0, 103, 192);
        private static readonly Color SurfaceLight = Color.FromArgb(248, 250, 252);
        private static readonly Color BorderSubtle = Color.FromArgb(226, 232, 240);

        private readonly dynamic _doc;
        private readonly List<SpellIssue> _issues;
        private int _index;
        private int _delta;

        private readonly Label _lblProgress;
        private readonly TextBox _txtWord;
        private readonly ListBox _lstSuggestions;
        private readonly Button _btnChange;
        private readonly Button _btnIgnore;
        private readonly Button _btnIgnoreAll;
        private readonly Button _btnAddDict;
        private readonly Button _btnClose;

        public SpellCheckForm(dynamic doc, List<SpellIssue> issues)
        {
            _doc = doc;
            _issues = issues;
            _index = 0;
            _delta = 0;

            Text = "LipiPro — Bangla Spell Checker";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(490, 385);
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.White;

            var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = NavyDark };
            var hdrTitle = new Label
            {
                Text = "LipiPro — Bangla Spell Checker",
                Location = new Point(18, 10),
                Size = new Size(260, 22),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.White
            };
            _lblProgress = new Label
            {
                Location = new Point(18, 33),
                Size = new Size(450, 18),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            header.Controls.AddRange(new Control[] { hdrTitle, _lblProgress });

            var lblNotInDict = new Label
            {
                Text = "Misspelled / Unknown Word:",
                Location = new Point(18, 72),
                Size = new Size(295, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = NavyDark
            };

            _txtWord = new TextBox
            {
                Location = new Point(18, 96),
                Size = new Size(298, 32),
                Font = new Font("Nirmala UI", 12.5f),
                ForeColor = Color.FromArgb(185, 28, 28),
                BackColor = SurfaceLight,
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblSugg = new Label
            {
                Text = "Recommended Suggestions:",
                Location = new Point(18, 140),
                Size = new Size(295, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = NavyDark
            };

            _lstSuggestions = new ListBox
            {
                Location = new Point(18, 164),
                Size = new Size(298, 196),
                Font = new Font("Nirmala UI", 11.5f),
                BackColor = SurfaceLight,
                BorderStyle = BorderStyle.FixedSingle,
                ItemHeight = 26
            };
            _lstSuggestions.SelectedIndexChanged += (s, e) =>
            {
                if (_lstSuggestions.SelectedItem != null)
                {
                    _txtWord.Text = _lstSuggestions.SelectedItem.ToString();
                }
            };
            _lstSuggestions.DoubleClick += (s, e) => OnChange(s, e);

            _btnChange = CreateBtn("Change", new Point(332, 96), true);
            _btnChange.Click += OnChange;

            _btnIgnore = CreateBtn("Ignore Once", new Point(332, 138), false);
            _btnIgnore.Click += (s, e) => MoveNext();

            _btnIgnoreAll = CreateBtn("Ignore All", new Point(332, 180), false);
            _btnIgnoreAll.Click += (s, e) =>
            {
                if (_index < _issues.Count) BanglaSpellChecker.IgnoreForSession(_issues[_index].UnicodeWord);
                MoveNext();
            };

            _btnAddDict = CreateBtn("Add to Dictionary", new Point(332, 222), false);
            _btnAddDict.Click += (s, e) =>
            {
                if (_index < _issues.Count) BanglaSpellChecker.AddToCustomDictionary(_issues[_index].UnicodeWord);
                MoveNext();
            };

            _btnClose = CreateBtn("Close", new Point(332, 324), false);
            _btnClose.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                header, lblNotInDict, _txtWord, lblSugg, _lstSuggestions,
                _btnChange, _btnIgnore, _btnIgnoreAll, _btnAddDict, _btnClose
            });

            LoadCurrent();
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
                Font = new Font("Segoe UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular)
            };
            btn.FlatAppearance.BorderSize = primary ? 0 : 1;
            if (primary)
            {
                btn.BackColor = AccentBlue;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 86, 163);
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = NavyDark;
                btn.FlatAppearance.BorderColor = BorderSubtle;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
            }
            return btn;
        }

        private void LoadCurrent()
        {
            while (_index < _issues.Count && BanglaSpellChecker.IsCorrect(_issues[_index].UnicodeWord))
            {
                _index++;
            }

            if (_index >= _issues.Count)
            {
                MessageBox.Show("Bangla spell check is complete!", "Bangla Spell Checker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
                return;
            }

            var issue = _issues[_index];
            _lblProgress.Text = string.Format("Issue {0} of {1}   \u2022   Format: {2}", _index + 1, _issues.Count, issue.IsBijoy ? "Lipi Classic (SutonnyMJ)" : "Unicode");
            _txtWord.Text = issue.UnicodeWord;

            try
            {
                dynamic rng = _doc.Range(issue.Start + _delta, issue.End + _delta);
                rng.Select();
            }
            catch { }

            _lstSuggestions.Items.Clear();
            var suggestions = BanglaSpellChecker.GetSuggestions(issue.UnicodeWord, 8);
            foreach (var sug in suggestions)
            {
                _lstSuggestions.Items.Add(sug);
            }
            if (_lstSuggestions.Items.Count > 0)
            {
                _lstSuggestions.SelectedIndex = 0;
            }
        }

        private void OnChange(object sender, EventArgs e)
        {
            if (_index >= _issues.Count) return;
            var issue = _issues[_index];
            string replacementUnicode = _txtWord.Text.Trim();
            if (string.IsNullOrEmpty(replacementUnicode)) return;

            string replacement = issue.IsBijoy
                ? BijoyUnicodeConverter.UnicodeToBijoy(replacementUnicode)
                : replacementUnicode;

            try
            {
                dynamic rng = _doc.Range(issue.Start + _delta, issue.End + _delta);
                rng.Text = replacement;
                _delta += replacement.Length - (issue.End - issue.Start);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not replace word: " + ex.Message, "Bangla Spell Checker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            MoveNext();
        }

        private void MoveNext()
        {
            _index++;
            LoadCurrent();
        }
    }
}
