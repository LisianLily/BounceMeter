using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        RenderTargetBitmap Snapshot(string name)
        {
            InvalidateVisual();
            Host.Measure(new Size(320, HeightNow));
            Host.Arrange(new Rect(0, 0, 320, HeightNow));
            Host.UpdateLayout();
            var bmp = new RenderTargetBitmap(320, HeightNow, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(Host);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(name + ".png"))
                png.Save(f);
            return bmp;
        }

        void CheckPin(string theme)
        {
            var pin = new Point(160, 24);
            foreach (bool pinned in new[] { false, true })
            {
                Begin(pin);
                End(pin);
                until = 0;
                var frame = Snapshot(theme + (pinned ? "-pinned" : "-unpinned"));
                var pixel = new byte[4];
                frame.CopyPixels(new Int32Rect(160, 24, 1, 1), pixel, 4, 0);
                Color expected = ((SolidColorBrush)(pinned ? active : bg)).Color;
                if (win.Topmost != pinned || pixel[0] != expected.B || pixel[1] != expected.G || pixel[2] != expected.R)
                    throw new Exception("Pin fill does not match window state: " + theme);
            }
        }

        internal void Test()
        {
            if (languageMode != LanguageMode.System || ui != ResolveLanguage(LanguageMode.System, GetUserDefaultUILanguage()))
                throw new Exception("Initial display language");
            SetLanguage(LanguageMode.Chinese);
            appearance = Appearance.Light;
            ApplyAppearance(true);
            Snapshot("light");
            CheckPin("light");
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
            Snapshot("presets-empty");
            SelectRow(new Point(248, 137));
            if (nameInput.Text != "5 拍 77 BPM") throw new Exception("default name");
            Snapshot("name-light");
            ClickEditorButton("保存");
            audio.Pattern.Volumes[2] = 0;
            audio.Pattern.Tones[4] = 0;
            sheet = Sheet.Presets;
            SelectRow(new Point(110, 260));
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
            CheckPin("dark-mini");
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
            SetLanguage(LanguageMode.System, 0x0804);
            Snapshot("menu");
            CheckTrayOption();
            SetLanguage(LanguageMode.Chinese);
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
            CheckPresetPanel();
            CheckTempoScale();
            CheckAudio();
            CheckDarkPalette();
            CheckPlaybackMotion(false);
            CheckPlaybackMotion(true);
            CheckLanguages();
            CheckTrayMenu();
            File.WriteAllText("test.log", "Tray preference, system/Chinese/English UI, language persistence, localized presets, play on press, quick restart, normal/mini motion and fade, preset naming, renaming, cancellation, dark palette, 17 tempo presets, BPM 20-300, TAP, drag, double tap, preset, per-beat gain/mute/voice OK. 137 and 300 BPM onset tests passed. waveOut failed=" + failed + ", position=" + pos);
        }

        void CheckTrayMenu()
        {
            using (var menu = CreateTrayMenu())
            {
                foreach (bool useDark in new[] { true, false })
                {
                    TrayMenuRenderer.Apply(menu, useDark);
                    if (System.Windows.Forms.SystemInformation.HighContrast)
                    {
                        if (menu.RenderMode != System.Windows.Forms.ToolStripRenderMode.System)
                            throw new Exception("Tray menu high contrast");
                        return;
                    }
                    menu.Size = menu.GetPreferredSize(System.Drawing.Size.Empty);
                    menu.PerformLayout();
                    menu.Items[1].Select();
                    using (var image = new System.Drawing.Bitmap(menu.Width, menu.Height))
                    {
                        menu.DrawToBitmap(image, menu.ClientRectangle);
                        var row = menu.Items[1].Bounds;
                        var selected = image.GetPixel(row.Right - row.Height / 3, row.Top + row.Height / 2);
                        if ((menu.BackColor.GetBrightness() < 0.5) != useDark ||
                            (menu.ForeColor.GetBrightness() > 0.5) != useDark ||
                            selected.ToArgb() == menu.BackColor.ToArgb())
                            throw new Exception("Tray menu theme or selection");
                        image.Save(useDark ? "tray-dark.png" : "tray-light.png");
                    }
                }
            }
        }

        void CheckTrayOption()
        {
            if (closeToTray || TrayVisible || HeightNow != 254)
                throw new Exception("Tray default or mini settings layout");
            var toggle = new Point(273, 217);
            var menu = new Point(200, 24);
            Begin(toggle); End(toggle);
            if (!closeToTray || ui.CloseToTray != "关闭时保留到托盘" || sheet != Sheet.Settings)
                throw new Exception("Tray switch");
            Snapshot("tray-on");
            Begin(menu); End(menu);
            if (HeightNow != 206 || !closeToTray) throw new Exception("Mini window height");
            Begin(menu); End(menu);
            var label = new Point(85, 217);
            Begin(label); End(label);
            if (closeToTray) throw new Exception("Tray switch label");
        }

        void CheckLanguages()
        {
            if (ResolveLanguage(LanguageMode.System, 0x0804) != UiText.Chinese ||
                ResolveLanguage(LanguageMode.System, 0x0404) != UiText.Chinese ||
                ResolveLanguage(LanguageMode.System, 0x0409) != UiText.English ||
                ResolveLanguage(LanguageMode.System, 0x040c) != UiText.English)
                throw new Exception("Display language fallback");

            sheet = Sheet.Settings;
            var english = new Point(254, 169);
            Begin(english); End(english);
            FollowWindowsLanguage();
            if (ui != UiText.English || languageMode != LanguageMode.English)
                throw new Exception("Manual English");
            Snapshot("manual-en");
            SetLanguage(LanguageMode.System, 0x0409);
            ApplyAppearance(false);
            Snapshot("menu-en");
            ApplyAppearance(true);
            SetLanguage(LanguageMode.English);
            mini = false;
            sheet = Sheet.Closed;
            switched = -1000;
            audio.Pattern.Beats = 1;
            audio.Pattern.Bpm = 120;
            Resize();
            Snapshot("main-en");
            presets.Clear();
            sheet = Sheet.Presets;
            ShowNameEditor();
            if (nameInput.Text != "1 beat · 120 BPM") throw new Exception("Singular beat");
            ClickEditorButton("Cancel");
            audio.Pattern.Beats = 4;
            ShowNameEditor();
            if (nameInput.Text != "4 beats · 120 BPM") throw new Exception("Plural beats");
            Snapshot("name-en");
            ClickEditorButton("Save");
            if (SplitPreset(presets[0])[4] != "") throw new Exception("Stored localized label");
            presets.Add("3,97,,,3 拍 97 BPM");
            presets.Add("7,150,,,练习, B");
            sheet = Sheet.Presets;
            ResetPresetPanel();
            Snapshot("presets-en");
            if (PresetName(SplitPreset(presets[1])) != "3 beats · 97 BPM")
                throw new Exception("Legacy generated label");
            ShowNameEditor();
            nameInput.Text = "练习, B draft";
            SetLanguage(LanguageMode.System, 0x0804);
            if (nameInput.Text != "练习, B draft") throw new Exception("Draft lost");
            ClickEditorButton("取消");
            if (PresetName(SplitPreset(presets[0])) != "4 拍 120 BPM")
                throw new Exception("Localized automatic label");
            SetLanguage(LanguageMode.English);
            editing = true;
            pendingDelete = 0;
            Snapshot("delete-en");
            ResetPresetPanel();

            string file = Path.GetTempFileName();
            try
            {
                closeToTray = true;
                Save(file);
                closeToTray = false;
                SetLanguage(LanguageMode.Chinese);
                presets.Clear();
                LoadSettings(file);
                if (!closeToTray || ui != UiText.English || languageMode != LanguageMode.English ||
                    PresetName(SplitPreset(presets[2])) != "练习, B")
                    throw new Exception("Persisted language or custom label");
                const string legacy = "3,97,65,Auto,False,True,0,1,65:65:65,0:0:0";
                File.WriteAllText(file, legacy + ",en");
                presets.Clear();
                LoadSettings(file);
                if (closeToTray || ui != UiText.English)
                    throw new Exception("Legacy settings should exit on close");
                File.WriteAllText(file, legacy + "\n3,97");
                presets.Clear();
                LoadSettings(file);
                if (languageMode != LanguageMode.System || presets.Count != 1 ||
                    ui != ResolveLanguage(LanguageMode.System, GetUserDefaultUILanguage()))
                    throw new Exception("Legacy language setting");
            }
            finally { File.Delete(file); }
            sheet = Sheet.Settings;
            SelectRow(new Point(160, 169));
            if (ui != UiText.Chinese || languageMode != LanguageMode.Chinese)
                throw new Exception("Manual Chinese");
            SelectRow(new Point(66, 169));
            if (languageMode != LanguageMode.System || ui != ResolveLanguage(languageMode, GetUserDefaultUILanguage()))
                throw new Exception("Follow Windows");
        }

        void CheckPlaybackMotion(bool compact)
        {
            mini = compact;
            Resize();
            audio.Pattern.Beats = 2;
            audio.Pattern.Volumes[1] = 100;
            var play = new Point(84, Bottom);
            for (int i = 0; i < 3; i++)
            {
                Begin(play);
                if (!playing) throw new Exception("Play must start on press");
                End(play);
                if (!playing) throw new Exception("Release toggled playback again");
                if (i == 2) break;
                Begin(play);
                End(play);
                if (playing) throw new Exception("Quick stop");
            }

            Snapshot(mini ? "play-mini" : "play");
            if (ball.Opacity != 1) throw new Exception("First frame faded");
            Begin(play);
            End(play);
            if (playing) throw new Exception("Stop");

            // Move to the apex without rebuilding the scene. The retained drawing
            // must show the orange ball halfway between two equal-width lanes.
            stoppedAt = 0.5;
            UpdateMotion(switched);
            var frame = new RenderTargetBitmap(320, HeightNow, 96, 96, PixelFormats.Pbgra32);
            frame.Render(Host);
            var pixel = new byte[4];
            frame.CopyPixels(new Int32Rect(160, mini ? 59 : 65, 1, 1), pixel, 4, 0);
            if (pixel[0] != 38 || pixel[1] != 150 || pixel[2] != 255 || padOffsets[0].Y <= 0)
                throw new Exception("Retained ball or pad did not move");
            UpdateMotion(switched + 180);
            if (ball.Opacity != 0 || padOffsets[0].Y != 0) throw new Exception("Stop fade");
        }

        void CheckDarkPalette()
        {
            ApplyAppearance(true);
            int[] levels = { 48, 72, 100, 72, 53, 100 };
            int[] voices = { 1, 0, 0, 0, 2, 0 };
            audio.Pattern.Beats = 6;
            audio.Pattern.Bpm = 190;
            Array.Copy(levels, audio.Pattern.Volumes, 6);
            Array.Copy(voices, audio.Pattern.Tones, 6);
            revealEnd = until = 0;
            lastTap = rotated = switched = -1000;
            Snapshot("dark-six");
            sheet = Sheet.Presets;
            ShowNameEditor();
            Snapshot("name-dark");
            ClickEditorButton("取消");
            sheet = Sheet.Closed;
        }

        void ClickEditorButton(string caption)
        {
            var panel = (StackPanel)((Border)nameOverlay.Child).Child;
            var buttons = (Grid)panel.Children[panel.Children.Count - 1];
            foreach (Button button in buttons.Children)
            {
                if (!caption.Equals(button.Content)) continue;
                button.ApplyTemplate();
                var pill = button.Template.FindName("Pill", button) as Border;
                if (pill == null || pill.CornerRadius.TopLeft < 20)
                    throw new Exception("Missing rounded editor button");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (nameOverlay != null) throw new Exception("Editor did not close");
                return;
            }
            throw new Exception("Missing editor action " + caption);
        }

        void CheckPresetPanel()
        {
            presets.Clear();
            var save = new Point(248, 137);
            var folder = new Point(26, 24);
            var edit = new Point(280, 210);
            var beats = new[] { 16, 1, 4, 6, 5, 3, 4 };
            var speeds = new[] { 300, 24, 132, 109, 77, 65, 97 };
            for (int i = 0; i < beats.Length; i++)
            {
                audio.Pattern.Bpm = speeds[i];
                audio.Pattern.Beats = beats[i];
                for (int j = 0; j < beats[i]; j++)
                    audio.Pattern.Volumes[j] = j == 0 ? 100 : (j * 37 + i * 13) % 90;
                Begin(folder); End(folder);
                Begin(save); End(save);
                if (i == 6) nameInput.Text = "每日练习, A 段";
                if (i == 5) nameInput.Text = "三拍子";
                if (i == 4) nameInput.Text = "五拍重音练习";
                if (i == 3) nameInput.Text = " ";
                FinishNameEditor(true);
            }
            if (PresetName(SplitPreset(presets[3])) != "6 拍 109 BPM") throw new Exception("empty label");
            Begin(folder); End(folder);
            if (presets.Count != 7 || sheet != Sheet.Presets) throw new Exception("save panel");
            ApplyAppearance(false);
            Snapshot("presets");
            ApplyAppearance(true);
            Snapshot("presets-dark");
            SelectRow(save);
            if (nameInput.Text != "每日练习, A 段") throw new Exception("saved label");
            nameInput.Text = "discard";
            FinishNameEditor(false);
            SelectRow(save);
            if (nameInput.Text != "每日练习, A 段") throw new Exception("cancel label");
            ClickEditorButton("更新");
            if (presets.Count != 7) throw new Exception("update slot");
            presets.Add("7,120");
            presets.Add("8,150");
            Begin(folder); End(folder);
            var bottom = new Point(120, 500);
            var top = new Point(120, 240);
            Begin(bottom); Move(top); End(top);
            if (sheet != Sheet.Presets || presetOffset != 4 * RowHeight) throw new Exception("preset scroll");
            Snapshot("presets-end");
            Begin(edit); End(edit);
            SelectRow(bottom);
            if (nameInput.Text != "8 拍 150 BPM") throw new Exception("legacy name");
            nameInput.Text = "慢练, 加速";
            ClickEditorButton("保存");
            if (PresetName(SplitPreset(presets[8])) != "慢练, 加速") throw new Exception("rename");
            string temporaryFile = Path.GetTempFileName();
            try
            {
                var original = presets.ToArray();
                Save(temporaryFile);
                presets.Clear();
                LoadSettings(temporaryFile);
                if (presets.Count != original.Length) throw new Exception("preset file count");
                for (int i = 0; i < original.Length; i++)
                    if (original[i] != presets[i]) throw new Exception("preset file content");
            }
            finally
            {
                File.Delete(temporaryFile);
            }
            Begin(edit); End(edit);
            var trash = new Point(281, 500);
            Begin(trash); End(trash);
            if (presets.Count != 9 || pendingDelete != 8) throw new Exception("confirm deletion");
            Snapshot("presets-delete");
            SelectRow(new Point(190, 500));
            if (presets.Count != 9 || pendingDelete != -1) throw new Exception("cancel deletion");
            SelectRow(trash);
            SelectRow(trash);
            if (presets.Count != 8 || presetOffset != 3 * RowHeight) throw new Exception("delete preset");
            SelectRow(edit);
            SelectRow(bottom);
            if (audio.Pattern.Bpm != 120 || audio.Pattern.Beats != 7) throw new Exception("legacy preset");
            audio.Pattern.Beats = 1;
            ResetPresetPanel();
            ApplyAppearance(WindowsDark());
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
            var settings = new BeatPattern();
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
                int voice = (i / 16) % (UiText.English.Sounds.Length * 3);
                for (int k = 0; k < 4; k++)
                {
                    settings.Tones[k] = voice % 3;
                    settings.Volumes[k] = 65;
                }

                r.Fill(samples, 137, 4, settings.Volumes, settings.Tones, voice / 3);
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
