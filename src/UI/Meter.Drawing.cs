using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        DrawingContext dc;
        Dictionary<string, FormattedText> labels = new Dictionary<string, FormattedText>();
        int Tempo
        {
            get
            {
                return TempoScale.NearestIndex(audio.Pattern.Bpm);
            }
        }

        void Box(double x, double y, double w, double h, double r, Brush fill, Brush line = null, double stroke = 1)
        {
            dc.DrawRoundedRectangle(fill, line == null ? null : new Pen(line, stroke), new Rect(x, y, w, h), r, r);
        }

        double Text(string s, double x, double y, double size, Brush b, bool bold = false, string font = "Segoe UI", bool left = false)
        {
            if (sheet == Sheet.Presets && font == "Segoe UI")
                font = "Segoe UI, Microsoft YaHei UI";
            string key = s + "|" + size + b.ToString() + bold + font;
            FormattedText t;
            if (!labels.TryGetValue(key, out t))
            {
                if (labels.Count > 600)
                    labels.Clear();
                t = labels[key] = new FormattedText(s, ui.Culture, FlowDirection.LeftToRight, new Typeface(new FontFamily(font), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            }

            dc.DrawText(t, new Point(left ? x : x - t.Width / 2, y - t.Height / 2));
            return t.Width;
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
            redrawAt = long.MaxValue;
            failedAtDraw = audio.Failed;
            Box(0.5, 0.5, 319, HeightNow - 1, 15, bg, edge);
            if (sheet == Sheet.Presets)
                Box(8, 6, 36, 36, 11, presetTint);
            Icon("\uE8B7", 26, 24, dark || sheet == Sheet.Presets ? active : ink, 20);
            if (mini)
                Text(audio.Pattern.Bpm + " BPM", 72, 24, 13, ink, true);
            else
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 2; j++)
                        Box(63 + i * 7, 19 + j * 7, 3, 3, 2, muted);
            Icon(mini ? "\uE740" : "\uE73F", 120, 24, dark ? active : ink);
            Icon("\uE718", 160, 24, win.Topmost ? active : muted);
            // The Fluent fill glyph supplies only the head. Keep the same pin and needle underneath.
            if (win.Topmost)
                Icon("\uE842", 160, 24, active);
            Icon("\uE700", 200, 24, dark ? active : ink, 19);
            Box(235, 23, 16, 1.5, 0.75, muted);
            Icon("\uE8BB", 291, 24, muted, 15);
            if (!StageVisible)
            {
                if (sheet == Sheet.Presets) DrawPresets();
                else DrawSettings();
                dc = null;
                return;
            }
            Stage();
            if (!mini)
            {
                Box(10, 295, 300, 171, 17, bg, edge, 1.5);
                Text(ui.Beats, 53, 319, 13, muted, true);
                Text("BPM", 127, 319, 13, muted, true);
                Text(ui.Tempo, 231, 319, 13, muted, true);
                Box(19, 383, 282, 26, 7, band);
                dc.PushClip(new RectangleGeometry(new Rect(18, 339, 284, 114)));
                for (int c = 0; c < 3; c++)
                    Wheel(c);
                dc.Pop();
            }

            Pill(84, Bottom, plate);
            if (playing)
                Box(75, Bottom - 9, 18, 18, 1, dark ? active : muted);
            else
            {
                dc.PushTransform(new TranslateTransform(78, Bottom));
                dc.DrawGeometry(dark ? active : muted, null, Geometry.Parse("M0,-11 L18,0 0,11 Z"));
                dc.Pop();
            }

            bool flash = clock.ElapsedMilliseconds - lastTap < 140;
            if (flash) redrawAt = Math.Min(redrawAt, lastTap + 140);
            Pill(236, Bottom, flash ? band : plate);
            Text(ui.Tap, 236, Bottom, 17, dark || flash ? active : muted, true);
            if (sheet == Sheet.Settings)
                DrawSettings();
            bool notifying = clock.ElapsedMilliseconds < until;
            if (notifying) redrawAt = Math.Min(redrawAt, until);
            if (notifying || (playing && failedAtDraw && sheet == Sheet.Closed))
            {
                Box(49, 65, 222, 34, 16, ink);
                Text(notifying ? notice : ui.NoAudio, 160, 82, 13, bg);
            }

            if (NeedsAnimation)
                Animate();
            dc = null;
        }

        void Wheel(int c)
        {
            int value = c == 0 ? audio.Pattern.Beats : c == 1 ? audio.Pattern.Bpm : Tempo;
            double shift = (int)drag == c ? offset / 24 : 0;
            for (int j = -4; j <= 4; j++)
            {
                int n = value + j;
                if (c == 0 ? (n < 1 || n > 16) : c == 1 ? (n < TempoScale.MinBpm || n > TempoScale.MaxBpm) : (n < 0 || n >= TempoScale.Count))
                    continue;
                double d = j + shift, a = Math.Abs(d);
                if (a >= 3.4)
                    continue;
                double x = c == 0 ? 53 : c == 1 ? 127 : 231;
                double y = 396 + 23 * d - 0.55 * d * d * d;
                dc.PushOpacity(Math.Pow(1 - a / 3.4, 1.65));
                dc.PushTransform(new ScaleTransform(1 - 0.022 * a, 1 - 0.065 * a * a, x, y));
                Text(c == 2 ? TempoScale.At(n).Name : n.ToString(), x, y, c == 2 ? 20 : 22, ink);
                dc.Pop();
                dc.Pop();
            }
        }

        const double ChoiceWidth = 94;

        void DrawSettings()
        {
            Box(8, 46, 304, 201, 13, bg, edge);
            DrawChoices(73, ui.Sounds, audio.Pattern.Bank, 13);
            DrawChoices(121, ui.Themes, (int)appearance, 14);
            DrawChoices(169, ui.Languages, (int)languageMode, 14);
            Box(17, 197, 286, 40, 10, plate);
            Text(ui.CloseToTray, 30, 217, 14, ink, true, left: true);
            Box(247, 205, 44, 24, 12, closeToTray ? active : ColorOf(dark ? "535357" : "C5C5CB"));
            dc.DrawEllipse(Brushes.White, null, new Point(closeToTray ? 279 : 259, 217), 9, 9);
        }

        void DrawChoices(double y, string[] items, int picked, double size)
        {
            Box(17, y - 20, 286, 40, 10, plate);
            Box(19 + picked * ChoiceWidth, y - 18, ChoiceWidth, 36, 9, bg, edge);
            for (int i = 0; i < items.Length; i++)
                Text(items[i], 19 + (i + 0.5) * ChoiceWidth, y, size, i == picked ? active : muted, true);
        }
    }
}
