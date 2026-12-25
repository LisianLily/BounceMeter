using System;
using System.Collections.Generic;
using System.IO;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        readonly List<string> presets = new List<string>();
        static readonly string settingsFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BounceMeter", "settings.txt");
        // The first eight fields also support settings created before per-beat controls.
        void LoadSettings(string file)
        {
            try
            {
                if (!File.Exists(file))
                    return;
                string[] lines = File.ReadAllLines(file);
                string[] a = lines[0].Split(',');
                if (a.Length < 6)
                    return;
                string language = a.Length > 10 ? a[10] : "auto";
                closeToTray = a.Length > 11 && a[11] == "True";
                SetLanguage(language == "zh" ? LanguageMode.Chinese :
                    language == "en" ? LanguageMode.English : LanguageMode.System);
                int oldTone = a.Length >= 7 ? Clamp(int.Parse(a[6]), 0, 2) : 0;
                if (a.Length >= 8)
                    audio.Pattern.Bank = Clamp(int.Parse(a[7]), 0, ui.Sounds.Length - 1);
                audio.Pattern.Beats = Clamp(int.Parse(a[0]), 1, 16);
                audio.Pattern.Bpm = Clamp(int.Parse(a[1]), TempoScale.MinBpm, TempoScale.MaxBpm);
                int oldVolume = Clamp(int.Parse(a[2]), 0, 100);
                audio.Pattern.Reset(oldVolume, oldTone);
                if (a.Length >= 10)
                    audio.Pattern.Restore(a[8], a[9]);
                appearance = a[3] == "Auto" ? Appearance.System : a[3] == "True" ? Appearance.Dark : Appearance.Light;
                mini = a[4] == "True";
                win.Topmost = a[5] == "True";
                for (int i = 1; i < lines.Length && i <= PresetLimit; i++)
                {
                    var b = SplitPreset(lines[i]);
                    int n, m;
                    if ((b.Length == 2 || b.Length >= 4) && int.TryParse(b[0], out n) && int.TryParse(b[1], out m) && n >= 1 && n <= 16 && m >= TempoScale.MinBpm && m <= TempoScale.MaxBpm)
                        presets.Add(lines[i]);
                }
            }
            catch (Exception)
            {
                Notify(ui.ReadError);
            }
        }

        void Save(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var lines = new List<string>(presets);
                string language = languageMode == LanguageMode.Chinese ? "zh" :
                    languageMode == LanguageMode.English ? "en" : "auto";
                lines.Insert(0, string.Join(",", audio.Pattern.Beats, audio.Pattern.Bpm, audio.Pattern.Volumes[0],
                    appearance == Appearance.System ? "Auto" : dark.ToString(), mini, win.Topmost,
                    audio.Pattern.Tones[0], audio.Pattern.Bank, audio.Pattern.Serialize(), language, closeToTray));
                File.WriteAllLines(file, lines);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
