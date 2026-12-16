using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace BijoyUnicodeAddin
{
    public static class BanglaSpellChecker
    {
        private static readonly object SyncRoot = new object();
        private static bool _loaded;
        private static HashSet<string> _words;
        private static Dictionary<string, List<string>> _skeletonIndex;
        private static Dictionary<char, List<string>> _firstCharBuckets;
        private static HashSet<string> _sessionIgnored;

        private static string CustomDictPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BijoyUnicodeAddin",
                    "custom_words.txt");
            }
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            lock (SyncRoot)
            {
                if (_loaded) return;

                _words = new HashSet<string>(StringComparer.Ordinal);
                _skeletonIndex = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                _firstCharBuckets = new Dictionary<char, List<string>>();
                _sessionIgnored = new HashSet<string>(StringComparer.Ordinal);

                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("bn_words.gz"))
                {
                    if (stream != null)
                    {
                        using (var gz = new GZipStream(stream, CompressionMode.Decompress))
                        using (var sr = new StreamReader(gz, Encoding.UTF8))
                        {
                            string line;
                            while ((line = sr.ReadLine()) != null)
                            {
                                string w = line.Trim();
                                if (w.Length >= 2)
                                {
                                    AddWordToIndex(w);
                                }
                            }
                        }
                    }
                }

                // Load user custom dictionary
                if (File.Exists(CustomDictPath))
                {
                    foreach (var raw in File.ReadAllLines(CustomDictPath, Encoding.UTF8))
                    {
                        string w = raw.Trim();
                        if (w.Length >= 2) AddWordToIndex(w);
                    }
                }

                _loaded = true;
            }
        }

        private static void AddWordToIndex(string w)
        {
            if (!_words.Add(w)) return;

            string skel = GetPhoneticSkeleton(w);
            List<string> list;
            if (!_skeletonIndex.TryGetValue(skel, out list))
            {
                list = new List<string>(2);
                _skeletonIndex[skel] = list;
            }
            if (list.Count < 12) list.Add(w);

            char fc = w[0];
            List<string> bucket;
            if (!_firstCharBuckets.TryGetValue(fc, out bucket))
            {
                bucket = new List<string>(256);
                _firstCharBuckets[fc] = bucket;
            }
            bucket.Add(w);
        }

        public static void IgnoreForSession(string unicodeWord)
        {
            EnsureLoaded();
            if (!string.IsNullOrEmpty(unicodeWord))
            {
                _sessionIgnored.Add(unicodeWord.Trim());
            }
        }

        public static void AddToCustomDictionary(string unicodeWord)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(unicodeWord)) return;
            string w = BijoyUnicodeConverter.NormalizeBrokenUnicode(unicodeWord.Trim());
            AddWordToIndex(w);
            try
            {
                string dir = Path.GetDirectoryName(CustomDictPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(CustomDictPath, w + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsBanglaWord(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < 2) return false;
            bool hasBanglaLetter = false;
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                if ((c >= '\u0981' && c <= '\u09DF') && c != '\u09CD') hasBanglaLetter = true;
                if (c < '\u0980' || c > '\u09FF')
                {
                    if (c != '\u200C' && c != '\u200D') return false;
                }
                if (c >= '\u09E6' && c <= '\u09EF') return false; // skip pure numbers/mixed digits
            }
            return hasBanglaLetter;
        }

        public static bool IsCorrect(string unicodeWord)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(unicodeWord)) return true;
            string w = BijoyUnicodeConverter.NormalizeBrokenUnicode(unicodeWord.Trim());
            if (!IsBanglaWord(w)) return true;
            if (_sessionIgnored.Contains(w) || _words.Contains(w)) return true;

            // Strip common Bengali suffixes/inflections if base word is valid
            string[] commonSuffixes = { "\u09B0", "\u09C7\u09B0", "\u09A4\u09C7", "\u0995\u09C7", "\u09DF", "\u099F\u09BF", "\u099F\u09BE", "\u0997\u09C1\u09B2\u09CB", "\u0997\u09C1\u09B2\u09BF", "\u09B8\u09AE\u09C2\u09B9", "\u0993" };
            foreach (var suf in commonSuffixes)
            {
                if (w.Length > suf.Length + 2 && w.EndsWith(suf, StringComparison.Ordinal))
                {
                    string stem = w.Substring(0, w.Length - suf.Length);
                    if (_words.Contains(stem)) return true;
                }
            }
            return false;
        }

        public static List<string> GetSuggestions(string unicodeWord, int maxResults = 8)
        {
            EnsureLoaded();
            var candidates = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(unicodeWord)) return new List<string>();

            string w = BijoyUnicodeConverter.NormalizeBrokenUnicode(unicodeWord.Trim());
            string skel = GetPhoneticSkeleton(w);

            List<string> skelMatches;
            if (_skeletonIndex.TryGetValue(skel, out skelMatches))
            {
                foreach (var m in skelMatches) candidates.Add(m);
            }

            // If still few candidates, search same-first-char bucket within length +- 1..2
            if (candidates.Count < maxResults)
            {
                List<string> bucket;
                if (_firstCharBuckets.TryGetValue(w[0], out bucket))
                {
                    int targetLen = w.Length;
                    int maxDist = targetLen <= 4 ? 1 : 2;
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        string cand = bucket[i];
                        if (Math.Abs(cand.Length - targetLen) <= maxDist)
                        {
                            int d = EditDistance(w, cand, maxDist);
                            if (d <= maxDist)
                            {
                                candidates.Add(cand);
                                if (candidates.Count >= 40) break;
                            }
                        }
                    }
                }
            }

            var scored = new List<KeyValuePair<string, int>>(candidates.Count);
            foreach (var c in candidates)
            {
                scored.Add(new KeyValuePair<string, int>(c, EditDistance(w, c, 4)));
            }
            scored.Sort((a, b) =>
            {
                int cmp = a.Value.CompareTo(b.Value);
                return cmp != 0 ? cmp : Math.Abs(a.Key.Length - w.Length).CompareTo(Math.Abs(b.Key.Length - w.Length));
            });

            var result = new List<string>(Math.Min(maxResults, scored.Count));
            for (int i = 0; i < scored.Count && result.Count < maxResults; i++)
            {
                result.Add(scored[i].Key);
            }
            return result;
        }

        private static string GetPhoneticSkeleton(string w)
        {
            var sb = new StringBuilder(w.Length);
            for (int i = 0; i < w.Length; i++)
            {
                char c = w[i];
                switch (c)
                {
                    case '\u09B6': // শ
                    case '\u09B7': // ষ
                        sb.Append('\u09B8'); // স
                        break;
                    case '\u09A3': // ণ
                        sb.Append('\u09A8'); // ন
                        break;
                    case '\u09C0': // ী
                        sb.Append('\u09BF'); // ি
                        break;
                    case '\u0988': // ঈ
                        sb.Append('\u0987'); // ই
                        break;
                    case '\u09C2': // ূ
                        sb.Append('\u09C1'); // ু
                        break;
                    case '\u098A': // ঊ
                        sb.Append('\u0989'); // উ
                        break;
                    case '\u09DC': // ড়
                    case '\u09DD': // ঢ়
                        sb.Append('\u09B0'); // র
                        break;
                    case '\u09DF': // য়
                        sb.Append('\u09AF'); // য
                        break;
                    case '\u09CE': // ৎ
                        sb.Append('\u09A4'); // ত
                        break;
                    case '\u0999': // ঙ
                        sb.Append('\u0982'); // ং
                        break;
                    case '\u200C':
                    case '\u200D':
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        private static int EditDistance(string s, string t, int limit)
        {
            int n = s.Length;
            int m = t.Length;
            if (Math.Abs(n - m) > limit) return limit + 1;

            int[] prev = new int[m + 1];
            int[] curr = new int[m + 1];
            for (int j = 0; j <= m; j++) prev[j] = j;

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                int minRow = curr[0];
                char sc = s[i - 1];
                for (int j = 1; j <= m; j++)
                {
                    int cost = (sc == t[j - 1]) ? 0 : 1;
                    int val = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
                    curr[j] = val;
                    if (val < minRow) minRow = val;
                }
                if (minRow > limit) return limit + 1;
                var tmp = prev;
                prev = curr;
                curr = tmp;
            }
            return prev[m];
        }
    }
}
