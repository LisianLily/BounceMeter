using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        static readonly string[] names =
        {
            "Grave",
            "Largo",
            "Larghetto",
            "Adagio",
            "Adagietto",
            "Andante",
            "Andantino",
            "Moderato",
            "Allegretto",
            "Allegro",
            "Vivace",
            "Presto",
            "Prestissimo"
        };
        static readonly int[] rates =
        {
            20,
            40,
            60,
            66,
            73,
            77,
            90,
            108,
            112,
            120,
            156,
            168,
            200
        };
        DrawingContext dc;
        Dictionary<string, FormattedText> labels = new Dictionary<string, FormattedText>();
        int Tempo
        {
            get
            {
                return Array.FindLastIndex(rates, r => r <= audio.Pattern.Bpm);
            }
        }

        void Box(double x, double y, double w, double h, double r, Brush fill, Brush line = null, double stroke = 1)
        {
            dc.DrawRoundedRectangle(fill, line == null ? null : new Pen(line, stroke), new Rect(x, y, w, h), r, r);
        }

        void Text(string s, double x, double y, double size, Brush b, bool bold = false, string font = "Segoe UI")
        {
            string key = s + "|" + size + b.ToString() + bold + font;
            FormattedText t;
            if (!labels.TryGetValue(key, out t))
            {
                if (labels.Count > 600)
                    labels.Clear();
                t = labels[key] = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(font), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            }

            dc.DrawText(t, new Point(x - t.Width / 2, y - t.Height / 2));
        }

        void Icon(string glyph, double x, double y, Brush b, double size = 17)
        {
            Text(glyph, x, y, size, b, false, "Segoe Fluent Icons");
        }

        void Pill(double x, double y, Brush b)
        {
            Box(x - 69, y - 18, 138, 44, 22, ColorOf(dark ? "55000000" : "10000000"));
            Box(x - 71, y - 23, 142, 46, 23, b);
        }

        protected override void OnRender(DrawingContext context)
        {
            dc = context;
            Box(0.5, 0.5, 319, HeightNow - 1, 15, bg, edge);
            Icon("\uE8B7", 26, 24, ink, 20);
            if (mini)
                Text(audio.Pattern.Bpm + " BPM", 72, 24, 13, ink, true);
            else
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 2; j++)
                        Box(63 + i * 7, 19 + j * 7, 3, 3, 2, muted);
            Icon(mini ? "\uE740" : "\uE73F", 120, 24, ink);
            Icon(win.Topmost ? "\uE840" : "\uE718", 160, 24, win.Topmost ? active : muted);
            Icon("\uE700", 200, 24, ink, 19);
            Box(235, 23, 16, 1.5, 0.75, muted);
            Icon("\uE8BB", 291, 24, muted, 15);
            Stage();
            if (!mini)
            {
                Box(10, 295, 300, 171, 17, bg, edge, 1.5);
                Text("BEATS", 53, 319, 13, muted, true);
                Text("BPM", 127, 319, 13, muted, true);
                Text("TEMPO", 231, 319, 13, muted, true);
                Box(19, 383, 282, 26, 7, band);
                dc.PushClip(new RectangleGeometry(new Rect(18, 339, 284, 114)));
                for (int c = 0; c < 3; c++)
                    Wheel(c);
                dc.Pop();
            }

            Pill(84, Bottom, plate);
            if (playing)
                Box(75, Bottom - 9, 18, 18, 1, muted);
            else
            {
                dc.PushTransform(new TranslateTransform(78, Bottom));
                dc.DrawGeometry(muted, null, Geometry.Parse("M0,-11 L18,0 0,11 Z"));
                dc.Pop();
            }

            bool flash = clock.ElapsedMilliseconds - lastTap < 140;
            Pill(236, Bottom, flash ? band : plate);
            Text("TAP", 236, Bottom, 17, flash ? active : muted, true);
            if (sheet != Sheet.Closed)
                Panel();
            if (clock.ElapsedMilliseconds < until || (playing && audio.Failed && sheet == Sheet.Closed))
            {
                Box(49, 65, 222, 34, 16, ink);
                Text(clock.ElapsedMilliseconds < until ? notice : "音频不可用 · 仅显示节拍", 160, 82, 13, bg);
            }

            dc = null;
        }

        void Wheel(int c)
        {
            int value = c == 0 ? audio.Pattern.Beats : c == 1 ? audio.Pattern.Bpm : Tempo;
            double shift = (int)drag == c ? offset / 24 : 0;
            for (int j = -4; j <= 4; j++)
            {
                int n = value + j;
                if (c == 0 ? (n < 1 || n > 16) : c == 1 ? (n < 20 || n > 300) : (n < 0 || n >= names.Length))
                    continue;
                double d = j + shift, a = Math.Abs(d);
                if (a >= 3.4)
                    continue;
                double x = c == 0 ? 53 : c == 1 ? 127 : 231;
                double y = 396 + 23 * d - 0.55 * d * d * d;
                dc.PushOpacity(Math.Pow(1 - a / 3.4, 1.65));
                dc.PushTransform(new ScaleTransform(1 - 0.022 * a, 1 - 0.065 * a * a, x, y));
                Text(c == 2 ? names[n] : n.ToString(), x, y, c == 2 ? 20 : 22, ink);
                dc.Pop();
                dc.Pop();
            }
        }

        static readonly string[] banks =
        {
            "Woodblocks",
            "Click",
            "Sticks"
        };
        static readonly double bankWidth = 282.0 / banks.Length;
        void Panel()
        {
            Box(8, 46, 304, sheet == Sheet.Settings ? 105 : HeightNow - 52, 13, bg, edge);
            if (sheet == Sheet.Settings)
            {
                Box(17, 53, 286, 40, 10, plate);
                Box(19 + audio.Pattern.Bank * bankWidth, 55, bankWidth, 36, 9, bg, edge);
                for (int i = 0; i < banks.Length; i++)
                    Text(banks[i], 19 + (i + 0.5) * bankWidth, 73, 13, i == audio.Pattern.Bank ? active : muted, true);
                Box(17, 101, 286, 40, 10, plate);
                Box(19 + (int)appearance * 94, 103, 94, 36, 9, bg, edge);
                for (int i = 0; i < appearances.Length; i++)
                    Text(appearances[i], 66 + i * 94, 121, 14, i == (int)appearance ? active : muted, true);
            }
            else
            {
                Text("保存当前节拍   ＋", 160, 73, 15, active, true);
                for (int i = 0; i < presets.Count; i++)
                {
                    string[] parts = presets[i].Split(',');
                    Text(parts[0] + " 拍     " + parts[1] + " BPM", 139, 121 + i * 48, 16, ink);
                    Icon("\uE74D", 278, 121 + i * 48, muted);
                }

                if (presets.Count == 0)
                    Text("暂无预设", 160, 130, 14, muted);
            }
        }
    }
}
