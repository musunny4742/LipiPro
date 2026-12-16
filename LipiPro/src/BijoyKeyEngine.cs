using System;
using System.Collections.Generic;
using System.Windows.Forms;
using BijoyUnicodeAddin;

namespace BanglaKeyboard
{
    public enum KeyboardMode
    {
        English = 0,
        BijoyClassic = 1,
        BijoyUnicode = 2,
        Phonetic = 3
    }

    internal sealed class BijoyKeyEngine
    {
        private readonly Dictionary<char, char> _classicMap = new Dictionary<char, char>();
        private readonly Dictionary<char, string> _unicodeMap = new Dictionary<char, string>();
        private readonly Dictionary<char, string> _hasantaVowelMap = new Dictionary<char, string>();

        // State for live reordering in Bijoy Unicode & conjuncts in Classic
        private readonly List<string> _outHistory = new List<string>();
        private char _pendingPreKarUnicode = '\0'; // 'ি', 'ে', 'ৈ'
        private char _lastFlushedPreKar = '\0';
        private bool _pendingHasantaUnicode = false;
        private char _lastKeyChar = '\0';
        private string _classicBuffer = string.Empty;

        public BijoyKeyEngine()
        {
            InitMaps();
        }

        public void Reset()
        {
            _outHistory.Clear();
            _pendingPreKarUnicode = '\0';
            _lastFlushedPreKar = '\0';
            _pendingHasantaUnicode = false;
            _lastKeyChar = '\0';
            _classicBuffer = string.Empty;
        }

