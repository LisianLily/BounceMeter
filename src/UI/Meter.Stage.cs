using System;
using System.Windows;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        static readonly Color[] lightTones =
        {
            Color.FromRgb(177, 177, 177),
            Color.FromRgb(252, 252, 252),
            Color.FromRgb(46, 46, 46)
        };
        // Medium, soft and bright voices keep the same audio indices in both themes.
        static readonly Color[] darkTones =
        {
            Color.FromRgb(102, 67, 30),
            Color.FromRgb(25, 25, 25),
            Color.FromRgb(255, 150, 38)
        };

        Color[] TonePalette { get { return dark ? darkTones : lightTones; } }

        static byte Blend(byte from, byte to, double amount)
        {
            return (byte)Math.Round(from + (to - from) * amount);
        }

        long revealEnd = -1000, rotated = -1000, switched = -1000;
        int selected, lastHit = -1, startVolume;
        long lastHitTime;
        double Floor
        {
            get
            {
                return mini ? 135 : 278;
            }
        }

        double Travel
        {
            get
            {
                return Floor - (mini ? 10 : 16) - 48;
            }
        }

        double Gap
        {
            get
            {
                return Math.Min(9, 30.0 / audio.Pattern.Beats);
            }
        }

        double Pitch
        {
            get
            {
                return (294 + Gap) / audio.Pattern.Beats;
            }
        }

        double Center(int i)
        {
            return 13 + (i + 0.5) * Pitch - Gap / 2;
        }

        int Lane(double x)
        {
            return Clamp((int)Math.Floor((x - 13 + Gap / 2) / Pitch), 0, audio.Pattern.Beats - 1);
        }

        void Voice()
        {
            selected = Math.Min(selected, audio.Pattern.Beats - 1);
            audio.Pattern.Tones[selected] = (audio.Pattern.Tones[selected] + 1) % 3;
            rotated = clock.ElapsedMilliseconds;
            revealEnd = rotated + 850;
            InvalidateVisual();
            Animate();
        }

        // WPF retains these transforms. During steady playback only the ball and
        // the depressed pad move, leaving the text, wheels and shadows intact.
        readonly TranslateTransform ballOffset = new TranslateTransform();
        readonly TranslateTransform[] padOffsets = new TranslateTransform[BeatPattern.Capacity];
        int dipped = -1;

        double BallRadius { get { return Math.Min(mini ? 9 : 15, (Pitch - Gap) / 2); } }

        void UpdateMotion(long now)
        {
            double visible = playing ? 1 : Math.Max(0, 1 - (now - switched) / 170.0);
            if (ball.Opacity != visible) ball.Opacity = visible;
            int n = audio.Pattern.Beats;
            double p = playing ? audio.Position : stoppedAt, f = p - Math.Floor(p);
            int current = (int)p % n, next = (current + 1) % n;
            if (dipped >= 0 && dipped != current)
                padOffsets[dipped].Y = 0;
            dipped = current;
            // Travel to the next lane, including the return from the last lane.
            double bounce = 4 * f * (1 - f);
            padOffsets[current].Y = (mini ? 3 : 7) * bounce * visible;
            double radius = BallRadius;
            double bottom = Floor - (mini ? 10 : 16);
            double peak = bottom - 2 * radius - 50;
            ballOffset.X = Center(current) + (Center(next) - Center(current)) * f;
            ballOffset.Y = bottom - radius - bounce * peak * (0.10 + 0.90 * audio.Pattern.Volumes[next] / 100.0);
        }

        void Stage()
        {
            long now = clock.ElapsedMilliseconds;
            UpdateMotion(now);
            int n = audio.Pattern.Beats;
            double width = Pitch - Gap, height = mini ? 10 : 16;
            double bottom = Floor - height;
            var tones = TonePalette;
            var stroke = dark ? active : ColorOf("26000000");
            var shadow = ColorOf("0B000000");
            double reveal = drag == DragTarget.Lane ? 1 : Math.Max(0, Math.Min(1, (revealEnd - now) / 220.0));
            if (now < revealEnd)
                redrawAt = now - rotated < 190 || now >= revealEnd - 220 ? now : revealEnd - 220;
            for (int i = 0; i < n; i++)
            {
                double x = Center(i), left = x - width / 2;
                double top = bottom - (bottom - 48) * audio.Pattern.Volumes[i] / 100.0;
                Box(left, top, width, bottom - top + height / 2, 1, plate);
                double turn = audio.Pattern.Tones[i];
                if (i == selected)
                {
                    turn -= Math.Pow(Math.Max(0, 1 - (now - rotated) / 190.0), 2);
                    if (reveal > 0)
                    {
                        dc.PushOpacity(reveal);
                        Box(left, top, width, bottom - top + height / 2, 1, ColorOf(dark ? "22000000" : "10000000"));
                        double scale = Math.Min(1, width / 34);
                        for (int k = 0; k < 3; k++)
                        {
                            double angle = (k - turn) * Math.PI * 2 / 3;
                            double r = (6 + 3 * Math.Cos(angle)) * scale;
                            var dot = new Point(x + 11 * scale * Math.Sin(angle), (mini ? 80 : 107) - 11 * scale * Math.Cos(angle));
                            dc.DrawEllipse(new SolidColorBrush(tones[k]), new Pen(stroke, 0.8), dot, r, r);
                        }

                        dc.Pop();
                    }
                }

                int a = ((int)Math.Floor(turn) + 3) % 3;
                double t = turn - Math.Floor(turn);
                Color from = tones[a], to = tones[(a + 1) % 3];
                Color fill = Color.FromRgb(Blend(from.R, to.R, t), Blend(from.G, to.G, t), Blend(from.B, to.B, t));
                dc.PushTransform(padOffsets[i]);
                for (int j = 3; j > 0; j--)
                    Box(left - j / 2.0, bottom + j, width + j, height + j, height / 2, shadow);
                Box(left, bottom, width, height, height / 2, new SolidColorBrush(fill), stroke);
                dc.Pop();
            }

            if (ball.Opacity > 0)
            {
                dc.PushTransform(ballOffset);
                dc.DrawEllipse(ball, null, new Point(), BallRadius, BallRadius);
                dc.Pop();
            }

            if (drag == DragTarget.Lane && moved)
            {
                double x = Math.Max(55, Math.Min(265, Center(selected)));
                Box(x - 41, 51, 82, 25, 12, ink);
                Text((selected + 1) + " · " + audio.Pattern.Volumes[selected] + "%", x, 63, 13, bg, true);
            }
        }
    }
}
