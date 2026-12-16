using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BijoyUnicodeAddin
{
    public enum ext_ConnectMode
    {
        ext_cm_AfterStartup = 0,
        ext_cm_Startup = 1,
        ext_cm_External = 2,
        ext_cm_CommandLine = 3
    }

    public enum ext_DisconnectMode
    {
        ext_dm_HostShutdown = 0,
        ext_dm_UserClosed = 1,
        ext_dm_UISetupComplete = 2,
        ext_dm_SolutionClosed = 3
    }

    [ComImport]
    [Guid("B65AD801-ABAF-11D0-BB8B-00A0C90F2744")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IDTExtensibility2
    {
        void OnConnection(
            [MarshalAs(UnmanagedType.IDispatch)] object Application,
            ext_ConnectMode ConnectMode,
            [MarshalAs(UnmanagedType.IDispatch)] object AddInInst,
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);

        void OnDisconnection(
            ext_DisconnectMode RemoveMode,
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);

        void OnAddInsUpdate(
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);

        void OnStartupComplete(
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);

        void OnBeginShutdown(
            [MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
    }

    [ComImport]
    [Guid("000C0396-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IRibbonExtensibility
    {
        string GetCustomUI(string RibbonID);
    }

    [ComVisible(true)]
    [Guid("A8F3C210-6E4B-4B9E-9A1D-2F4C8E71B001")]
    [ProgId("BijoyUnicodeAddin.Connect")]
    [ClassInterface(ClassInterfaceType.AutoDispatch)]
    public class Connect : IDTExtensibility2, IRibbonExtensibility
    {
        private object _wordApp;

        public void OnConnection(object Application, ext_ConnectMode ConnectMode, object AddInInst, ref Array custom)
        {
            _wordApp = Application;
        }

        public void OnDisconnection(ext_DisconnectMode RemoveMode, ref Array custom)
        {
            _wordApp = null;
        }

        public void OnAddInsUpdate(ref Array custom) { }
        public void OnStartupComplete(ref Array custom) { }
        public void OnBeginShutdown(ref Array custom) { }

        public string GetCustomUI(string RibbonID)
        {
            string[] menus = { "ContextMenuText", "ContextMenuTableText", "ContextMenuList", "ContextMenuHeading" };
            var sb = new System.Text.StringBuilder();
            sb.Append("<customUI xmlns=\"http://schemas.microsoft.com/office/2009/07/customui\"><contextMenus>");
            foreach (var m in menus)
            {
                sb.AppendFormat(
                    "<contextMenu idMso=\"{0}\">" +
                    "  <menu id=\"mnuBijoyConvert_{0}\" label=\"Convert\" insertBeforeMso=\"Cut\">" +
                    "    <button id=\"btnSmart_{0}\" label=\"Smart Convert (Auto)\" onAction=\"OnSmartConvert\" imageMso=\"AutoFormat\" />" +
                    "    <menuSeparator id=\"sep1_{0}\" />" +
                    "    <button id=\"btnU2B_{0}\" label=\"Unicode to Classic (SutonnyMJ)\" onAction=\"OnUnicodeToBijoy\" imageMso=\"ReviewAcceptChange\" />" +
                    "    <button id=\"btnB2U_{0}\" label=\"Classic (SutonnyMJ) to Unicode\" onAction=\"OnBijoyToUnicode\" imageMso=\"ReviewRejectChange\" />" +
                    "    <menuSeparator id=\"sep2_{0}\" />" +
                    "    <button id=\"btnSpell_{0}\" label=\"Check Bangla Spelling\" onAction=\"OnCheckSpelling\" imageMso=\"Spelling\" />" +
                    "    <button id=\"btnFixU_{0}\" label=\"Fix Broken Unicode\" onAction=\"OnNormalizeUnicode\" imageMso=\"SpellingAndGrammar\" />" +
                    "    <button id=\"btnFixFont_{0}\" label=\"Fix Bangla Font\" onAction=\"OnFixFont\" imageMso=\"FontColorPicker\" />" +
                    "    <menuSeparator id=\"sep3_{0}\" />" +
                    "    <menu id=\"mnuNum_{0}\" label=\"Numbers (123 &lt;-&gt; \u09E7\u09E8\u09E9)\">" +
                    "      <button id=\"btnEn2Bn_{0}\" label=\"English to Bangla (123 -&gt; \u09E7\u09E8\u09E9)\" onAction=\"OnEnToBnDigits\" />" +
                    "      <button id=\"btnBn2En_{0}\" label=\"Bangla to English (\u09E7\u09E8\u09E9 -&gt; 123)\" onAction=\"OnBnToEnDigits\" />" +
                    "    </menu>" +
                    "    <menu id=\"mnuDoc_{0}\" label=\"Convert Entire Document\">" +
                    "      <button id=\"btnDocU2B_{0}\" label=\"Document: Unicode to Classic\" onAction=\"OnDocUnicodeToBijoy\" />" +
                    "      <button id=\"btnDocB2U_{0}\" label=\"Document: Classic to Unicode\" onAction=\"OnDocBijoyToUnicode\" />" +
                    "    </menu>" +
                    "    <button id=\"btnCount_{0}\" label=\"Word &amp; Character Count\" onAction=\"OnWordCount\" imageMso=\"WordCount\" />" +
                    "  </menu>" +
                    "</contextMenu>", m);
            }
            sb.Append("</contextMenus></customUI>");
            return sb.ToString();
        }

        private enum ConvertMode
        {
            UnicodeToBijoy,
            BijoyToUnicode,
            SmartAuto,
            NormalizeUnicode,
            EnToBnDigits,
            BnToEnDigits,
            FixFontOnly
        }

        public void OnSmartConvert(object control)
        {
            ConvertSelection(ConvertMode.SmartAuto, false);
        }

        public void OnUnicodeToBijoy(object control)
        {
            ConvertSelection(ConvertMode.UnicodeToBijoy, false);
        }

        public void OnBijoyToUnicode(object control)
        {
            ConvertSelection(ConvertMode.BijoyToUnicode, false);
        }

        public void OnNormalizeUnicode(object control)
        {
            ConvertSelection(ConvertMode.NormalizeUnicode, false);
        }

        public void OnFixFont(object control)
        {
            ConvertSelection(ConvertMode.FixFontOnly, false);
        }

        public void OnEnToBnDigits(object control)
        {
            ConvertSelection(ConvertMode.EnToBnDigits, false);
        }

        public void OnBnToEnDigits(object control)
        {
            ConvertSelection(ConvertMode.BnToEnDigits, false);
        }

        public void OnDocUnicodeToBijoy(object control)
        {
            if (MessageBox.Show("Convert the entire document from Unicode to Bijoy (SutonnyMJ)?", "Bijoy Unicode Converter", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ConvertSelection(ConvertMode.UnicodeToBijoy, true);
            }
        }

        public void OnDocBijoyToUnicode(object control)
        {
            if (MessageBox.Show("Convert the entire document from Bijoy to Unicode (" + PickUnicodeFont() + ")?", "Bijoy Unicode Converter", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ConvertSelection(ConvertMode.BijoyToUnicode, true);
            }
        }

        public void OnWordCount(object control)
        {
            if (_wordApp == null) return;
            dynamic app = _wordApp;
            try
            {
                if ((int)app.Documents.Count == 0) return;
                dynamic sel = app.Selection;
                bool hasSelection = sel != null && (int)sel.Range.Start != (int)sel.Range.End;
                string text = hasSelection ? (string)sel.Range.Text : (string)app.ActiveDocument.Content.Text;
                if (text == null) text = string.Empty;

                int charsWithSpaces = text.Replace("\r", "").Replace("\n", "").Replace("\a", "").Length;
                int charsNoSpaces = 0;
                int words = 0;
                bool inWord = false;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c == '\r' || c == '\n' || c == '\a')
                    {
                        inWord = false;
                        continue;
                    }
                    if (!char.IsWhiteSpace(c)) charsNoSpaces++;
                    if (IsWordDelimiter(c))
                    {
                        inWord = false;
                    }
                    else if (!inWord)
                    {
                        inWord = true;
                        words++;
                    }
                }

                string scope = hasSelection ? "Selected Text" : "Entire Document";
                MessageBox.Show(
                    string.Format("Scope: {0}\n\nWords: {1:N0}\nCharacters (no spaces): {2:N0}\nCharacters (with spaces): {3:N0}",
                        scope, words, charsNoSpaces, charsWithSpaces),
                    "Bangla Word & Character Count",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not count words: " + ex.Message, "Word Count", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void OnCheckSpelling(object control)
        {
            if (_wordApp == null) return;
            dynamic app = _wordApp;
            object undoRec = null;
            bool startedUndo = false;

            try
            {
                if ((int)app.Documents.Count == 0) return;
                dynamic sel = app.Selection;
                if (sel == null) return;

                dynamic doc = app.ActiveDocument;
                dynamic checkRange = ((int)sel.Range.Start == (int)sel.Range.End)
                    ? sel.Paragraphs[1].Range.Duplicate
                    : sel.Range.Duplicate;

                int origStart = (int)checkRange.Start;
                int origEnd = (int)checkRange.End;
                if (origStart >= origEnd) return;

                var issues = new List<SpellIssue>();
                foreach (dynamic para in checkRange.Paragraphs)
                {
                    int pStart = Math.Max((int)para.Range.Start, origStart);
                    int pEnd = Math.Min((int)para.Range.End, origEnd);
                    dynamic subRng = doc.Range(pStart, pEnd);
                    while ((int)subRng.End > (int)subRng.Start)
                    {
                        string t = (string)subRng.Text;
                        if (string.IsNullOrEmpty(t)) break;
                        char last = t[t.Length - 1];
                        if (last == '\r' || last == '\n' || last == '\a')
                            subRng.End = (int)subRng.End - 1;
                        else
                            break;
                    }
                    if ((int)subRng.End <= (int)subRng.Start) continue;

                    string text = (string)subRng.Text;
                    string fontName = string.Empty;
                    try { fontName = (string)subRng.Font.Name ?? string.Empty; } catch { }
                    bool fontIsBijoy = fontName.IndexOf("Sutonny", StringComparison.OrdinalIgnoreCase) >= 0;

                    int baseStart = (int)subRng.Start;
                    int i = 0;
                    while (i < text.Length)
                    {
                        while (i < text.Length && IsWordDelimiter(text[i])) i++;
                        int tokStart = i;
                        while (i < text.Length && !IsWordDelimiter(text[i])) i++;
                        int tokEnd = i;
                        if (tokEnd > tokStart)
                        {
                            string tok = text.Substring(tokStart, tokEnd - tokStart);
                            bool isUnicode = BijoyUnicodeConverter.DetectIsUnicode(tok);
                            bool isBijoy = !isUnicode && (fontIsBijoy || !IsPlainAsciiEnglish(tok));
                            string uWord = isBijoy ? BijoyUnicodeConverter.BijoyToUnicode(tok) : tok;

                            if (BanglaSpellChecker.IsBanglaWord(uWord) && !BanglaSpellChecker.IsCorrect(uWord))
                            {
                                issues.Add(new SpellIssue
                                {
                                    Start = baseStart + tokStart,
                                    End = baseStart + tokEnd,
                                    OriginalText = tok,
                                    UnicodeWord = BijoyUnicodeConverter.NormalizeBrokenUnicode(uWord),
                                    IsBijoy = isBijoy
                                });
                            }
                        }
                    }
                }

                if (issues.Count == 0)
                {
                    MessageBox.Show("No Bangla spelling errors found!", "Bangla Spell Checker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    undoRec = app.UndoRecord;
                    if (undoRec != null)
                    {
                        ((dynamic)undoRec).StartCustomRecord("Bangla Spell Check");
                        startedUndo = true;
                    }
                }
                catch { }

                using (var form = new SpellCheckForm(doc, issues))
                {
                    form.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Spell check error: " + ex.Message, "Bangla Spell Checker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                try
                {
                    if (startedUndo && undoRec != null) ((dynamic)undoRec).EndCustomRecord();
                }
                catch { }
            }
        }

        private static bool IsWordDelimiter(char c)
        {
            if (char.IsWhiteSpace(c)) return true;
            switch (c)
            {
                case ',': case '.': case ';': case ':': case '?': case '!':
                case '(': case ')': case '[': case ']': case '{': case '}':
                case '|': case '\u0964': case '\u0965': case '/': case '\\':
                case '"': case '\'': case '\u2018': case '\u2019': case '\u201C': case '\u201D':
                case '\u00D2': case '\u00D3': case '\u00D4': case '\u00D5':
                case '\u2013': case '-':
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPlainAsciiEnglish(string tok)
        {
            for (int i = 0; i < tok.Length; i++)
            {
                char c = tok[i];
                if (c > 127) return false;
            }
            // If it's a pure number or common English word without Bijoy cues, treat as English if font isn't Sutonny
            return true;
        }

        private static string PickUnicodeFont()
        {
            var preferredList = new List<string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Office\Word\Addins\BijoyUnicodeAddin.Connect"))
                {
                    if (k != null)
                    {
                        string pref = k.GetValue("PreferredUnicodeFont") as string;
                        if (!string.IsNullOrEmpty(pref)) preferredList.Add(pref);
                    }
                }
            }
            catch { }

            string[] defaults = { "SolaimanLipi", "Nikosh", "Kalpurush", "Vrinda", "Nirmala UI" };
            preferredList.AddRange(defaults);

            using (var col = new InstalledFontCollection())
            {
                var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var fam in col.Families)
                {
                    installed.Add(fam.Name);
                }
                foreach (var name in preferredList)
                {
                    if (installed.Contains(name)) return name;
                }
            }
            return "Nirmala UI";
        }

        private void ConvertSelection(ConvertMode mode, bool entireDocument)
        {
            if (_wordApp == null) return;
            dynamic app = _wordApp;

            object undoRec = null;
            bool startedUndo = false;
            bool prevScreenUpdating = true;

            try
            {
                if ((int)app.Documents.Count == 0) return;
                dynamic doc = app.ActiveDocument;
                dynamic sel = app.Selection;
                if (!entireDocument && sel == null) return;

                dynamic targetRange = entireDocument ? doc.Content : sel.Range;
                int origStart = (int)targetRange.Start;
                int origEnd = (int)targetRange.End;
                if (origStart == origEnd)
                {
                    MessageBox.Show("Please select some text first.", "Bijoy Unicode Converter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (mode == ConvertMode.SmartAuto)
                {
                    string sample = (string)targetRange.Text;
                    mode = BijoyUnicodeConverter.DetectIsUnicode(sample)
                        ? ConvertMode.UnicodeToBijoy
                        : ConvertMode.BijoyToUnicode;
                }
                else if (mode == ConvertMode.FixFontOnly)
                {
                    string sample = (string)targetRange.Text;
                    bool isUni = BijoyUnicodeConverter.DetectIsUnicode(sample);
                    string fName = isUni ? PickUnicodeFont() : "SutonnyMJ";
                    targetRange.Font.Name = fName;
                    if (isUni) targetRange.Font.NameBi = fName;
                    return;
                }

                string undoTitle = mode == ConvertMode.UnicodeToBijoy
                    ? "Convert Unicode to Bijoy"
                    : (mode == ConvertMode.BijoyToUnicode ? "Convert Bijoy to Unicode" : "Bangla Text Tools");

                try
                {
                    undoRec = app.UndoRecord;
                    if (undoRec != null)
                    {
                        ((dynamic)undoRec).StartCustomRecord(undoTitle);
                        startedUndo = true;
                    }
                }
                catch { }

                prevScreenUpdating = (bool)app.ScreenUpdating;
                app.ScreenUpdating = false;

                bool toBijoy = (mode == ConvertMode.UnicodeToBijoy);
                bool changeFont = (mode == ConvertMode.UnicodeToBijoy || mode == ConvertMode.BijoyToUnicode);
                string targetFont = toBijoy ? "SutonnyMJ" : PickUnicodeFont();
                dynamic selRange = targetRange.Duplicate;

                var ranges = new List<int[]>();
                foreach (dynamic para in selRange.Paragraphs)
                {
                    int pStart = (int)para.Range.Start;
                    int pEnd = (int)para.Range.End;
                    if (pStart < origStart) pStart = origStart;
                    if (pEnd > origEnd) pEnd = origEnd;
                    ranges.Add(new[] { pStart, pEnd });
                }

                int totalDelta = 0;
                foreach (var pair in ranges)
                {
                    dynamic subRng = doc.Range(pair[0] + totalDelta, pair[1] + totalDelta);
                    while ((int)subRng.End > (int)subRng.Start)
                    {
                        string t = (string)subRng.Text;
                        if (string.IsNullOrEmpty(t)) break;
                        char last = t[t.Length - 1];
                        if (last == '\r' || last == '\n' || last == '\a')
                        {
                            subRng.End = (int)subRng.End - 1;
                        }
                        else
                        {
                            break;
                        }
                    }

                    if ((int)subRng.End > (int)subRng.Start)
                    {
                        string txt = (string)subRng.Text;
                        string converted;
                        if (mode == ConvertMode.UnicodeToBijoy)
                            converted = BijoyUnicodeConverter.UnicodeToBijoy(txt);
                        else if (mode == ConvertMode.BijoyToUnicode)
                            converted = BijoyUnicodeConverter.BijoyToUnicode(txt);
                        else if (mode == ConvertMode.EnToBnDigits)
                            converted = BijoyUnicodeConverter.EnglishToBanglaDigits(txt);
                        else if (mode == ConvertMode.BnToEnDigits)
                            converted = BijoyUnicodeConverter.BanglaToEnglishDigits(txt);
                        else
                            converted = BijoyUnicodeConverter.NormalizeBrokenUnicode(txt);

                        int delta = converted.Length - txt.Length;
                        subRng.Text = converted;
                        if (changeFont)
                        {
                            subRng.Font.Name = targetFont;
                            if (!toBijoy)
                            {
                                subRng.Font.NameBi = targetFont;
                            }
                        }
                        totalDelta += delta;
                    }
                }

                if (!entireDocument)
                {
                    doc.Range(origStart, origEnd + totalDelta).Select();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Conversion error: " + ex.Message, "Bijoy Unicode Converter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                try { app.ScreenUpdating = prevScreenUpdating; } catch { }
                try
                {
                    if (startedUndo && undoRec != null)
                    {
                        ((dynamic)undoRec).EndCustomRecord();
                    }
                }
                catch { }
            }
        }
    }
}
