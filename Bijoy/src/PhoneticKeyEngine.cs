using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace BanglaKeyboard
{
    internal sealed class PhoneticKeyEngine
    {
        private string _romanBuffer = string.Empty;
        private string _lastBangla = string.Empty;

        private static readonly List<KeyValuePair<string, string>> Rules = new List<KeyValuePair<string, string>>
        {
            // Conjuncts & multi-char phonetic sequences (longest first)
            new KeyValuePair<string, string>("ksh", "\u0995\u09CD\u09B7"), // ক্ষ
            new KeyValuePair<string, string>("kkh", "\u0995\u09CD\u09B7"),
            new KeyValuePair<string, string>("ngk", "\u0999\u09CD\u0995"),
            new KeyValuePair<string, string>("ngg", "\u0999\u09CD\u0997"),
            new KeyValuePair<string, string>("nch", "\u099E\u09CD\u099A"),
            new KeyValuePair<string, string>("nj",  "\u099E\u09CD\u099C"),
            new KeyValuePair<string, string>("ndh", "\u09A8\u09CD\u09A7"),
            new KeyValuePair<string, string>("nth", "\u09A8\u09CD\u09A5"),
            new KeyValuePair<string, string>("nt",  "\u09A8\u09CD\u09A4"),
            new KeyValuePair<string, string>("nd",  "\u09A8\u09CD\u09A6"),
            new KeyValuePair<string, string>("mb",  "\u09AE\u09CD\u09AC"),
            new KeyValuePair<string, string>("mp",  "\u09AE\u09CD\u09AA"),
            new KeyValuePair<string, string>("st",  "\u09B8\u09CD\u09A4"),
            new KeyValuePair<string, string>("sp",  "\u09B8\u09CD\u09AA"),
            new KeyValuePair<string, string>("sk",  "\u09B8\u09CD\u0995"),
            new KeyValuePair<string, string>("chh", "\u099B"),
            new KeyValuePair<string, string>("ch",  "\u099A"),
            new KeyValuePair<string, string>("sh",  "\u09B6"),
            new KeyValuePair<string, string>("Sh",  "\u09B7"),
            new KeyValuePair<string, string>("kh",  "\u0996"),
            new KeyValuePair<string, string>("gh",  "\u0998"),
            new KeyValuePair<string, string>("jh",  "\u099D"),
            new KeyValuePair<string, string>("Th",  "\u09A0"),
            new KeyValuePair<string, string>("Dh",  "\u09A2"),
            new KeyValuePair<string, string>("th",  "\u09A5"),
            new KeyValuePair<string, string>("dh",  "\u09A7"),
            new KeyValuePair<string, string>("ph",  "\u09AB"),
            new KeyValuePair<string, string>("bh",  "\u09AD"),
            new KeyValuePair<string, string>("ng",  "\u0982"),
            new KeyValuePair<string, string>("oi",  "\u0990"),
            new KeyValuePair<string, string>("ou",  "\u0994"),
            new KeyValuePair<string, string>("OI",  "\u0990"),
            new KeyValuePair<string, string>("OU",  "\u0994"),
            new KeyValuePair<string, string>("oo",  "\u09C1"),
            new KeyValuePair<string, string>("ee",  "\u09C0"),
            new KeyValuePair<string, string>("aa",  "\u09BE"),
            new KeyValuePair<string, string>("rri", "\u098B"),
            new KeyValuePair<string, string>("k",   "\u0995"),
            new KeyValuePair<string, string>("g",   "\u0997"),
            new KeyValuePair<string, string>("c",   "\u099A"),
            new KeyValuePair<string, string>("j",   "\u099C"),
            new KeyValuePair<string, string>("T",   "\u099F"),
            new KeyValuePair<string, string>("D",   "\u09A1"),
            new KeyValuePair<string, string>("N",   "\u09A3"),
            new KeyValuePair<string, string>("t",   "\u09A4"),
            new KeyValuePair<string, string>("d",   "\u09A6"),
            new KeyValuePair<string, string>("n",   "\u09A8"),
            new KeyValuePair<string, string>("p",   "\u09AA"),
            new KeyValuePair<string, string>("f",   "\u09AB"),
            new KeyValuePair<string, string>("b",   "\u09AC"),
            new KeyValuePair<string, string>("v",   "\u09AD"),
            new KeyValuePair<string, string>("m",   "\u09AE"),
            new KeyValuePair<string, string>("z",   "\u09AF"),
            new KeyValuePair<string, string>("y",   "\u09DF"),
            new KeyValuePair<string, string>("r",   "\u09B0"),
            new KeyValuePair<string, string>("l",   "\u09B2"),
            new KeyValuePair<string, string>("S",   "\u09B6"),
            new KeyValuePair<string, string>("s",   "\u09B8"),
            new KeyValuePair<string, string>("h",   "\u09B9"),
            new KeyValuePair<string, string>("R",   "\u09DC"),
            new KeyValuePair<string, string>("w",   "\u09AC"),
            new KeyValuePair<string, string>(".",   "\u0964")
        };

        public void Reset()
        {
            _romanBuffer = string.Empty;
            _lastBangla = string.Empty;
        }

        public bool ProcessKey(Keys key, bool shift, out string toSend, out int backspaces)
        {
            toSend = null;
            backspaces = 0;

            if (key == Keys.Back)
            {
                if (_romanBuffer.Length > 0)
                {
                    _romanBuffer = _romanBuffer.Substring(0, _romanBuffer.Length - 1);
                    string next = Transliterate(_romanBuffer);
                    backspaces = _lastBangla.Length;
                    _lastBangla = next;
                    toSend = next;
                    return true;
                }
                return false;
            }

            if (key == Keys.Space || key == Keys.Enter || key == Keys.Tab)
            {
                Reset();
                return false;
            }

            char? ch = BijoyKeyEngine.KeyToChar(key, shift);
            if (!ch.HasValue)
            {
                if (key == Keys.OemPeriod && !shift) ch = '.';
                else
                {
                    if (key != Keys.ShiftKey && key != Keys.LShiftKey && key != Keys.RShiftKey) Reset();
                    return false;
                }
            }

            char c = ch.Value;
            if (c >= '0' && c <= '9')
            {
                Reset();
                toSend = ((char)('\u09E6' + (c - '0'))).ToString();
                return true;
            }

            if (c == '.')
            {
                Reset();
                toSend = "\u0964";
                return true;
            }

            _romanBuffer += c;
            string bangla = Transliterate(_romanBuffer);
            backspaces = _lastBangla.Length;
            _lastBangla = bangla;
            toSend = bangla;
            return true;
        }

        private static bool IsConsonant(char c)
        {
            return (c >= '\u0995' && c <= '\u09B9') || (c >= '\u09DC' && c <= '\u09DF');
        }

        public static string Transliterate(string roman)
        {
            if (string.IsNullOrEmpty(roman)) return string.Empty;
            var sb = new StringBuilder(roman.Length);
            int i = 0;
            int n = roman.Length;
            bool afterConsonant = false;

            while (i < n)
            {
                // Vowels & vowel signs (context-sensitive)
                char c = roman[i];
                if (c == 'a' || c == 'A' || c == 'i' || c == 'I' || c == 'u' || c == 'U' || c == 'e' || c == 'E' || c == 'o' || c == 'O')
                {
                    if (i + 1 < n)
                    {
                        string two = roman.Substring(i, 2);
                        if (two == "oi" || two == "OI")
                        {
                            sb.Append(afterConsonant ? "\u09C8" : "\u0990");
                            afterConsonant = false;
                            i += 2;
                            continue;
                        }
                        if (two == "ou" || two == "OU")
                        {
                            sb.Append(afterConsonant ? "\u09CC" : "\u0994");
                            afterConsonant = false;
                            i += 2;
                            continue;
                        }
                        if (two == "aa")
                        {
                            sb.Append(afterConsonant ? "\u09BE" : "\u0986");
                            afterConsonant = false;
                            i += 2;
                            continue;
                        }
                        if (two == "ee" || two == "ii")
                        {
                            sb.Append(afterConsonant ? "\u09C0" : "\u0988");
                            afterConsonant = false;
                            i += 2;
                            continue;
                        }
                        if (two == "oo" || two == "uu")
                        {
                            sb.Append(afterConsonant ? "\u09C2" : "\u098A");
                            afterConsonant = false;
                            i += 2;
                            continue;
                        }
                    }

                    if (c == 'a') sb.Append(afterConsonant ? "\u09BE" : "\u0986");
                    else if (c == 'A') sb.Append(afterConsonant ? "\u09BE" : "\u0986");
                    else if (c == 'i') sb.Append(afterConsonant ? "\u09BF" : "\u0987");
                    else if (c == 'I') sb.Append(afterConsonant ? "\u09C0" : "\u0988");
                    else if (c == 'u') sb.Append(afterConsonant ? "\u09C1" : "\u0989");
                    else if (c == 'U') sb.Append(afterConsonant ? "\u09C2" : "\u098A");
                    else if (c == 'e' || c == 'E') sb.Append(afterConsonant ? "\u09C7" : "\u098F");
                    else if (c == 'o') sb.Append(afterConsonant ? "\u09CB" : "\u0985");
                    else if (c == 'O') sb.Append(afterConsonant ? "\u09CB" : "\u0993");

                    afterConsonant = false;
                    i++;
                    continue;
                }

                bool matched = false;
                for (int r = 0; r < Rules.Count; r++)
                {
                    string key = Rules[r].Key;
                    if (i + key.Length <= n && string.CompareOrdinal(roman, i, key, 0, key.Length) == 0)
                    {
                        string val = Rules[r].Value;
                        // If two consonants in a row without vowel, check if Rophola/Jophola
                        if (afterConsonant && key == "r")
                        {
                            sb.Append("\u09CD\u09B0");
                        }
                        else if (afterConsonant && key == "y")
                        {
                            sb.Append("\u09CD\u09AF");
                        }
                        else
                        {
                            sb.Append(val);
                        }
                        afterConsonant = val.Length > 0 && IsConsonant(val[val.Length - 1]);
                        i += key.Length;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    sb.Append(c);
                    afterConsonant = false;
                    i++;
                }
            }
            return sb.ToString();
        }
    }
}