        private void InitMaps()
        {
            // Standard Bijoy Classic (SutonnyMJ) physical key -> SutonnyMJ char
            _classicMap['a'] = '\u201E'; // ৃ
            _classicMap['A'] = '\u00A9'; // © (Ref)
            _classicMap['b'] = 'b';      // ন
            _classicMap['B'] = 'Y';      // ণ
            _classicMap['c'] = '\u2021'; // ‡ (ে)
            _classicMap['C'] = '\u02C6'; // ˆ (ৈ)
            _classicMap['d'] = 'w';      // ি
            _classicMap['D'] = 'x';      // ী
            _classicMap['e'] = 'W';      // ড
            _classicMap['E'] = 'X';      // ঢ
            _classicMap['f'] = 'v';      // া
            _classicMap['F'] = 'A';      // অ
            _classicMap['g'] = '&';      // ্
            _classicMap['G'] = '|';      // ।
            _classicMap['h'] = 'e';      // ব
            _classicMap['H'] = 'f';      // ভ
            _classicMap['i'] = 'n';      // হ
            _classicMap['I'] = 'T';      // ঞ
            _classicMap['j'] = 'K';      // ক
            _classicMap['J'] = 'L';      // খ
            _classicMap['k'] = 'Z';      // ত
            _classicMap['K'] = '_';      // থ
            _classicMap['l'] = '`';      // দ
            _classicMap['L'] = 'a';      // ধ
            _classicMap['m'] = 'g';      // ম
            _classicMap['M'] = 'k';      // শ
            _classicMap['n'] = 'm';      // স
            _classicMap['N'] = 'l';      // ষ
            _classicMap['o'] = 'M';      // গ
            _classicMap['O'] = 'N';      // ঘ
            _classicMap['p'] = 'o';      // ড়
            _classicMap['P'] = 'p';      // ঢ়
            _classicMap['q'] = 'O';      // ঙ
            _classicMap['Q'] = 's';      // ং
            _classicMap['r'] = 'c';      // প
            _classicMap['R'] = 'd';      // ফ
            _classicMap['s'] = 'y';      // ু
            _classicMap['S'] = '~';      // ূ
            _classicMap['t'] = 'U';      // ট
            _classicMap['T'] = 'V';      // ঠ
            _classicMap['u'] = 'R';      // জ
            _classicMap['U'] = 'S';      // ঝ
            _classicMap['v'] = 'i';      // র
            _classicMap['V'] = 'j';      // ল
            _classicMap['w'] = 'h';      // য
            _classicMap['W'] = 'q';      // য়
            _classicMap['x'] = 'I';      // ও
            _classicMap['X'] = '\u0160'; // Š (ৌ part)
            _classicMap['y'] = 'P';      // চ
            _classicMap['Y'] = 'Q';      // ছ
            _classicMap['z'] = '\u00AA'; // ª (্র)
            _classicMap['Z'] = '\u00A8'; // ¨ (্য)
            _classicMap['&'] = 'u';      // ঁ
            _classicMap['\\'] = 'r';     // ৎ
            _classicMap['|'] = 't';      // ঃ
            _classicMap['$'] = '$';      // ৳

            // Standard Bijoy Unicode physical key -> Unicode Bengali
            _unicodeMap['a'] = "\u09C3"; // ৃ
            _unicodeMap['A'] = "\u09B0\u09CD"; // র্ (Ref)
            _unicodeMap['b'] = "\u09A8"; // ন
            _unicodeMap['B'] = "\u09A3"; // ণ
            _unicodeMap['c'] = "\u09C7"; // ে
            _unicodeMap['C'] = "\u09C8"; // ৈ
            _unicodeMap['d'] = "\u09BF"; // ি
            _unicodeMap['D'] = "\u09C0"; // ী
            _unicodeMap['e'] = "\u09A1"; // ড
            _unicodeMap['E'] = "\u09A2"; // ঢ
            _unicodeMap['f'] = "\u09BE"; // া
            _unicodeMap['F'] = "\u0985"; // অ
            _unicodeMap['g'] = "\u09CD"; // ্
            _unicodeMap['G'] = "\u0964"; // ।
            _unicodeMap['h'] = "\u09AC"; // ব
            _unicodeMap['H'] = "\u09AD"; // ভ
            _unicodeMap['i'] = "\u09B9"; // হ
            _unicodeMap['I'] = "\u099E"; // ঞ
            _unicodeMap['j'] = "\u0995"; // ক
            _unicodeMap['J'] = "\u0996"; // খ
            _unicodeMap['k'] = "\u09A4"; // ত
            _unicodeMap['K'] = "\u09A5"; // থ
            _unicodeMap['l'] = "\u09A6"; // দ
            _unicodeMap['L'] = "\u09A7"; // ধ
            _unicodeMap['m'] = "\u09AE"; // ম
            _unicodeMap['M'] = "\u09B6"; // শ
            _unicodeMap['n'] = "\u09B8"; // স
            _unicodeMap['N'] = "\u09B7"; // ষ
            _unicodeMap['o'] = "\u0997"; // গ
            _unicodeMap['O'] = "\u0998"; // ঘ
            _unicodeMap['p'] = "\u09DC"; // ড়
            _unicodeMap['P'] = "\u09DD"; // ঢ়
            _unicodeMap['q'] = "\u0999"; // ঙ
            _unicodeMap['Q'] = "\u0982"; // ং
            _unicodeMap['r'] = "\u09AA"; // প
            _unicodeMap['R'] = "\u09AB"; // ফ
            _unicodeMap['s'] = "\u09C1"; // ু
            _unicodeMap['S'] = "\u09C2"; // ূ
            _unicodeMap['t'] = "\u099F"; // ট
            _unicodeMap['T'] = "\u09A0"; // ঠ
            _unicodeMap['u'] = "\u099C"; // জ
            _unicodeMap['U'] = "\u099D"; // ঝ
            _unicodeMap['v'] = "\u09B0"; // র
            _unicodeMap['V'] = "\u09B2"; // ল
            _unicodeMap['w'] = "\u09AF"; // য
            _unicodeMap['W'] = "\u09DF"; // য়
            _unicodeMap['x'] = "\u0993"; // ও
            _unicodeMap['X'] = "\u09CC"; // ৌ
            _unicodeMap['y'] = "\u099A"; // চ
            _unicodeMap['Y'] = "\u099B"; // ছ
            _unicodeMap['z'] = "\u09CD\u09B0"; // ্র
            _unicodeMap['Z'] = "\u09CD\u09AF"; // ্য
            _unicodeMap['&'] = "\u0981"; // ঁ
            _unicodeMap['\\'] = "\u09CE"; // ৎ
            _unicodeMap['|'] = "\u0983"; // ঃ
            _unicodeMap['$'] = "\u09F3"; // ৳

            for (int i = 0; i <= 9; i++)
            {
                char d = (char)('0' + i);
                _classicMap[d] = d;
                _unicodeMap[d] = ((char)('\u09E6' + i)).ToString();
            }

            // Hasanta ('g') + Kar -> Independent Vowel
            _hasantaVowelMap['f'] = "\u0986"; // আ
            _hasantaVowelMap['d'] = "\u0987"; // ই
            _hasantaVowelMap['D'] = "\u0988"; // ঈ
            _hasantaVowelMap['s'] = "\u0989"; // উ
            _hasantaVowelMap['S'] = "\u098A"; // ঊ
            _hasantaVowelMap['a'] = "\u098B"; // ঋ
            _hasantaVowelMap['c'] = "\u098F"; // এ
            _hasantaVowelMap['C'] = "\u0990"; // ঐ
            _hasantaVowelMap['x'] = "\u0993"; // ও
            _hasantaVowelMap['X'] = "\u0994"; // ঔ
        }

