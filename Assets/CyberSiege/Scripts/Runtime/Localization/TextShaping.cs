using System;
using System.Collections.Generic;
using System.Text;

namespace CyberSiege
{
    /// <summary>
    /// Arabic contextual shaping for renderers without OpenType shaping (legacy uGUI Text).
    /// Maps letters U+0621..U+064A to Arabic Presentation Forms-B (isolated/final/initial/medial)
    /// and builds the lam-alef ligatures. Output stays in logical order; BidiText does the reordering.
    /// Idempotent: presentation forms are not remapped, so shaping twice is harmless.
    /// </summary>
    public static class ArabicShaper
    {
        // forms[0]=isolated, [1]=final, [2]=initial, [3]=medial ('\0' = not available)
        static readonly Dictionary<char, char[]> Forms = BuildForms();

        static Dictionary<char, char[]> BuildForms()
        {
            var d = new Dictionary<char, char[]>();

            void Dual(char c, int iso) => d[c] = new[] { (char)iso, (char)(iso + 1), (char)(iso + 2), (char)(iso + 3) };
            void Right(char c, int iso) => d[c] = new[] { (char)iso, (char)(iso + 1), '\0', '\0' };

            d['ء'] = new[] { 'ﺀ', '\0', '\0', '\0' };
            Right('آ', 0xFE81);
            Right('أ', 0xFE83);
            Right('ؤ', 0xFE85);
            Right('إ', 0xFE87);
            Dual('ئ', 0xFE89);
            Right('ا', 0xFE8D);
            Dual('ب', 0xFE8F);
            Right('ة', 0xFE93);
            Dual('ت', 0xFE95);
            Dual('ث', 0xFE99);
            Dual('ج', 0xFE9D);
            Dual('ح', 0xFEA1);
            Dual('خ', 0xFEA5);
            Right('د', 0xFEA9);
            Right('ذ', 0xFEAB);
            Right('ر', 0xFEAD);
            Right('ز', 0xFEAF);
            Dual('س', 0xFEB1);
            Dual('ش', 0xFEB5);
            Dual('ص', 0xFEB9);
            Dual('ض', 0xFEBD);
            Dual('ط', 0xFEC1);
            Dual('ظ', 0xFEC5);
            Dual('ع', 0xFEC9);
            Dual('غ', 0xFECD);
            Dual('ف', 0xFED1);
            Dual('ق', 0xFED5);
            Dual('ك', 0xFED9);
            Dual('ل', 0xFEDD);
            Dual('م', 0xFEE1);
            Dual('ن', 0xFEE5);
            Dual('ه', 0xFEE9);
            Right('و', 0xFEED);
            Right('ى', 0xFEEF);
            Dual('ي', 0xFEF1);
            return d;
        }

        public static bool IsTransparent(char c) =>
            (c >= 'ً' && c <= 'ٟ') || c == 'ٰ' || (c >= 'ۖ' && c <= 'ۭ');

        static bool JoinsWithNext(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f[2] != '\0');

        static bool JoinsWithPrevious(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f[1] != '\0');

        static bool IsAlef(char c) => c == 'آ' || c == 'أ' || c == 'إ' || c == 'ا';

        static char LamAlef(char alef, bool final)
        {
            switch (alef)
            {
                case 'آ': return final ? 'ﻶ' : 'ﻵ';
                case 'أ': return final ? 'ﻸ' : 'ﻷ';
                case 'إ': return final ? 'ﻺ' : 'ﻹ';
                default: return final ? 'ﻼ' : 'ﻻ';
            }
        }

        public static bool ContainsArabicLetters(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (Forms.ContainsKey(c)) return true;
            return false;
        }

        public static string Shape(string s)
        {
            if (!ContainsArabicLetters(s)) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Forms.TryGetValue(c, out var f))
                {
                    sb.Append(c);
                    continue;
                }

                char prev = '\0';
                for (int p = i - 1; p >= 0; p--)
                {
                    if (IsTransparent(s[p])) continue;
                    prev = s[p];
                    break;
                }

