using System;
using System.Collections.Generic;
using System.Text;

namespace StrikeZone
{
    /// <summary>
    /// Arabic contextual letter shaper + visual RTL line converter for UnityEngine.UI.Text.
    /// Supports Lam-Alef ligatures, preserves LTR alphanumeric tokens (e.g. EP 01, 220x220, $1500),
    /// and word-wraps multi-line Arabic paragraphs in top-to-bottom reading order.
    /// </summary>
    public static class ArabicShaper
    {
        private struct GlyphForms
        {
            public char Isolated, Final, Initial, Medial;
            public bool ConnectsNext;
        }

        private static readonly Dictionary<char, GlyphForms> Map = new Dictionary<char, GlyphForms>
        {
            ['\u0621'] = new GlyphForms { Isolated = '\uFE80', Final = '\uFE80', Initial = '\uFE80', Medial = '\uFE80', ConnectsNext = false },
            ['\u0622'] = new GlyphForms { Isolated = '\uFE81', Final = '\uFE82', Initial = '\uFE81', Medial = '\uFE82', ConnectsNext = false },
            ['\u0623'] = new GlyphForms { Isolated = '\uFE83', Final = '\uFE84', Initial = '\uFE83', Medial = '\uFE84', ConnectsNext = false },
            ['\u0624'] = new GlyphForms { Isolated = '\uFE85', Final = '\uFE86', Initial = '\uFE85', Medial = '\uFE86', ConnectsNext = false },
            ['\u0625'] = new GlyphForms { Isolated = '\uFE87', Final = '\uFE88', Initial = '\uFE87', Medial = '\uFE88', ConnectsNext = false },
            ['\u0626'] = new GlyphForms { Isolated = '\uFE89', Final = '\uFE8A', Initial = '\uFE8B', Medial = '\uFE8C', ConnectsNext = true  },
            ['\u0627'] = new GlyphForms { Isolated = '\uFE8D', Final = '\uFE8E', Initial = '\uFE8D', Medial = '\uFE8E', ConnectsNext = false },
            ['\u0628'] = new GlyphForms { Isolated = '\uFE8F', Final = '\uFE90', Initial = '\uFE91', Medial = '\uFE92', ConnectsNext = true  },
            ['\u0629'] = new GlyphForms { Isolated = '\uFE93', Final = '\uFE94', Initial = '\uFE93', Medial = '\uFE94', ConnectsNext = false },
            ['\u062A'] = new GlyphForms { Isolated = '\uFE95', Final = '\uFE96', Initial = '\uFE97', Medial = '\uFE98', ConnectsNext = true  },
            ['\u062B'] = new GlyphForms { Isolated = '\uFE99', Final = '\uFE9A', Initial = '\uFE9B', Medial = '\uFE9C', ConnectsNext = true  },
            ['\u062C'] = new GlyphForms { Isolated = '\uFE9D', Final = '\uFE9E', Initial = '\uFE9F', Medial = '\uFEA0', ConnectsNext = true  },
            ['\u062D'] = new GlyphForms { Isolated = '\uFEA1', Final = '\uFEA2', Initial = '\uFEA3', Medial = '\uFEA4', ConnectsNext = true  },
            ['\u062E'] = new GlyphForms { Isolated = '\uFEA5', Final = '\uFEA6', Initial = '\uFEA7', Medial = '\uFEA8', ConnectsNext = true  },
            ['\u062F'] = new GlyphForms { Isolated = '\uFEA9', Final = '\uFEAA', Initial = '\uFEA9', Medial = '\uFEAA', ConnectsNext = false },
            ['\u0630'] = new GlyphForms { Isolated = '\uFEAB', Final = '\uFEAC', Initial = '\uFEAB', Medial = '\uFEAC', ConnectsNext = false },
            ['\u0631'] = new GlyphForms { Isolated = '\uFEAD', Final = '\uFEAE', Initial = '\uFEAD', Medial = '\uFEAE', ConnectsNext = false },
            ['\u0632'] = new GlyphForms { Isolated = '\uFEAF', Final = '\uFEB0', Initial = '\uFEAF', Medial = '\uFEB0', ConnectsNext = false },
            ['\u0633'] = new GlyphForms { Isolated = '\uFEB1', Final = '\uFEB2', Initial = '\uFEB3', Medial = '\uFEB4', ConnectsNext = true  },
            ['\u0634'] = new GlyphForms { Isolated = '\uFEB5', Final = '\uFEB6', Initial = '\uFEB7', Medial = '\uFEB8', ConnectsNext = true  },
            ['\u0635'] = new GlyphForms { Isolated = '\uFEB9', Final = '\uFEBA', Initial = '\uFEBB', Medial = '\uFEBC', ConnectsNext = true  },
            ['\u0636'] = new GlyphForms { Isolated = '\uFEBD', Final = '\uFEBE', Initial = '\uFEBF', Medial = '\uFEC0', ConnectsNext = true  },
            ['\u0637'] = new GlyphForms { Isolated = '\uFEC1', Final = '\uFEC2', Initial = '\uFEC3', Medial = '\uFEC4', ConnectsNext = true  },
            ['\u0638'] = new GlyphForms { Isolated = '\uFEC5', Final = '\uFEC6', Initial = '\uFEC7', Medial = '\uFEC8', ConnectsNext = true  },
            ['\u0639'] = new GlyphForms { Isolated = '\uFEC9', Final = '\uFECA', Initial = '\uFECB', Medial = '\uFECC', ConnectsNext = true  },
            ['\u063A'] = new GlyphForms { Isolated = '\uFECD', Final = '\uFECE', Initial = '\uFECF', Medial = '\uFED0', ConnectsNext = true  },
            ['\u0641'] = new GlyphForms { Isolated = '\uFED1', Final = '\uFED2', Initial = '\uFED3', Medial = '\uFED4', ConnectsNext = true  },
            ['\u0642'] = new GlyphForms { Isolated = '\uFED5', Final = '\uFED6', Initial = '\uFED7', Medial = '\uFED8', ConnectsNext = true  },
            ['\u0643'] = new GlyphForms { Isolated = '\uFED9', Final = '\uFEDA', Initial = '\uFEDB', Medial = '\uFEDC', ConnectsNext = true  },
            ['\u0644'] = new GlyphForms { Isolated = '\uFEDD', Final = '\uFEDE', Initial = '\uFEDF', Medial = '\uFEE0', ConnectsNext = true  },
            ['\u0645'] = new GlyphForms { Isolated = '\uFEE1', Final = '\uFEE2', Initial = '\uFEE3', Medial = '\uFEE4', ConnectsNext = true  },
            ['\u0646'] = new GlyphForms { Isolated = '\uFEE5', Final = '\uFEE6', Initial = '\uFEE7', Medial = '\uFEE8', ConnectsNext = true  },
            ['\u0647'] = new GlyphForms { Isolated = '\uFEE9', Final = '\uFEEA', Initial = '\uFEEB', Medial = '\uFEEC', ConnectsNext = true  },
            ['\u0648'] = new GlyphForms { Isolated = '\uFEED', Final = '\uFEEE', Initial = '\uFEED', Medial = '\uFEEE', ConnectsNext = false },
            ['\u0649'] = new GlyphForms { Isolated = '\uFEEF', Final = '\uFEF0', Initial = '\uFEEF', Medial = '\uFEF0', ConnectsNext = false },
            ['\u064A'] = new GlyphForms { Isolated = '\uFEF1', Final = '\uFEF2', Initial = '\uFEF3', Medial = '\uFEF4', ConnectsNext = true  }
        };

        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            if (input.IndexOf('\n') >= 0) return ShapeParagraph(input, 999);