        public static char? KeyToChar(Keys key, bool shift)
        {
            if (key >= Keys.A && key <= Keys.Z)
            {
                char baseChar = (char)('a' + (key - Keys.A));
                return shift ? char.ToUpperInvariant(baseChar) : baseChar;
            }
            if (key >= Keys.D0 && key <= Keys.D9)
            {
                if (!shift) return (char)('0' + (key - Keys.D0));
                switch (key)
                {
                    case Keys.D4: return '$';
                    case Keys.D7: return '&';
                    default: return null;
                }
            }
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
            {
                return (char)('0' + (key - Keys.NumPad0));
            }
            if (key == Keys.OemPipe || key == Keys.Oem5)
            {
                return shift ? '|' : '\\';
            }
            return null;
        }

        private static bool IsConsonantUnicode(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            char c = s[s.Length - 1];
            return (c >= '\u0995' && c <= '\u09B9') || (c >= '\u09DC' && c <= '\u09DF');
        }

        public bool ProcessKey(Keys key, bool shift, KeyboardMode mode, out string toSend, out int backspaces)
        {
            toSend = null;
            backspaces = 0;

            if (key == Keys.Back)
            {
                if (mode == KeyboardMode.BijoyClassic && _classicBuffer.Length > 0)
                {
                    _classicBuffer = _classicBuffer.Substring(0, _classicBuffer.Length - 1);
                }
                else if (_outHistory.Count > 0)
                {
                    _outHistory.RemoveAt(_outHistory.Count - 1);
                }
                _pendingPreKarUnicode = '\0';
                _pendingHasantaUnicode = false;
                _lastKeyChar = '\0';
                return false;
            }

            if (key == Keys.Space || key == Keys.Enter || key == Keys.Tab)
            {
                Reset();
                return false;
            }

            char? chNullable = KeyToChar(key, shift);
            if (!chNullable.HasValue)
            {
                if (key != Keys.ShiftKey && key != Keys.LShiftKey && key != Keys.RShiftKey)
                {
                    Reset();
                }
                return false;
            }

            char ch = chNullable.Value;

            if (mode == KeyboardMode.BijoyClassic)
            {
                return ProcessClassic(ch, out toSend, out backspaces);
            }
            if (mode == KeyboardMode.BijoyUnicode)
            {
                return ProcessUnicode(ch, out toSend, out backspaces);
            }
            return false;
        }

