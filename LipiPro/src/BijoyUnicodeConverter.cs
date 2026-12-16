using System;
using System.Collections.Generic;
using System.Text;

namespace BijoyUnicodeAddin
{
    public static class BijoyUnicodeConverter
    {
        private sealed class MapEntry
        {
            public readonly string Src;
            public readonly string Dst;
            public MapEntry(string src, string dst)
            {
                Src = src;
                Dst = dst;
            }
        }

        private static readonly List<MapEntry> U2BMap;
        private static readonly List<MapEntry> B2UMap;

        private const char RefMarker = '\uE001';
        private const char RaJopholaMarker = '\uE002';

        static BijoyUnicodeConverter()
        {
            var pairs = new List<KeyValuePair<string, string>>
            {
                // 3-letter conjuncts
                new KeyValuePair<string, string>("\u0995\u09CD\u09B7\u09CD\u09AE", "\u00B2"),       // ক্ষ্ম
                new KeyValuePair<string, string>("\u0995\u09CD\u09B7\u09CD\u09A3", "\u00B6\u00E8"), // ক্ষ্ণ
                new KeyValuePair<string, string>("\u0999\u09CD\u0995\u09CD\u09B7", "\u2022\u00B6"), // ঙ্ক্ষ
                new KeyValuePair<string, string>("\u099C\u09CD\u099C\u09CD\u09AC", "\u00BE\u00A1"), // জ্জ্ব
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A4\u09CD\u09B0", "\u00AF\u00BF"), // স্ত্র
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A4\u09CD\u09AC", "\u00AF\u00CD\u00A1"), // স্ত্ব
                new KeyValuePair<string, string>("\u09B8\u09CD\u09AA\u09CD\u09B0", "\u00AFc\u00AA"), // স্প্র
                new KeyValuePair<string, string>("\u09B8\u09CD\u0995\u09CD\u09B0", "\u00AF\u0152"), // স্ক্র
                new KeyValuePair<string, string>("\u09B8\u09CD\u099F\u09CD\u09B0", "\u00F7\u00AA"), // স্ট্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A4\u09CD\u09B0", "\u0161\u00BF"), // ন্ত্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u099F\u09CD\u09B0", "\u203AU\u00AA"), // ন্ট্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A1\u09CD\u09B0", "\u00DB\u00AA"), // ন্ড্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A6\u09CD\u09AC", "\u203A\u00D8"), // ন্দ্ব
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A6\u09CD\u09B0", "\u203A`\u00AA"), // ন্দ্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A4\u09CD\u09AC", "\u0161\u00CD\u00A1"), // ন্ত্ব
                new KeyValuePair<string, string>("\u09A4\u09CD\u09A4\u09CD\u09AC", "\u00CB\u00A1"), // ত্ত্ব
                new KeyValuePair<string, string>("\u09A6\u09CD\u09A7\u09CD\u09AC", "\u00D7\u00A1"), // দ্ধ্ব
                new KeyValuePair<string, string>("\u09A6\u09CD\u09AD\u09CD\u09B0", "\u2122\u00A3"), // দ্ভ্র
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AA\u09CD\u09B0", "\u00A4c\u00AA"), // ম্প্র
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AA\u09CD\u09B2", "\u00A4c\u00AC"), // ম্প্ল
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AD\u09CD\u09B0", "\u00A4\u00A3"), // ম্ভ্র
                new KeyValuePair<string, string>("\u09B2\u09CD\u09AD", "j\u00A2"), // ল্ভ

                // Ka-varga
                new KeyValuePair<string, string>("\u0995\u09CD\u0995", "\u00B0"),       // ক্ক
                new KeyValuePair<string, string>("\u0995\u09CD\u099F", "\u00B1"),       // ক্ট
                new KeyValuePair<string, string>("\u0995\u09CD\u09A4", "\u00B3"),       // ক্ত
                new KeyValuePair<string, string>("\u0995\u09CD\u09AC", "K\u00A1"),      // ক্ব
                new KeyValuePair<string, string>("\u0995\u09CD\u09AE", "\u00B4"),       // ক্ম
                new KeyValuePair<string, string>("\u0995\u09CD\u09B0", "\u00B5"),       // ক্র
                new KeyValuePair<string, string>("\u0995\u09CD\u09B2", "K\u00AC"),      // ক্ল
                new KeyValuePair<string, string>("\u0995\u09CD\u09B7", "\u00B6"),       // ক্ষ
                new KeyValuePair<string, string>("\u0995\u09CD\u09B8", "\u00B7"),       // ক্স
                new KeyValuePair<string, string>("\u0997\u09CD\u09A7", "\u00BB"),       // গ্ধ
                new KeyValuePair<string, string>("\u0997\u09CD\u09A8", "M\u0153"),      // গ্ন
                new KeyValuePair<string, string>("\u0997\u09CD\u09AC", "M\u00A1"),      // গ্ব
                new KeyValuePair<string, string>("\u0997\u09CD\u09AE", "M\u00A5"),      // গ্ম
                new KeyValuePair<string, string>("\u0997\u09CD\u09B0", "M\u00D6"),      // গ্র
                new KeyValuePair<string, string>("\u0997\u09CD\u09B2", "M\u00F8"),      // গ্ল
                new KeyValuePair<string, string>("\u0998\u09CD\u09A8", "N\u0153"),      // ঘ্ন
                new KeyValuePair<string, string>("\u0998\u09CD\u09B0", "N\u00AA"),      // ঘ্র
                new KeyValuePair<string, string>("\u0999\u09CD\u0995", "\u00BC"),       // ঙ্ক
                new KeyValuePair<string, string>("\u0999\u09CD\u0997", "\u00BD"),       // ঙ্গ
                new KeyValuePair<string, string>("\u0999\u09CD\u0996", "\u2022L"),      // ঙ্খ
                new KeyValuePair<string, string>("\u0999\u09CD\u0998", "\u2022N"),      // ঙ্ঘ
                new KeyValuePair<string, string>("\u0999\u09CD\u09AE", "O\u00A5"),      // ঙ্ম

                // Cha-varga
                new KeyValuePair<string, string>("\u099A\u09CD\u099A", "\u201DP"),      // চ্চ
                new KeyValuePair<string, string>("\u099A\u09CD\u099B", "\u201DQ"),      // চ্ছ
                new KeyValuePair<string, string>("\u099A\u09CD\u099E", "\u201DT"),      // চ্ঞ
                new KeyValuePair<string, string>("\u099C\u09CD\u099C", "\u00BE"),       // জ্জ
                new KeyValuePair<string, string>("\u099C\u09CD\u099D", "\u00C0"),       // জ্ঝ
                new KeyValuePair<string, string>("\u099C\u09CD\u099E", "\u00C1"),       // জ্ঞ
                new KeyValuePair<string, string>("\u099C\u09CD\u09AC", "R\u00A1"),      // জ্ব
                new KeyValuePair<string, string>("\u099C\u09CD\u09B0", "R\u00AA"),      // জ্র
                new KeyValuePair<string, string>("\u099E\u09CD\u099A", "\u00C2"),       // ঞ্চ
                new KeyValuePair<string, string>("\u099E\u09CD\u099B", "\u00C3"),       // ঞ্ছ
                new KeyValuePair<string, string>("\u099E\u09CD\u099C", "\u00C4"),       // ঞ্জ
                new KeyValuePair<string, string>("\u099E\u09CD\u099D", "\u00C5"),       // ঞ্ঝ

                // Ta-varga (retroflex)
                new KeyValuePair<string, string>("\u099F\u09CD\u099F", "\u00C6"),       // ট্ট
                new KeyValuePair<string, string>("\u099F\u09CD\u09AC", "U\u00A1"),      // ট্ব
                new KeyValuePair<string, string>("\u099F\u09CD\u09AE", "U\u00A5"),      // ট্ম
                new KeyValuePair<string, string>("\u099F\u09CD\u09B0", "U\u00AA"),      // ট্র
                new KeyValuePair<string, string>("\u09A1\u09CD\u09A1", "\u00C7"),       // ড্ড
                new KeyValuePair<string, string>("\u09A1\u09CD\u09B0", "W\u00AA"),      // ড্র
                new KeyValuePair<string, string>("\u09A3\u09CD\u099F", "\u00C8"),       // ণ্ট
                new KeyValuePair<string, string>("\u09A3\u09CD\u09A0", "\u00C9"),       // ণ্ঠ
                new KeyValuePair<string, string>("\u09A3\u09CD\u09A1", "\u00D0"),       // ণ্ড
                new KeyValuePair<string, string>("\u09A3\u09CD\u09A3", "Y\u0153"),      // ণ্ণ
                new KeyValuePair<string, string>("\u09A3\u09CD\u09AE", "Y\u00A5"),      // ণ্ম
                new KeyValuePair<string, string>("\u09A3\u09CD\u09AC", "Y\u00A1"),      // ণ্ব

                // Ta-varga (dental)
                new KeyValuePair<string, string>("\u09A4\u09CD\u09A4", "\u00CB"),       // ত্ত
                new KeyValuePair<string, string>("\u09A4\u09CD\u09A5", "\u00CC"),       // ত্থ
                new KeyValuePair<string, string>("\u09A4\u09CD\u09A8", "Z\u0153"),      // ত্ন
                new KeyValuePair<string, string>("\u09A4\u09CD\u09AC", "Z\u00A1"),      // ত্ব
                new KeyValuePair<string, string>("\u09A4\u09CD\u09AE", "\u00CD"),       // ত্ম
                new KeyValuePair<string, string>("\u09A4\u09CD\u09B0", "\u00CE"),       // ত্র
                new KeyValuePair<string, string>("\u09A5\u09CD\u09B0", "_\u00AA"),      // থ্র
                new KeyValuePair<string, string>("\u09A6\u09CD\u0997", "\u02DC\u004D"), // দ্গ
                new KeyValuePair<string, string>("\u09A6\u09CD\u0998", "\u02DC\u004E"), // দ্ঘ
                new KeyValuePair<string, string>("\u09A6\u09CD\u09A6", "\u00CF"),       // দ্দ
                new KeyValuePair<string, string>("\u09A6\u09CD\u09A7", "\u00D7"),       // দ্ধ
                new KeyValuePair<string, string>("\u09A6\u09CD\u09AC", "\u00D8"),       // দ্ব
                new KeyValuePair<string, string>("\u09A6\u09CD\u09AD", "\u2122\u00A2"), // দ্ভ
                new KeyValuePair<string, string>("\u09A6\u09CD\u09AE", "\u00D9"),       // দ্ম
                new KeyValuePair<string, string>("\u09A6\u09CD\u09B0", "`\u00AA"),      // দ্র
                new KeyValuePair<string, string>("\u09A7\u09CD\u09A8", "a\u0153"),      // ধ্ন
                new KeyValuePair<string, string>("\u09A7\u09CD\u09AC", "a\u00A1"),      // ধ্ব
                new KeyValuePair<string, string>("\u09A7\u09CD\u09B0", "a\u00AA"),      // ধ্র
                new KeyValuePair<string, string>("\u09A8\u09CD\u099F", "\u203AU"),      // ন্ট
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A0", "\u00DA"),       // ন্ঠ
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A1", "\u00DB"),       // ন্ড
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A4", "\u0161\u00CD"), // ন্ত
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A5", "\u0161\u2019"), // ন্থ
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A6", "\u203A`"),      // ন্দ
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A7", "\u00DC"),       // ন্ধ
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A8", "b\u0153"),      // ন্ন
                new KeyValuePair<string, string>("\u09A8\u09CD\u09AC", "b\u00A1"),      // ন্ব
                new KeyValuePair<string, string>("\u09A8\u09CD\u09AE", "b\u00A5"),      // ন্ম
                new KeyValuePair<string, string>("\u09A8\u09CD\u09B8", "\u00DD"),       // ন্স

                // Pa-varga
                new KeyValuePair<string, string>("\u09AA\u09CD\u099F", "\u00DE"),       // প্ট
                new KeyValuePair<string, string>("\u09AA\u09CD\u09A4", "\u00DF"),       // প্ত
                new KeyValuePair<string, string>("\u09AA\u09CD\u09A8", "c\u0153"),      // প্ন
                new KeyValuePair<string, string>("\u09AA\u09CD\u09AA", "\u00E0"),       // প্প
                new KeyValuePair<string, string>("\u09AA\u09CD\u09B0", "c\u00D6"),      // প্র
                new KeyValuePair<string, string>("\u09AA\u09CD\u09B2", "c\u00F8"),      // প্ল
                new KeyValuePair<string, string>("\u09AA\u09CD\u09B8", "\u00E1"),       // প্স
                new KeyValuePair<string, string>("\u09AB\u09CD\u09B0", "d\u00AB"),      // ফ্র
                new KeyValuePair<string, string>("\u09AB\u09CD\u09B2", "d\u00AC"),      // ফ্ল
                new KeyValuePair<string, string>("\u09AC\u09CD\u099C", "\u00E2"),       // ব্জ
                new KeyValuePair<string, string>("\u09AC\u09CD\u09A6", "\u00E3"),       // ব্দ
                new KeyValuePair<string, string>("\u09AC\u09CD\u09A7", "\u00E4"),       // ব্ধ
                new KeyValuePair<string, string>("\u09AC\u09CD\u09AC", "e\u00A1"),      // ব্ব
                new KeyValuePair<string, string>("\u09AC\u09CD\u09B0", "e\u00AA"),      // ব্র
                new KeyValuePair<string, string>("\u09AC\u09CD\u09B2", "e\u00F8"),      // ব্ল
                new KeyValuePair<string, string>("\u09AD\u09CD\u09B0", "\u00E5"),       // ভ্র
                new KeyValuePair<string, string>("\u09AE\u09CD\u09A8", "g\u0153"),      // ম্ন
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AA", "\u00A4c"),      // ম্প
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AB", "\u00E7"),       // ম্ফ
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AC", "\u00A4^"),      // ম্ব
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AD", "\u00A4\u00A2"), // ম্ভ
                new KeyValuePair<string, string>("\u09AE\u09CD\u09AE", "g\u00A5"),      // ম্ম
                new KeyValuePair<string, string>("\u09AE\u09CD\u09B0", "g\u00AA"),      // ম্র
                new KeyValuePair<string, string>("\u09AE\u09CD\u09B2", "g\u00AC"),      // ম্ল

                // Ya..Ha
                new KeyValuePair<string, string>("\u09B2\u09CD\u0995", "\u00E9"),       // ল্ক
                new KeyValuePair<string, string>("\u09B2\u09CD\u0997", "\u00EA"),       // ল্গ
                new KeyValuePair<string, string>("\u09B2\u09CD\u099F", "\u00EB"),       // ল্ট
                new KeyValuePair<string, string>("\u09B2\u09CD\u09A1", "\u00EC"),       // ল্ড
                new KeyValuePair<string, string>("\u09B2\u09CD\u09AA", "\u00ED"),       // ল্প
                new KeyValuePair<string, string>("\u09B2\u09CD\u09AB", "\u00EE"),       // ল্ফ
                new KeyValuePair<string, string>("\u09B2\u09CD\u09AC", "j\u00A1"),      // ল্ব
                new KeyValuePair<string, string>("\u09B2\u09CD\u09AE", "j\u00A5"),      // ল্ম
                new KeyValuePair<string, string>("\u09B2\u09CD\u09B2", "j\u00F8"),      // ল্ল
                new KeyValuePair<string, string>("\u09B6\u09CD\u099A", "\u00F0"),       // শ্চ
                new KeyValuePair<string, string>("\u09B6\u09CD\u099B", "\u00F1"),       // শ্ছ
                new KeyValuePair<string, string>("\u09B6\u09CD\u09A8", "k\u0153"),      // শ্ন
                new KeyValuePair<string, string>("\u09B6\u09CD\u09AC", "k\u00A1"),      // শ্ব
                new KeyValuePair<string, string>("\u09B6\u09CD\u09AE", "k\u00A5"),      // শ্ম
                new KeyValuePair<string, string>("\u09B6\u09CD\u09B0", "k\u00D6"),      // শ্র
                new KeyValuePair<string, string>("\u09B6\u09CD\u09B2", "k\u00F8"),      // শ্ল
                new KeyValuePair<string, string>("\u09B7\u09CD\u0995", "\u00AEK"),      // ষ্ক
                new KeyValuePair<string, string>("\u09B7\u09CD\u099F", "\u00F3"),       // ষ্ট
                new KeyValuePair<string, string>("\u09B7\u09CD\u09A0", "\u00F4"),       // ষ্ঠ
                new KeyValuePair<string, string>("\u09B7\u09CD\u09A3", "\u00F2"),       // ষ্ণ
                new KeyValuePair<string, string>("\u09B7\u09CD\u09AA", "\u00AEc"),      // ষ্প
                new KeyValuePair<string, string>("\u09B7\u09CD\u09AB", "\u00F5"),       // ষ্ফ
                new KeyValuePair<string, string>("\u09B7\u09CD\u09AC", "l\u00A1"),      // ষ্ব
                new KeyValuePair<string, string>("\u09B7\u09CD\u09AE", "\u00AEg"),      // ষ্ম
                new KeyValuePair<string, string>("\u09B8\u09CD\u0995", "\u00AFK"),      // স্ক
                new KeyValuePair<string, string>("\u09B8\u09CD\u0996", "\u00F6"),       // স্খ
                new KeyValuePair<string, string>("\u09B8\u09CD\u099F", "\u00F7"),       // স্ট
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A4", "\u00AF\u00CD"), // স্ত
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A5", "\u00AF\u2019"), // স্থ
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A8", "m\u0153"),      // স্ন
                new KeyValuePair<string, string>("\u09B8\u09CD\u09AA", "\u00AFc"),      // স্প
                new KeyValuePair<string, string>("\u09B8\u09CD\u09AB", "\u00F9"),       // স্ফ
                new KeyValuePair<string, string>("\u09B8\u09CD\u09AC", "m\u00A1"),      // স্ব
                new KeyValuePair<string, string>("\u09B8\u09CD\u09AE", "\u00AFg"),      // স্ম
                new KeyValuePair<string, string>("\u09B8\u09CD\u09B0", "m\u00D6"),      // স্র
                new KeyValuePair<string, string>("\u09B8\u09CD\u09B2", "m\u00F8"),      // স্ল
                new KeyValuePair<string, string>("\u09B9\u09CD\u09A3", "n\u00E8"),      // হ্ণ
                new KeyValuePair<string, string>("\u09B9\u09CD\u09A8", "\u00FD"),       // হ্ন
                new KeyValuePair<string, string>("\u09B9\u09CD\u09AC", "n\u00A1"),      // হ্ব
                new KeyValuePair<string, string>("\u09B9\u09CD\u09AE", "\u00FE"),       // হ্ম
                new KeyValuePair<string, string>("\u09B9\u09CD\u09B2", "n\u00AC"),      // হ্ল
                new KeyValuePair<string, string>("\u09B9\u09C3", "\u00FC"),             // হৃ
                new KeyValuePair<string, string>("\u09DC\u09CD\u0997", "o&M"),          // ড়্গ

                // Special consonant+vowel ligatures
                new KeyValuePair<string, string>("\u0997\u09C1", "\u00B8"),             // গু
                new KeyValuePair<string, string>("\u09B0\u09C1", "i\u00E6"),            // রু
                new KeyValuePair<string, string>("\u09B0\u09C2", "i\u0192"),            // রূ
                new KeyValuePair<string, string>("\u09B6\u09C1", "\u00EF"),             // শু
                new KeyValuePair<string, string>("\u09B9\u09C1", "\u00FB"),             // হু
                new KeyValuePair<string, string>("\u09A4\u09C1", "Zz"),                 // তু
                new KeyValuePair<string, string>("\u09A6\u09C1", "`z"),                 // দু
                new KeyValuePair<string, string>("\u09AD\u09C1", "fz"),                 // ভু
                new KeyValuePair<string, string>("\u09B8\u09CD\u09A4\u09C1", "\u00AF\u2018"), // স্তু
                new KeyValuePair<string, string>("\u09A8\u09CD\u09A4\u09C1", "\u0161\u2018"), // ন্তু

                // Pholas
                new KeyValuePair<string, string>("\u09CD\u09AF", "\u00A8"),             // ্য
                new KeyValuePair<string, string>("\u09CD\u09B0", "\u00AA"),             // ্র
                new KeyValuePair<string, string>("\u09CD\u09AC", "\u00A1"),             // ্ব
                new KeyValuePair<string, string>("\u09CD\u09AE", "\u00A5"),             // ্ম
                new KeyValuePair<string, string>("\u09CD\u09A8", "\u0153"),             // ্ন
                new KeyValuePair<string, string>("\u09CD\u09B2", "\u00AC"),             // ্ল

                // Independent Vowels
                new KeyValuePair<string, string>("\u0985", "A"),
                new KeyValuePair<string, string>("\u0986", "Av"),
                new KeyValuePair<string, string>("\u0987", "B"),
                new KeyValuePair<string, string>("\u0988", "C"),
                new KeyValuePair<string, string>("\u0989", "D"),
                new KeyValuePair<string, string>("\u098A", "E"),
                new KeyValuePair<string, string>("\u098B", "F"),
                new KeyValuePair<string, string>("\u098F", "G"),
                new KeyValuePair<string, string>("\u0990", "H"),
                new KeyValuePair<string, string>("\u0993", "I"),
                new KeyValuePair<string, string>("\u0994", "J"),

                // Consonants
                new KeyValuePair<string, string>("\u0995", "K"),
                new KeyValuePair<string, string>("\u0996", "L"),
                new KeyValuePair<string, string>("\u0997", "M"),
                new KeyValuePair<string, string>("\u0998", "N"),
                new KeyValuePair<string, string>("\u0999", "O"),
                new KeyValuePair<string, string>("\u099A", "P"),
                new KeyValuePair<string, string>("\u099B", "Q"),
                new KeyValuePair<string, string>("\u099C", "R"),
                new KeyValuePair<string, string>("\u099D", "S"),
                new KeyValuePair<string, string>("\u099E", "T"),
                new KeyValuePair<string, string>("\u099F", "U"),
                new KeyValuePair<string, string>("\u09A0", "V"),
                new KeyValuePair<string, string>("\u09A1", "W"),
                new KeyValuePair<string, string>("\u09A2", "X"),
                new KeyValuePair<string, string>("\u09A3", "Y"),
                new KeyValuePair<string, string>("\u09A4", "Z"),
                new KeyValuePair<string, string>("\u09A5", "_"),
                new KeyValuePair<string, string>("\u09A6", "`"),
                new KeyValuePair<string, string>("\u09A7", "a"),
                new KeyValuePair<string, string>("\u09A8", "b"),
                new KeyValuePair<string, string>("\u09AA", "c"),
                new KeyValuePair<string, string>("\u09AB", "d"),
                new KeyValuePair<string, string>("\u09AC", "e"),
                new KeyValuePair<string, string>("\u09AD", "f"),
                new KeyValuePair<string, string>("\u09AE", "g"),
                new KeyValuePair<string, string>("\u09AF", "h"),
                new KeyValuePair<string, string>("\u09B0", "i"),
                new KeyValuePair<string, string>("\u09B2", "j"),
                new KeyValuePair<string, string>("\u09B6", "k"),
                new KeyValuePair<string, string>("\u09B7", "l"),
                new KeyValuePair<string, string>("\u09B8", "m"),
                new KeyValuePair<string, string>("\u09B9", "n"),
                new KeyValuePair<string, string>("\u09DC", "o"),
                new KeyValuePair<string, string>("\u09DD", "p"),
                new KeyValuePair<string, string>("\u09DF", "q"),
                new KeyValuePair<string, string>("\u09CE", "r"),
                new KeyValuePair<string, string>("\u0982", "s"),
                new KeyValuePair<string, string>("\u0983", "t"),
                new KeyValuePair<string, string>("\u0981", "u"),

                // Vowel signs
                new KeyValuePair<string, string>("\u09BE", "v"),
                new KeyValuePair<string, string>("\u09BF", "w"),
                new KeyValuePair<string, string>("\u09C0", "x"),
                new KeyValuePair<string, string>("\u09C1", "y"),
                new KeyValuePair<string, string>("\u09C2", "~"),
                new KeyValuePair<string, string>("\u09C3", "\u201E"),
                new KeyValuePair<string, string>("\u09C7", "\u2021"),
                new KeyValuePair<string, string>("\u09C8", "\u02C6"),
                new KeyValuePair<string, string>("\u09D7", "\u0160"),
                new KeyValuePair<string, string>("\u09CD", "&"),

                // Digits & Punctuation
                new KeyValuePair<string, string>("\u09E6", "0"),
                new KeyValuePair<string, string>("\u09E7", "1"),
                new KeyValuePair<string, string>("\u09E8", "2"),
                new KeyValuePair<string, string>("\u09E9", "3"),
                new KeyValuePair<string, string>("\u09EA", "4"),
                new KeyValuePair<string, string>("\u09EB", "5"),
                new KeyValuePair<string, string>("\u09EC", "6"),
                new KeyValuePair<string, string>("\u09ED", "7"),
                new KeyValuePair<string, string>("\u09EE", "8"),
                new KeyValuePair<string, string>("\u09EF", "9"),
                new KeyValuePair<string, string>("\u0964", "|"),
                new KeyValuePair<string, string>("\u09F3", "$"),
                new KeyValuePair<string, string>("\u2018", "\u00D4"),
                new KeyValuePair<string, string>("\u2019", "\u00D5"),
                new KeyValuePair<string, string>("\u201C", "\u00D2"),
                new KeyValuePair<string, string>("\u201D", "\u00D3"),
                new KeyValuePair<string, string>("\u2014", "\u00D1")
            };

            U2BMap = new List<MapEntry>(pairs.Count);
            B2UMap = new List<MapEntry>(pairs.Count + 12);

            foreach (var kv in pairs)
            {
                U2BMap.Add(new MapEntry(kv.Key, kv.Value));
                B2UMap.Add(new MapEntry(kv.Value, kv.Key));
            }

            // Extra Bijoy -> Unicode variants
            B2UMap.Add(new MapEntry("\u2020", "\u09C7")); // † -> ে
            B2UMap.Add(new MapEntry("\u00AB", "\u09CD\u09B0")); // « -> ্র
            B2UMap.Add(new MapEntry("\u2018", "\u09C1")); // ‘ -> ু
            B2UMap.Add(new MapEntry("z", "\u09C1"));
            B2UMap.Add(new MapEntry("\u0192", "\u09C2"));
            B2UMap.Add(new MapEntry("\u00E6", "\u09C1"));
            B2UMap.Add(new MapEntry("\u00FF", "\u09AE"));
            B2UMap.Add(new MapEntry("\u00AF\u2018", "\u09B8\u09CD\u09A4\u09C1"));
            B2UMap.Add(new MapEntry("\u0161\u2018", "\u09A8\u09CD\u09A4\u09C1"));
            B2UMap.Add(new MapEntry("i\u00A8", "\u09B0\u200D\u09CD\u09AF"));
            B2UMap.Add(new MapEntry("\u00AF_", "\u09B8\u09CD\u09A5"));
            B2UMap.Add(new MapEntry("\u0161_", "\u09A8\u09CD\u09A5"));
            B2UMap.Add(new MapEntry("\u00A4f", "\u09AE\u09CD\u09AD"));
            B2UMap.Add(new MapEntry("\u0161\u2014", "\u09A8\u09CD\u09A4"));
            B2UMap.Add(new MapEntry("\u00AF\u2014", "\u09B8\u09CD\u09A4"));
            B2UMap.Add(new MapEntry("\u203Aa", "\u09A8\u09CD\u09A7"));
            B2UMap.Add(new MapEntry("`\u00A2", "\u09A6\u09CD\u09AD"));
            B2UMap.Add(new MapEntry("\u00B6\u00A5", "\u0995\u09CD\u09B7\u09CD\u09AE"));
            B2UMap.Add(new MapEntry("k\u00AA", "\u09B6\u09CD\u09B0"));
            B2UMap.Add(new MapEntry("m\u00AA", "\u09B8\u09CD\u09B0"));
            B2UMap.Add(new MapEntry("d\u00AA", "\u09AB\u09CD\u09B0"));
            B2UMap.Add(new MapEntry("\u00A9", "\u09B0\u09CD"));

            U2BMap.Sort((a, b) => b.Src.Length.CompareTo(a.Src.Length));
            B2UMap.Sort((a, b) => b.Src.Length.CompareTo(a.Src.Length));
        }