            // 1. Apply contextual Arabic shaping + Lam-Alef ligatures in logical order
            var shaped = new StringBuilder(input.Length);
            bool prevConnected = false;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                // Lam + Alef ligatures
                if (c == '\u0644' && i + 1 < input.Length)
                {
                    char next = input[i + 1];
                    char ligIso = '\0', ligFin = '\0';
                    if (next == '\u0627') { ligIso = '\uFEFB'; ligFin = '\uFEFC'; }
                    else if (next == '\u0623') { ligIso = '\uFEF7'; ligFin = '\uFEF8'; }
                    else if (next == '\u0625') { ligIso = '\uFEF9'; ligFin = '\uFEFA'; }
                    else if (next == '\u0622') { ligIso = '\uFEF5'; ligFin = '\uFEF6'; }
                    if (ligIso != '\0')
                    {
                        shaped.Append(prevConnected ? ligFin : ligIso);
                        prevConnected = false;
                        i++;
                        continue;
                    }
                }

                if (!Map.TryGetValue(c, out GlyphForms cur))
                {
                    shaped.Append(c);
                    prevConnected = false;
                    continue;
                }

                bool nextIsArabic = i + 1 < input.Length && Map.ContainsKey(input[i + 1]);
                bool canConnectNext = cur.ConnectsNext && nextIsArabic;

                if (prevConnected && canConnectNext) shaped.Append(cur.Medial);
                else if (prevConnected) shaped.Append(cur.Final);
                else if (canConnectNext) shaped.Append(cur.Initial);
                else shaped.Append(cur.Isolated);

                prevConnected = canConnectNext;
            }

            // 2. Reverse into visual RTL string while keeping contiguous ASCII/digit spans (e.g. EP 01, $500) in LTR order
            string s = shaped.ToString();
            var tokens = new List<string>();
            int idx = 0;
            while (idx < s.Length)
            {
                if (IsLtrRunChar(s[idx]))
                {
                    int start = idx;
                    while (idx < s.Length && IsLtrRunChar(s[idx])) idx++;
                    tokens.Add(s.Substring(start, idx - start));
                }
                else
                {
                    char ch = s[idx];
                    if (ch == '(') ch = ')';
                    else if (ch == ')') ch = '(';
                    else if (ch == '[') ch = ']';
                    else if (ch == ']') ch = '[';
                    tokens.Add(ch.ToString());
                    idx++;
                }
            }

            tokens.Reverse();
            return string.Concat(tokens);
        }

        public static string ShapeParagraph(string text, int maxCharsPerLine = 54)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string[] paragraphs = text.Replace("\r", "").Split('\n');
            var outLines = new List<string>();

            foreach (string para in paragraphs)
            {
                string trimmed = para.Trim();
                if (trimmed.Length <= maxCharsPerLine)
                {
                    outLines.Add(Shape(trimmed));
                    continue;
                }

                string[] words = trimmed.Split(' ');
                var cur = new StringBuilder();
                foreach (string w in words)
                {
                    if (cur.Length > 0 && cur.Length + 1 + w.Length > maxCharsPerLine)
                    {
                        outLines.Add(Shape(cur.ToString()));
                        cur.Clear();
                    }
                    if (cur.Length > 0) cur.Append(' ');
                    cur.Append(w);
                }
                if (cur.Length > 0)
                    outLines.Add(Shape(cur.ToString()));
            }
            return string.Join("\n", outLines);
        }

        private static bool IsLtrRunChar(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '$' || c == '%' || c == '.' || c == '/';
        }
    }
}