        private bool ProcessClassic(char ch, out string toSend, out int backspaces)
        {
            toSend = null;
            backspaces = 0;

            char mapped;
            if (!_classicMap.TryGetValue(ch, out mapped)) return false;

            // Word-initial 'c' -> '†'
            if (ch == 'c' && _classicBuffer.Length == 0)
            {
                mapped = '\u2020';
            }

            // If previous was 'g' (&) + vowel kar -> independent vowel in Classic (like g+f = Av)
            if (_lastKeyChar == 'g' && ch == 'f' && _classicBuffer.EndsWith("&"))
            {
                backspaces = 1;
                _classicBuffer = _classicBuffer.Substring(0, _classicBuffer.Length - 1) + "Av";
                toSend = "Av";
                _lastKeyChar = ch;
                return true;
            }

            // Convert conjuncts automatically when typing in SutonnyMJ via BijoyUnicodeConverter
            if (_classicBuffer.Length >= 2 && _classicBuffer.EndsWith("&"))
            {
                string prevUni = BijoyUnicodeConverter.BijoyToUnicode(_classicBuffer);
                string nextClassic = _classicBuffer + mapped;
                // Let BijoyUnicodeConverter map known conjuncts cleanly if formed
                string candidate = prevUni + BijoyUnicodeConverter.BijoyToUnicode(mapped.ToString());
                string reBijoy = BijoyUnicodeConverter.UnicodeToBijoy(candidate);
                if (reBijoy != nextClassic && !reBijoy.Contains("&"))
                {
                    backspaces = _classicBuffer.Length;
                    _classicBuffer = reBijoy;
                    toSend = reBijoy;
                    _lastKeyChar = ch;
                    return true;
                }
            }

            _classicBuffer += mapped;
            toSend = mapped.ToString();
            _lastKeyChar = ch;
            return true;
        }