        private static bool IsBengaliConsonant(char ch)
        {
            return (ch >= '\u0995' && ch <= '\u09B9') || (ch >= '\u09DC' && ch <= '\u09DF');
        }

        private static bool IsPreBaseKarU(char ch)
        {
            return ch == '\u09BF' || ch == '\u09C7' || ch == '\u09C8';
        }

        private static string ReplaceLongest(string input, List<MapEntry> map)
        {
            var sb = new StringBuilder(input.Length);
            int i = 0;
            int n = input.Length;
            while (i < n)
            {
                bool matched = false;
                for (int idx = 0; idx < map.Count; idx++)
                {
                    string src = map[idx].Src;
                    int len = src.Length;
                    if (i + len <= n && string.CompareOrdinal(input, i, src, 0, len) == 0)
                    {
                        sb.Append(map[idx].Dst);
                        i += len;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    sb.Append(input[i]);
                    i++;
                }
            }
            return sb.ToString();
        }

        public static bool DetectIsUnicode(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= '\u0980' && ch <= '\u09FF') return true;
            }
            return false;
        }

        public static string NormalizeBrokenUnicode(string uText)
        {
            if (string.IsNullOrEmpty(uText)) return string.Empty;
            return uText
                .Replace("\u09AC\u09BC", "\u09B0") // ব + ় -> র
                .Replace("\u09A1\u09BC", "\u09DC") // ড + ় -> ড়
                .Replace("\u09A2\u09BC", "\u09DD") // ঢ + ় -> ঢ়
                .Replace("\u09AF\u09BC", "\u09DF") // য + ় -> য়
                .Replace("\u09C7\u09BE", "\u09CB") // ে + া -> ো
                .Replace("\u09C7\u09D7", "\u09CC") // ে + ৗ -> ৌ
                .Replace("\u0985\u09BE", "\u0986"); // অ + া -> আ
        }