                char next = '\0';
                int nextIndex = -1;
                for (int n = i + 1; n < s.Length; n++)
                {
                    if (IsTransparent(s[n])) continue;
                    next = s[n];
                    nextIndex = n;
                    break;
                }

                bool joinPrev = prev != '\0' && JoinsWithNext(prev) && f[1] != '\0';

                if (c == 'ل' && IsAlef(next))
                {
                    sb.Append(LamAlef(next, joinPrev));
                    for (int k = i + 1; k < nextIndex; k++) sb.Append(s[k]);
                    i = nextIndex;
                    continue;
                }

                bool joinNext = next != '\0' && f[2] != '\0' && JoinsWithPrevious(next);
                char form;
                if (joinPrev && joinNext) form = f[3];
                else if (joinPrev) form = f[1];
                else if (joinNext) form = f[2];
                else form = f[0];
                sb.Append(form == '\0' ? f[0] : form);
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Simplified Unicode Bidirectional Algorithm (UAX #9) for one line: resolves weak types for numbers
    /// and separators (W2, W4-W7), neutrals (N1/N2), assigns levels (I1/I2), reorders (L2) and mirrors
    /// brackets (L4). Combining marks stay attached to their base character.
    /// </summary>
    public static class BidiText
    {
        enum T
        {
            L,
            R,
            EN,
            AN,
            ES,
            ET,
            CS,
            WS,
            ON,
            NSM
        }

        public static bool IsRtlChar(char c)
        {
            if (c >= '٠' && c <= '٩') return false;
            if (c >= '۰' && c <= '۹') return false;
            return (c >= '֐' && c <= 'ࣿ') || (c >= 'יִ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');
        }

        public static bool ContainsRtl(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (IsRtlChar(c)) return true;
            return false;
        }

        static T Classify(char c)
        {
            if (c >= '0' && c <= '9') return T.EN;
            if (c >= '۰' && c <= '۹') return T.EN;
            if (c >= '٠' && c <= '٩') return T.AN;
            if (ArabicShaper.IsTransparent(c) || (c >= '̀' && c <= 'ͯ')) return T.NSM;
            if (c == '،') return T.CS;
            if (IsRtlChar(c)) return T.R;
            switch (c)
            {
                case ' ':
                case '\t':
                    return T.WS;
                case '+':
                case '-':
                case '−':
                    return T.ES;
                case '#':
                case '$':
                case '%':
                case '°':
                case '€':
                case '£':
                    return T.ET;
                case ',':
                case '.':
                case ':':
                case '/':
                case ' ':
                    return T.CS;
            }
            return char.IsLetter(c) ? T.L : T.ON;
        }

        static bool IsNumber(T t) => t == T.EN || t == T.AN;

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }

        /// <summary>Converts one logical line to visual (left-to-right drawing) order.</summary>
        public static string ToVisual(string line, bool rtlParagraph)
        {
            if (string.IsNullOrEmpty(line)) return line;
            if (!rtlParagraph && !ContainsRtl(line)) return line;

            int n = line.Length;
            var types = new T[n];
            var isMark = new bool[n];
            for (int i = 0; i < n; i++)
            {
                types[i] = Classify(line[i]);
                isMark[i] = types[i] == T.NSM;
            }

            T sos = rtlParagraph ? T.R : T.L;

            // W1: marks take the type of the previous character.
            for (int i = 0; i < n; i++)
                if (types[i] == T.NSM) types[i] = i == 0 ? sos : types[i - 1];

            // W4: single separator between two numbers joins them.
            for (int i = 1; i < n - 1; i++)
            {
                if (types[i] == T.ES && types[i - 1] == T.EN && types[i + 1] == T.EN) types[i] = T.EN;
                else if (types[i] == T.CS && IsNumber(types[i - 1]) && types[i + 1] == types[i - 1]) types[i] = types[i - 1];
            }

            // W5: terminators adjacent to European numbers become numbers.
            for (int i = 0; i < n; i++)
            {
                if (types[i] != T.ET) continue;
                int j = i;
                while (j < n && types[j] == T.ET) j++;
                bool touches = (i > 0 && types[i - 1] == T.EN) || (j < n && types[j] == T.EN);
                if (touches)
                    for (int k = i; k < j; k++) types[k] = T.EN;
                i = j - 1;
            }

            // W6: remaining separators/terminators are neutral.
            for (int i = 0; i < n; i++)
                if (types[i] == T.ES || types[i] == T.ET || types[i] == T.CS) types[i] = T.ON;

            // W2/W7: European numbers take L after an L context, otherwise they behave as numbers in R context.
            T lastStrong = sos;
            for (int i = 0; i < n; i++)
            {
                if (types[i] == T.L || types[i] == T.R) lastStrong = types[i];
                else if (types[i] == T.EN && lastStrong == T.L) types[i] = T.L;
            }

            // Direction of each non-neutral for N1 (numbers count as R).
            T Dir(T t) => t == T.L ? T.L : T.R;
            bool IsNeutral(T t) => t == T.WS || t == T.ON;

            // N1/N2: neutral runs between same directions take it, otherwise the paragraph direction.
            for (int i = 0; i < n; i++)
            {
                if (!IsNeutral(types[i])) continue;
                int j = i;
                while (j < n && IsNeutral(types[j])) j++;
                T before = i == 0 ? sos : Dir(types[i - 1]);
                T after = j >= n ? sos : Dir(types[j]);
                T resolved = before == after ? before : sos;
                for (int k = i; k < j; k++) types[k] = resolved;
                i = j - 1;
            }

            // I1/I2: levels.
            int p = rtlParagraph ? 1 : 0;
            var levels = new int[n];
            for (int i = 0; i < n; i++)
            {
                var t = types[i];
                if (p == 0) levels[i] = t == T.L ? 0 : (t == T.R ? 1 : 2);
                else levels[i] = t == T.R ? 1 : 2;
            }

            // Build clusters (base + following marks) so marks stay attached when reversed.
            var units = new List<string>(n);
            var unitLevels = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                if (isMark[i] && units.Count > 0)
                {
                    units[units.Count - 1] += line[i];
                    continue;
                }
                char c = line[i];
                if ((levels[i] & 1) == 1) c = Mirror(c);
                units.Add(c.ToString());
                unitLevels.Add(levels[i]);
            }

            // L2: reverse runs from the highest level down to the lowest odd level.
            int maxLevel = 0;
            foreach (var l in unitLevels) maxLevel = Math.Max(maxLevel, l);
            for (int level = maxLevel; level >= 1; level--)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    if (unitLevels[i] < level) continue;
                    int j = i;
                    while (j < units.Count && unitLevels[j] >= level) j++;
                    units.Reverse(i, j - i);
                    unitLevels.Reverse(i, j - i);
                    i = j - 1;
                }
            }

            var sb = new StringBuilder(n);
            foreach (var u in units) sb.Append(u);
            return sb.ToString();
        }
    }

    /// <summary>Shapes, wraps and reorders a logical string for display. Applied exactly once, by LocalizedLabel.</summary>
    public static class RtlTextLayout
    {
        public static bool NeedsProcessing(string logical, bool rtl) => !string.IsNullOrEmpty(logical) && (rtl || BidiText.ContainsRtl(logical));

        public static string Process(string logical, bool rtl, Func<string, List<string>> breakLines = null)
        {
            if (!NeedsProcessing(logical, rtl)) return logical;
            string shaped = ArabicShaper.Shape(logical);
            var lines = breakLines != null ? breakLines(shaped) : new List<string>(shaped.Split('\n'));
            var sb = new StringBuilder(shaped.Length + 8);
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(BidiText.ToVisual(lines[i].Trim(' '), rtl));
            }
            return sb.ToString();
        }
    }
}