        private bool ProcessUnicode(char ch, out string toSend, out int backspaces)
        {
            toSend = null;
            backspaces = 0;

            string mapped;
            if (!_unicodeMap.TryGetValue(ch, out mapped)) return false;

            // 1. If Hasanta ('g') is pending in memory (nothing sent to Word yet!)
            if (_pendingHasantaUnicode)
            {
                _pendingHasantaUnicode = false;
                string indepVowel;
                if (_hasantaVowelMap.TryGetValue(ch, out indepVowel))
                {
                    // Send independent vowel directly with ZERO backspaces!
                    _pendingPreKarUnicode = '\0';
                    _lastFlushedPreKar = '\0';
                    _outHistory.Add(indepVowel);
                    toSend = indepVowel;
                    _lastKeyChar = ch;
                    return true;
                }

                // Otherwise it's a consonant joining the previous consonant
                string outStr = "\u09CD" + mapped;
                _outHistory.Add("\u09CD");
                _outHistory.Add(mapped);
                if (_pendingPreKarUnicode != '\0')
                {
                    char kar = _pendingPreKarUnicode;
                    _pendingPreKarUnicode = '\0';
                    _lastFlushedPreKar = kar;
                    _outHistory.Add(kar.ToString());
                    outStr += kar;
                }
                else
                {
                    _lastFlushedPreKar = '\0';
                }
                toSend = outStr;
                _lastKeyChar = ch;
                return true;
            }

            // 2. Hasanta ('g') pressed: buffer it in memory instead of sending raw ্ to Word
            if (ch == 'g')
            {
                _pendingHasantaUnicode = true;
                if (_lastFlushedPreKar != '\0' && _outHistory.Count > 0 && _outHistory[_outHistory.Count - 1] == _lastFlushedPreKar.ToString())
                {
                    // Pull back the pre-kar so the conjunct completes before the kar!
                    backspaces = 1;
                    _outHistory.RemoveAt(_outHistory.Count - 1);
                    _pendingPreKarUnicode = _lastFlushedPreKar;
                    _lastFlushedPreKar = '\0';
                }
                _lastKeyChar = ch;
                return true;
            }

            // 3. Pre-base kar ('d'=ি, 'c'=ে, 'C'=ৈ) pressed: buffer in memory!
            if (ch == 'd' || ch == 'c' || ch == 'C')
            {
                _pendingPreKarUnicode = mapped[0];
                _lastFlushedPreKar = '\0';
                _lastKeyChar = ch;
                return true;
            }

            // 4. Consonant typed while pre-base kar is pending -> send consonant + kar together (ZERO backspaces!)
            if (_pendingPreKarUnicode != '\0' && IsConsonantUnicode(mapped))
            {
                char kar = _pendingPreKarUnicode;
                _pendingPreKarUnicode = '\0';
                _lastFlushedPreKar = kar;
                _outHistory.Add(mapped);
                _outHistory.Add(kar.ToString());
                toSend = mapped + kar;
                _lastKeyChar = ch;
                return true;
            }

            // 4b. Rophola ('z' = ্র) or Jophola ('Z' = ্য) after a consonant that already flushed a pre-base kar (e.g. প্রিয়, শ্রেষ্ঠ)
            if ((ch == 'z' || ch == 'Z') && _lastFlushedPreKar != '\0' && _outHistory.Count > 0 && _outHistory[_outHistory.Count - 1] == _lastFlushedPreKar.ToString())
            {
                char kar = _lastFlushedPreKar;
                backspaces = 1;
                _outHistory.RemoveAt(_outHistory.Count - 1);
                _outHistory.Add(mapped);
                _outHistory.Add(kar.ToString());
                toSend = mapped + kar;
                _lastKeyChar = ch;
                return true;
            }

            // 5. Split kars: ে + া -> ো, ে + ৌ -> ৌ
            if (ch == 'f' && _outHistory.Count > 0 && _outHistory[_outHistory.Count - 1] == "\u09C7")
            {
                backspaces = 1;
                _outHistory[_outHistory.Count - 1] = "\u09CB";
                _lastFlushedPreKar = '\0';
                toSend = "\u09CB";
                _lastKeyChar = ch;
                return true;
            }
            if (ch == 'X' && _outHistory.Count > 0 && _outHistory[_outHistory.Count - 1] == "\u09C7")
            {
                backspaces = 1;
                _outHistory[_outHistory.Count - 1] = "\u09CC";
                _lastFlushedPreKar = '\0';
                toSend = "\u09CC";
                _lastKeyChar = ch;
                return true;
            }

            // 6. Ref ('A') typed AFTER consonant -> move র + ্ before the last consonant
            if (ch == 'A' && _outHistory.Count > 0)
            {
                int idx = _outHistory.Count - 1;
                int consIdx = idx;
                while (consIdx >= 0 && !IsConsonantUnicode(_outHistory[consIdx]))
                {
                    consIdx--;
                }
                if (consIdx >= 0)
                {
                    int removeCount = 0;
                    var tail = string.Empty;
                    for (int i = consIdx; i < _outHistory.Count; i++)
                    {
                        removeCount += _outHistory[i].Length;
                        tail += _outHistory[i];
                    }
                    backspaces = removeCount;
                    _outHistory.Insert(consIdx, "\u09B0\u09CD");
                    _lastFlushedPreKar = '\0';
                    toSend = "\u09B0\u09CD" + tail;
                    _lastKeyChar = ch;
                    return true;
                }
            }

            // Flush any orphan pre-kar if a non-consonant is typed
            if (_pendingPreKarUnicode != '\0')
            {
                char kar = _pendingPreKarUnicode;
                _pendingPreKarUnicode = '\0';
                _outHistory.Add(kar.ToString());
                _outHistory.Add(mapped);
                _lastFlushedPreKar = '\0';
                toSend = kar + mapped;
                _lastKeyChar = ch;
                return true;
            }

            _lastFlushedPreKar = '\0';
            _outHistory.Add(mapped);
            toSend = mapped;
            _lastKeyChar = ch;
            return true;
        }
    }
}
