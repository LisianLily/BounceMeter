using System;
using System.Windows;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        const int PresetLimit = 9;
        const int ListTop = 232;
        const int RowHeight = 59;
        const int VisibleRows = 5;
        const int ListHeight = VisibleRows * RowHeight;
        readonly Rect saveButton = new Rect(202, 112, 92, 48);
        readonly Rect doneButton = new Rect(244, 48, 68, 42);
        readonly Rect editButton = new Rect(243, 189, 68, 43);
        Brush presetTint, presetBar, presetDanger, presetFaint;
        double presetOffset, scrollStart;
        bool editing;
        int pendingDelete = -1;
        readonly BeatPattern preview = new BeatPattern();

        void ResetPresetPanel()
        {
            editing = false;
            pendingDelete = -1;
            presetOffset = 0;
            until = 0;
        }

        void ScrollPresets(double offset)
        {
            double max = Math.Max(0, presets.Count * RowHeight - ListHeight);
            presetOffset = Math.Min(max, Math.Max(0, offset));
            InvalidateVisual();
        }

        string PresetKey()
        {
            return audio.Pattern.Beats + "," + audio.Pattern.Bpm;
        }

        static bool SameSlot(string item, string key)
        {
            return item == key || item.StartsWith(key + ",", StringComparison.Ordinal);
        }

        void DrawSpeed(int bpm, double x, double y, double size, Brush color)
        {
            double width = Text(bpm.ToString(), x, y, size, color, true, left: true);
            Text("BPM", x + width + 5, y + size * 0.14, size > 20 ? 13 : 11, muted, true, left: true);
        }

        string TempoCaption(int beats, int bpm)
        {
            return ui.BeatCount(beats.ToString()) + "  ·  " + TempoScale.At(TempoScale.NearestIndex(bpm)).Name;
        }

        void DrawPresets()
        {
            string key = PresetKey();
            bool update = presets.Exists(item => SameSlot(item, key));
            Text(ui.Presets, 17, 68, 21, ink, true, left: true);
            Text(ui.Done, 286, 69, 14, active, true);

            Box(14, 94, 292, 90, 17, presetTint);
            DrawSpeed(audio.Pattern.Bpm, 30, 123, 32, ink);
            Text(TempoCaption(audio.Pattern.Beats, audio.Pattern.Bpm), 31, 157, 14, muted, left: true);
            bool pressed = drag == DragTarget.Button && saveButton.Contains(down) && !moved;
            dc.PushOpacity(pressed ? 0.7 : 1);
            Box(204, 116, 88, 42, 21, active);
            Icon(update ? "\uE74E" : "\uE710", update && ui == UiText.English ? 221 : 226, 137, bg, 14);
            Text(update ? ui.Update : ui.Save, 258, 137, 14, bg, true);
            dc.Pop();

            Text(ui.Saved, 18, 210, 14, ink, true, left: true);
            Text(presets.Count + " / " + PresetLimit, 82, 210, 12, muted);
            if (presets.Count == 0)
            {
                DrawEmptyPresets();
                return;
            }

            Text(editing ? ui.Cancel : ui.Edit, 280, 210, 14, active, true);
            dc.PushClip(new RectangleGeometry(new Rect(13, ListTop, 294, ListHeight)));
            for (int i = 0; i < presets.Count; i++)
            {
                double top = ListTop + i * RowHeight - presetOffset;
                if (top >= ListTop + ListHeight || top + RowHeight <= ListTop)
                    continue;
                DrawPresetRow(i, top, key);
            }
            dc.Pop();

            if (presets.Count > VisibleRows)
            {
                double scale = (double)VisibleRows / presets.Count;
                Box(311, ListTop + presetOffset * scale, 3, ListHeight * scale, 1.5, presetFaint);
            }
        }

        void DrawPresetRow(int i, double top, string key)
        {
            double y = top + RowHeight / 2.0;
            string[] parts = SplitPreset(presets[i]);
            int beats = int.Parse(parts[0]), bpm = int.Parse(parts[1]);
            bool current = SameSlot(presets[i], key);
            bool hasPattern = parts.Length >= 4 && parts[2].Length > 0;
            if (hasPattern)
            {
                preview.Reset(65, 0);
                preview.Restore(parts[2], parts[3]);
                for (int k = 0; current && k < beats; k++)
                    current = preview.Volumes[k] == audio.Pattern.Volumes[k] &&
                              preview.Tones[k] == audio.Pattern.Tones[k];
            }

            bool pressed = drag == DragTarget.PresetList && !moved && down.Y >= top && down.Y < top + RowHeight;
            if (pressed || current)
                Box(14, top + 1, 292, RowHeight - 2, 13, pressed ? band : presetTint);
            else if (i != 0)
                Box(79, top, 217, 1, 0, edge);

            Box(23, y - 20, 45, 40, 10, current ? bg : plate);
            if (hasPattern)
            {
                double pitch = Math.Min(8, 36.0 / beats);
                double width = pitch * 0.68;
                for (int k = 0; k < beats; k++)
                {
                    double h = 2 + preview.Volumes[k] * 0.21;
                    double x = 45.5 + (k - (beats - 1) / 2.0) * pitch;
                    if (dark)
                    {
                        Box(x - width / 2, y + 9 - h, width, h, 0.5, edge);
                        Box(x - width / 2, y + 9, width, 3, 1.5,
                            new SolidColorBrush(TonePalette[preview.Tones[k]]), active, 0.6);
                    }
                    else
                        Box(x - width / 2, y + 11 - h, width, h, width / 2,
                            preview.Volumes[k] == 0 ? presetFaint : current ? active : presetBar);
                }
            }
            else
                Icon("\uE8D6", 45, y, muted, 18);

            string name = PresetName(parts);
            double maxWidth = pendingDelete == i ? 85 : editing ? 135 : 175;
            var title = new FormattedText(name, ui.Culture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal,
                    FontWeights.SemiBold, FontStretches.Normal), 15, current ? active : ink,
                VisualTreeHelper.GetDpi(this).PixelsPerDip)
            {
                MaxLineCount = 1, MaxTextWidth = maxWidth, Trimming = TextTrimming.CharacterEllipsis
            };
            dc.DrawText(title, new Point(80, y - 11 - title.Height / 2));
            if (pendingDelete == i)
            {
                Text(ui.ConfirmDelete, 80, y + 11, 12.5, presetDanger, left: true);
                Text(ui.Cancel, 191, y, 14, muted, true);
                Box(226, y - 18, 70, 36, 18, presetDanger);
                Text(ui.Delete, 261, y, 14, bg, true);
                return;
            }

            string summary = ui.DefaultName(parts[0], parts[1]);
            Text(name == summary ? TempoScale.At(TempoScale.NearestIndex(bpm)).Name : summary,
                80, y + 11, 12.5, muted, left: true);
            if (editing)
            {
                Icon("\uE70F", 237, y, active, 16);
                Icon("\uE74D", 282, y, presetDanger, 17);
            }
            else if (current)
            {
                Box(271, y - 11, 22, 22, 11, active);
                Icon("\uE73E", 282, y, bg, 12);
            }
            else
                Icon("\uE76C", 282, y, muted, 13);
        }

        void DrawEmptyPresets()
        {
            // Echo the bouncing ball and three lanes from the main view.
            Box(119, 314, 22, 38, 5, presetTint);
            Box(149, 296, 22, 56, 5, presetTint);
            Box(179, 325, 22, 27, 5, presetTint);
            for (int i = 0; i < 3; i++)
                Box(119 + i * 30, 347, 22, 6, 3, i == 1 ? active : presetBar);
            dc.DrawEllipse(active, null, new Point(160, 308), 7, 7);
            Text(ui.EmptyTitle, 160, 384, 16, ink, true);
            Text(ui.EmptyHint, 160, 411, 13, muted);
        }

        void SelectPreset(Point p)
        {
            if (doneButton.Contains(p))
                sheet = Sheet.Closed;
            else if (saveButton.Contains(p))
            {
                ShowNameEditor();
                return;
            }
            else if (editButton.Contains(p) && presets.Count > 0)
            {
                editing = !editing;
                pendingDelete = -1;
            }
            else if (p.Y >= ListTop && p.Y < ListTop + ListHeight && p.X >= 13 && p.X <= 307)
            {
                int i = (int)((p.Y - ListTop + presetOffset) / RowHeight);
                if (i >= presets.Count) return;
                if (editing)
                {
                    if (pendingDelete == i && p.X >= 223)
                    {
                        presets.RemoveAt(i);
                        pendingDelete = -1;
                        if (presets.Count == 0) editing = false;
                        ScrollPresets(presetOffset);
                    }
                    else if (pendingDelete == i || p.X >= 260)
                        pendingDelete = pendingDelete == i ? -1 : i;
                    else
                    {
                        pendingDelete = -1;
                        ShowNameEditor(i);
                        return;
                    }
                }
                else
                {
                    string[] parts = SplitPreset(presets[i]);
                    audio.Pattern.Beats = int.Parse(parts[0]);
                    audio.Pattern.Bpm = int.Parse(parts[1]);
                    UpdateTrayTempo();
                    if (parts.Length >= 4) audio.Pattern.Restore(parts[2], parts[3]);
                    sheet = Sheet.Closed;
                }
            }
            Resize();
        }
    }
}
