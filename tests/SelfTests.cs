using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        void Snapshot(string name)
        {
            InvalidateVisual();
            Measure(new Size(320, HeightNow));
            Arrange(new Rect(0, 0, 320, HeightNow));
            UpdateLayout();
            var bmp = new RenderTargetBitmap(320, HeightNow, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(this);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(name + ".png"))
                png.Save(f);
        }

        internal void Test()
        {
            appearance = Appearance.Light;
            ApplyAppearance(true);
            Snapshot("light");
            var point = new Point(155, 155);
            Begin(point);
            End(point);
            Begin(point);
            End(point);
            if (audio.Pattern.Tones[0] != 1)
                throw new Exception("double tap");
            rotated = -1000;
            Snapshot("selector");
            audio.Pattern.Beats = 5;
            var lane = new Point(Center(2), 190);
            Begin(lane);
            Move(new Point(lane.X, 80));
            End(new Point(lane.X, 80));
            if (audio.Pattern.Volumes[2] != 100 || audio.Pattern.Volumes[1] != 65 || audio.Pattern.Bpm != 77)
                throw new Exception("volume");
            Begin(lane);
            End(lane);
            Begin(lane);
            End(lane);
            if (audio.Pattern.Tones[2] != 1 || audio.Pattern.Tones[1] != 0)
                throw new Exception("voice");
            audio.Pattern.Volumes[0] = 58;
            audio.Pattern.Volumes[1] = 75;
            audio.Pattern.Volumes[3] = 75;
            audio.Pattern.Volumes[4] = 50;
            audio.Pattern.Tones[0] = 0;
            audio.Pattern.Tones[4] = 2;
            sheet = Sheet.Presets;
            SelectRow(new Point(160, 73));
            audio.Pattern.Volumes[2] = 0;
            audio.Pattern.Tones[4] = 0;
            sheet = Sheet.Presets;
            SelectRow(new Point(160, 121));
            until = 0;
            if (audio.Pattern.Volumes[2] != 100 || audio.Pattern.Tones[4] != 2)
                throw new Exception("restore");
            rotated = -1000;
            revealEnd = 0;
            selected = 0;
            Toggle();
            for (int i = 0; i < 300 && audio.Position < 1.42; i++)
                System.Threading.Thread.Sleep(10);
            Snapshot("multi");
            Toggle();
            audio.Pattern.Beats = 1;
            audio.Pattern.Volumes[0] = 100;
            Toggle();
            for (int i = 0; i < 300 && audio.Position < 0.26; i++)
                System.Threading.Thread.Sleep(10);
            Snapshot("bounce");
            double pos = audio.Position;
            bool failed = audio.Failed;
            Voice();
            revealEnd = 0;
            rotated = -1000;
            appearance = Appearance.Dark;
            ApplyAppearance(false);
            Snapshot("dark");
            mini = true;
            Resize();
            Snapshot("mini");
            sheet = Sheet.Settings;
            Resize();
            SelectRow(new Point(160, 73));
            if (audio.Pattern.Bank != 1 || audio.Pattern.Tones[0] != 1 || audio.Pattern.Bpm != 77 || !playing)
                throw new Exception("Click");
            SelectRow(new Point(254, 73));
            if (audio.Pattern.Bank != 2 || audio.Pattern.Tones[0] != 1 || audio.Pattern.Bpm != 77 || !playing)
                throw new Exception("Sticks");
            Toggle();
            switched = -1000;
            SelectRow(new Point(160, 121));
            ApplyAppearance(true);
            if (dark)
                throw new Exception("manual light");
            SelectRow(new Point(254, 121));
            ApplyAppearance(false);
            if (!dark)
                throw new Exception("manual dark");
            SelectRow(new Point(66, 121));
            if (appearance != Appearance.System || dark != WindowsDark())
                throw new Exception("system");
            ApplyAppearance(!WindowsDark());
            bool handled = false;
            OnSettingsChanged(IntPtr.Zero, 0x001A, IntPtr.Zero, IntPtr.Zero, ref handled);
            if (dark != WindowsDark())
                throw new Exception("theme notification");
            Snapshot("menu");
            SelectRow(new Point(90, 73));
            if (audio.Pattern.Bank != 0)
                throw new Exception("Woodblocks");
            sheet = Sheet.Closed;
            mini = false;
            Resize();
            Begin(new Point(120, 400));
            Move(new Point(120, 352));
            End(new Point(120, 352));
            if (audio.Pattern.Bpm != 79)
                throw new Exception("drag");
            Tap(0);
            Tap(500);
            Tap(1000);
            if (audio.Pattern.Bpm != 120)
                throw new Exception("TAP");
            CheckTempoScale();
            CheckAudio();
            File.WriteAllText("test.log", "17 tempo presets, BPM 20-300, TAP, drag, double tap, preset, per-beat gain/mute/voice OK. 137 and 300 BPM onset tests passed. waveOut failed=" + failed + ", position=" + pos);
        }

        void CheckTempoScale()
        {
            int[] expected = { 24, 40, 45, 50, 55, 65, 69, 77, 83, 97, 109, 132, 140, 150, 167, 177, 190 };
            if (TempoScale.Count != expected.Length)
                throw new Exception("tempo count");
            audio.Pattern.Bpm = 20;
            Step(1, -1);
            Step(2, -1);
            if (audio.Pattern.Bpm != 20 || Tempo != 0)
                throw new Exception("minimum BPM");

            for (int i = 0; i < expected.Length; i++)
            {
                Step(2, i == 0 ? 0 : 1);
                if (Tempo != i || audio.Pattern.Bpm != expected[i])
                    throw new Exception("tempo step " + i);
                if (i == 0 || i == 11 || i == 14)
                    Snapshot("tempo-" + expected[i]);
            }

            for (int bpm = 20; bpm <= 300; bpm++)
            {
                audio.Pattern.Bpm = bpm;
                int distance = Math.Abs(TempoScale.At(Tempo).Bpm - bpm);
                foreach (int preset in expected)
                    if (Math.Abs(preset - bpm) < distance)
                        throw new Exception("nearest tempo " + bpm);
            }
            Step(1, 1);
            Step(2, 1);
            if (audio.Pattern.Bpm != 300 || TempoScale.At(Tempo).Name != "Prestissimo")
                throw new Exception("maximum BPM");
            Snapshot("tempo-300");
            Step(2, -1);
            if (audio.Pattern.Bpm != 177)
                throw new Exception("descending tempo");
            Tap(5000);
            Tap(5150);
            if (audio.Pattern.Bpm != 300)
                throw new Exception("TAP maximum");
        }

        static void CheckAudio()
        {
            var audio = new Player();
            var probe = new Rhythm();
            int[] levels =
            {
                100,
                50,
                0,
                100
            }, voices =
            {
                0,
                0,
                1,
                2
            };
            short[] pattern = new short[4 * 12000];
            probe.Fill(pattern, 240, 4, levels, voices, 0);
            int differences = 0;
            for (int j = 0; j < 12000; j++)
            {
                if (Math.Abs(pattern[j] - 2 * pattern[12000 + j]) > 1 || pattern[24000 + j] != 0)
                    throw new Exception("per-beat levels");
                if (pattern[j] != pattern[36000 + j])
                    differences++;
            }

            if (differences < 100)
                throw new Exception("per-beat voices");
            var r = new Rhythm();
            var samples = new short[480];
            int count = 0, previous = -20000;
            for (int i = 0; i < 6000; i++)
            {
                int voice = (i / 16) % (banks.Length * 3);
                for (int k = 0; k < 4; k++)
                {
                    audio.Pattern.Tones[k] = voice % 3;
                    audio.Pattern.Volumes[k] = 65;
                }

                r.Fill(samples, 137, 4, audio.Pattern.Volumes, audio.Pattern.Tones, voice / 3);
                for (int j = 0; j < 480; j++)
                {
                    int frame = i * 480 + j;
                    if (Math.Abs((int)samples[j]) > 600 && frame - previous > 12000)
                    {
                        if (Math.Abs(frame - count * 48000.0 * 60 / 137 - 96) > 30)
                            throw new Exception("onset");
                        previous = frame;
                        count++;
                    }
                }
            }

            if (count != 137 || Math.Abs(r.phase + r.beat - 1) > 0.000001)
                throw new Exception("timing");

            var fastest = new Rhythm();
            var second = new short[Rhythm.SampleRate];
            fastest.Fill(second, 300, 1, new[] { 100 }, new[] { 0 }, 0);
            // Five identical hits per second, separated by 9,600 samples.
            if (Array.TrueForAll(second, sample => sample == 0))
                throw new Exception("silent maximum BPM");
            for (int i = 9600; i < second.Length; i++)
                if (second[i] != second[i - 9600])
                    throw new Exception("300 BPM timing");
        }
    }
}