        public static string EnglishToBanglaDigits(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '0' && c <= '9') sb.Append((char)('\u09E6' + (c - '0')));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string BanglaToEnglishDigits(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\u09E6' && c <= '\u09EF') sb.Append((char)('0' + (c - '\u09E6')));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string UnicodeToBijoy(string uText)
        {
            if (string.IsNullOrEmpty(uText)) return string.Empty;

            string s = NormalizeBrokenUnicode(uText)
                .Replace("\u09B0\u200D\u09CD\u09AF", RaJopholaMarker.ToString())
                .Replace("\u09B0\u200C\u09CD\u09AF", RaJopholaMarker.ToString())
                .Replace("\u09CB", "\u09C7\u09BE")
                .Replace("\u09CC", "\u09C7\u09D7")
                .Replace("\u200C", "")
                .Replace("\u200D", "");

            // Pass A: Move Ref (র + ্ not preceded by ্) to end of consonant cluster
            var sb = new StringBuilder(s.Length);
            int i = 0, n = s.Length;
            while (i < n)
            {
                if (i + 2 < n && (i == 0 || s[i - 1] != '\u09CD') && s[i] == '\u09B0' && s[i + 1] == '\u09CD' && IsBengaliConsonant(s[i + 2]))
                {
                    i += 2;
                    while (i < n)
                    {
                        sb.Append(s[i]);
                        i++;
                        if (i + 1 < n && s[i] == '\u09CD' && IsBengaliConsonant(s[i + 1]))
                        {
                            sb.Append('\u09CD');
                            i++;
                        }
                        else break;
                    }
                    sb.Append(RefMarker);
                }
                else
                {
                    sb.Append(s[i]);
                    i++;
                }
            }

            // Pass B: Move pre-base kars before consonant cluster
            char[] chars = sb.ToString().ToCharArray();
            n = chars.Length;
            for (i = 1; i < n; i++)
            {
                if (IsPreBaseKarU(chars[i]))
                {
                    int j = i - 1;
                    if (j >= 0 && chars[j] == RefMarker) j--;
                    if (j >= 0 && (IsBengaliConsonant(chars[j]) || chars[j] == RaJopholaMarker))
                    {
                        while (j >= 2 && chars[j - 1] == '\u09CD' && IsBengaliConsonant(chars[j - 2]))
                        {
                            j -= 2;
                        }
                        char kar = chars[i];
                        for (int m = i; m > j; m--)
                        {
                            chars[m] = chars[m - 1];
                        }
                        chars[j] = kar;
                    }
                }
            }

            s = new string(chars).Replace(RefMarker, '\u00A9');
            s = ReplaceLongest(s, U2BMap);
            s = s.Replace(RaJopholaMarker.ToString(), "i\u00A8");

            // Word-initial ‡ -> † (standard SutonnyMJ typography)
            var finalSb = new StringBuilder(s.Length);
            for (int idx = 0; idx < s.Length; idx++)
            {
                char ch = s[idx];
                if (ch == '\u2021')
                {
                    bool atWordStart = (idx == 0) || char.IsWhiteSpace(s[idx - 1]) ||
                        s[idx - 1] == '(' || s[idx - 1] == '[' || s[idx - 1] == '\u00D4' || s[idx - 1] == '\u00D2';
                    finalSb.Append(atWordStart ? '\u2020' : ch);
                }
                else
                {
                    finalSb.Append(ch);
                }
            }
            return finalSb.ToString();
        }

        public static string BijoyToUnicode(string bText)
        {
            if (string.IsNullOrEmpty(bText)) return string.Empty;

            string s = bText.Replace('\u00A9', RefMarker);
            s = ReplaceLongest(s, B2UMap);
            if (s.Length == 0) return string.Empty;

            char[] chars = s.ToCharArray();
            int n = chars.Length;

            // Reorder pre-base kars forward past consonant cluster
            int i = 0;
            while (i < n)
            {
                if (IsPreBaseKarU(chars[i]) && i + 1 < n && IsBengaliConsonant(chars[i + 1]))
                {
                    int j = i + 1;
                    while (j + 2 < n && chars[j + 1] == '\u09CD' && IsBengaliConsonant(chars[j + 2]))
                    {
                        j += 2;
                    }
                    char kar = chars[i];
                    for (int m = i; m < j; m++)
                    {
                        chars[m] = chars[m + 1];
                    }
                    chars[j] = kar;
                    i = j + 1;
                }
                else
                {
                    i++;
                }
            }

            // Reorder Ref backward before consonant cluster
            for (i = 1; i < n; i++)
            {
                if (chars[i] == RefMarker)
                {
                    int j = i - 1;
                    while (j >= 0 && !IsBengaliConsonant(chars[j])) j--;
                    if (j >= 0 && IsBengaliConsonant(chars[j]))
                    {
                        while (j >= 2 && chars[j - 1] == '\u09CD' && IsBengaliConsonant(chars[j - 2]))
                        {
                            j -= 2;
                        }
                        for (int m = i; m > j; m--)
                        {
                            chars[m] = chars[m - 1];
                        }
                        chars[j] = RefMarker;
                    }
                }
            }

            s = new string(chars)
                .Replace(RefMarker.ToString(), "\u09B0\u09CD")
                .Replace("\u09C7\u09BE", "\u09CB")
                .Replace("\u09C7\u09D7", "\u09CC")
                .Replace("\u0985\u09BE", "\u0986");

            return s;
        }
    }
}
