using System.Collections.Generic;
using System.Text;

namespace StrikeZone
{
    /// <summary>
    /// Lightweight Arabic contextual letter shaper + visual RTL line converter for UnityEngine.UI.Text.
    /// Ensures bundled TrueType Arabic glyphs render connected and right-to-left on both Android and Windows.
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
            ['\u0621'] = new GlyphForms { Isolated = '\uFE80', Final = '\uFE80', Initial = '\uFE80', Medial = '\uFE80', ConnectsNext = false }, // Hamza
            ['\u0622'] = new GlyphForms { Isolated = '\uFE81', Final = '\uFE82', Initial = '\uFE81', Medial = '\uFE82', ConnectsNext = false }, // Alef Madda
            ['\u0623'] = new GlyphForms { Isolated = '\uFE83', Final = '\uFE84', Initial = '\uFE83', Medial = '\uFE84', ConnectsNext = false }, // Alef Hamza Above
            ['\u0624'] = new GlyphForms { Isolated = '\uFE85', Final = '\uFE86', Initial = '\uFE85', Medial = '\uFE86', ConnectsNext = false }, // Waw Hamza
            ['\u0625'] = new GlyphForms { Isolated = '\uFE87', Final = '\uFE88', Initial = '\uFE87', Medial = '\uFE88', ConnectsNext = false }, // Alef Hamza Below
            ['\u0626'] = new GlyphForms { Isolated = '\uFE89', Final = '\uFE8A', Initial = '\uFE8B', Medial = '\uFE8C', ConnectsNext = true  }, // Yeh Hamza
            ['\u0627'] = new GlyphForms { Isolated = '\uFE8D', Final = '\uFE8E', Initial = '\uFE8D', Medial = '\uFE8E', ConnectsNext = false }, // Alef
            ['\u0628'] = new GlyphForms { Isolated = '\uFE8F', Final = '\uFE90', Initial = '\uFE91', Medial = '\uFE92', ConnectsNext = true  }, // Beh
            ['\u0629'] = new GlyphForms { Isolated = '\uFE93', Final = '\uFE94', Initial = '\uFE93', Medial = '\uFE94', ConnectsNext = false }, // Teh Marbuta
            ['\u062A'] = new GlyphForms { Isolated = '\uFE95', Final = '\uFE96', Initial = '\uFE97', Medial = '\uFE98', ConnectsNext = true  }, // Teh
            ['\u062B'] = new GlyphForms { Isolated = '\uFE99', Final = '\uFE9A', Initial = '\uFE9B', Medial = '\uFE9C', ConnectsNext = true  }, // Theh
            ['\u062C'] = new GlyphForms { Isolated = '\uFE9D', Final = '\uFE9E', Initial = '\uFE9F', Medial = '\uFEA0', ConnectsNext = true  }, // Jeem
            ['\u062D'] = new GlyphForms { Isolated = '\uFEA1', Final = '\uFEA2', Initial = '\uFEA3', Medial = '\uFEA4', ConnectsNext = true  }, // Hah
            ['\u062E'] = new GlyphForms { Isolated = '\uFEA5', Final = '\uFEA6', Initial = '\uFEA7', Medial = '\uFEA8', ConnectsNext = true  }, // Khah
            ['\u062F'] = new GlyphForms { Isolated = '\uFEA9', Final = '\uFEAA', Initial = '\uFEA9', Medial = '\uFEAA', ConnectsNext = false }, // Dal
            ['\u0630'] = new GlyphForms { Isolated = '\uFEAB', Final = '\uFEAC', Initial = '\uFEAB', Medial = '\uFEAC', ConnectsNext = false }, // Thal
            ['\u0631'] = new GlyphForms { Isolated = '\uFEAD', Final = '\uFEAE', Initial = '\uFEAD', Medial = '\uFEAE', ConnectsNext = false }, // Reh
            ['\u0632'] = new GlyphForms { Isolated = '\uFEAF', Final = '\uFEB0', Initial = '\uFEAF', Medial = '\uFEB0', ConnectsNext = false }, // Zain
            ['\u0633'] = new GlyphForms { Isolated = '\uFEB1', Final = '\uFEB2', Initial = '\uFEB3', Medial = '\uFEB4', ConnectsNext = true  }, // Seen
            ['\u0634'] = new GlyphForms { Isolated = '\uFEB5', Final = '\uFEB6', Initial = '\uFEB7', Medial = '\uFEB8', ConnectsNext = true  }, // Sheen
            ['\u0635'] = new GlyphForms { Isolated = '\uFEB9', Final = '\uFEBA', Initial = '\uFEBB', Medial = '\uFEBC', ConnectsNext = true  }, // Sad
            ['\u0636'] = new GlyphForms { Isolated = '\uFEBD', Final = '\uFEBE', Initial = '\uFEBF', Medial = '\uFEC0', ConnectsNext = true  }, // Dad
            ['\u0637'] = new GlyphForms { Isolated = '\uFEC1', Final = '\uFEC2', Initial = '\uFEC3', Medial = '\uFEC4', ConnectsNext = true  }, // Tah
            ['\u0638'] = new GlyphForms { Isolated = '\uFEC5', Final = '\uFEC6', Initial = '\uFEC7', Medial = '\uFEC8', ConnectsNext = true  }, // Zah
            ['\u0639'] = new GlyphForms { Isolated = '\uFEC9', Final = '\uFECA', Initial = '\uFECB', Medial = '\uFECC', ConnectsNext = true  }, // Ain
            ['\u063A'] = new GlyphForms { Isolated = '\uFECD', Final = '\uFECE', Initial = '\uFECF', Medial = '\uFED0', ConnectsNext = true  }, // Ghain
            ['\u0641'] = new GlyphForms { Isolated = '\uFED1', Final = '\uFED2', Initial = '\uFED3', Medial = '\uFED4', ConnectsNext = true  }, // Feh
            ['\u0642'] = new GlyphForms { Isolated = '\uFED5', Final = '\uFED6', Initial = '\uFED7', Medial = '\uFED8', ConnectsNext = true  }, // Qaf
            ['\u0643'] = new GlyphForms { Isolated = '\uFED9', Final = '\uFEDA', Initial = '\uFEDB', Medial = '\uFEDC', ConnectsNext = true  }, // Kaf
            ['\u0644'] = new GlyphForms { Isolated = '\uFEDD', Final = '\uFEDE', Initial = '\uFEDF', Medial = '\uFEE0', ConnectsNext = true  }, // Lam
            ['\u0645'] = new GlyphForms { Isolated = '\uFEE1', Final = '\uFEE2', Initial = '\uFEE3', Medial = '\uFEE4', ConnectsNext = true  }, // Meem
            ['\u0646'] = new GlyphForms { Isolated = '\uFEE5', Final = '\uFEE6', Initial = '\uFEE7', Medial = '\uFEE8', ConnectsNext = true  }, // Noon
            ['\u0647'] = new GlyphForms { Isolated = '\uFEE9', Final = '\uFEEA', Initial = '\uFEEB', Medial = '\uFEEC', ConnectsNext = true  }, // Heh
            ['\u0648'] = new GlyphForms { Isolated = '\uFEED', Final = '\uFEEE', Initial = '\uFEED', Medial = '\uFEEE', ConnectsNext = false }, // Waw
            ['\u0649'] = new GlyphForms { Isolated = '\uFEEF', Final = '\uFEF0', Initial = '\uFEEF', Medial = '\uFEF0', ConnectsNext = false }, // Alef Maksura
            ['\u064A'] = new GlyphForms { Isolated = '\uFEF1', Final = '\uFEF2', Initial = '\uFEF3', Medial = '\uFEF4', ConnectsNext = true  }  // Yeh
        };

        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var shaped = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (!Map.TryGetValue(c, out GlyphForms cur))
                {
                    shaped.Append(c);
                    continue;
                }

                bool prevConnects = i > 0 && Map.TryGetValue(input[i - 1], out GlyphForms pf) && pf.ConnectsNext;
                bool nextIsArabic = i + 1 < input.Length && Map.ContainsKey(input[i + 1]);
                bool canConnectNext = cur.ConnectsNext && nextIsArabic;

                if (prevConnects && canConnectNext) shaped.Append(cur.Medial);
                else if (prevConnects) shaped.Append(cur.Final);
                else if (canConnectNext) shaped.Append(cur.Initial);
                else shaped.Append(cur.Isolated);
            }

            char[] arr = shaped.ToString().ToCharArray();
            System.Array.Reverse(arr);
            return new string(arr);
        }
    }
}
