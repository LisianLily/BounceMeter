using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        Border nameOverlay;
        TextBox nameInput;
        int renameIndex;
        string defaultName;

        // The fifth field is the entire label, including any commas. Older
        // settings have just beats/BPM or four fields with per-beat controls.
        static string[] SplitPreset(string row)
        {
            return row.Split(new[] { ',' }, 5);
        }

        static string DefaultName(string key)
        {
            return key.Replace(",", " 拍 ") + " BPM";
        }

        static string PresetName(string[] parts)
        {
            return parts.Length == 5 && !string.IsNullOrWhiteSpace(parts[4])
                ? parts[4] : DefaultName(parts[0] + "," + parts[1]);
        }

        void ShowNameEditor(int rename = -1)
        {
            if (nameOverlay != null) return;
            renameIndex = rename;
            string key = PresetKey();
            string record = rename >= 0 ? presets[rename] : presets.Find(row => SameSlot(row, key));
            string[] parts = record == null ? key.Split(',') : SplitPreset(record);
            defaultName = DefaultName(parts[0] + "," + parts[1]);
            var action = ColorOf(dark ? "409CFF" : "0064D2");
            var line = ColorOf(dark ? "535355" : "CECED2");
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = rename >= 0 ? "重命名预设" : record == null ? "保存节拍" : "更新节拍",
                FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = ink,
                TextAlignment = TextAlignment.Center, Margin = new Thickness(12, 19, 12, 14)
            });
            nameInput = new TextBox
            {
                Text = PresetName(parts), Foreground = ink, Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), CaretBrush = action, FontSize = 16,
                MaxLength = 60, Padding = new Thickness(7, 0, 7, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden
            };
            System.Windows.Automation.AutomationProperties.SetName(nameInput, "预设名称");
            content.Children.Add(new Border
            {
                Margin = new Thickness(16, 0, 16, 17), Height = 39,
                CornerRadius = new CornerRadius(8), Background = dark ? plate : bg,
                BorderBrush = line, BorderThickness = new Thickness(1), Child = nameInput
            });

            var buttons = new Grid { Height = 49 };
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < 2; i++)
            {
                bool accept = i == 1;
                var button = new Button
                {
                    Content = accept ? "保存" : "取消", FontSize = 16,
                    FontWeight = accept ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = action, Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0), Cursor = Cursors.Hand
                };
                button.Click += (s, e) => FinishNameEditor(accept);
                Grid.SetColumn(button, i);
                buttons.Children.Add(button);
            }
            buttons.Children.Add(new Border
            {
                Width = 1, Background = line, HorizontalAlignment = HorizontalAlignment.Right,
                IsHitTestVisible = false
            });
            content.Children.Add(new Border
            {
                BorderBrush = line, BorderThickness = new Thickness(0, 1, 0, 0), Child = buttons
            });
            nameOverlay = new Border
            {
                Background = ColorOf("85000000"), CornerRadius = new CornerRadius(15),
                Child = new Border
                {
                    Width = 272, CornerRadius = new CornerRadius(17), VerticalAlignment = VerticalAlignment.Center,
                    Background = ColorOf(dark ? "242424" : "F6F6F8"), Child = content
                }
            };
            nameOverlay.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Escape && e.Key != Key.Return) return;
                e.Handled = true;
                FinishNameEditor(e.Key == Key.Return);
            };
            KeyboardNavigation.SetTabNavigation(nameOverlay, KeyboardNavigationMode.Cycle);
            Host.Children.Add(nameOverlay);
            nameInput.SelectAll();
            nameInput.Focus();
        }

        void FinishNameEditor(bool accept)
        {
            if (nameOverlay == null) return;
            string name = nameInput.Text.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
            if (name.Length == 0) name = defaultName;
            Host.Children.Remove(nameOverlay);
            nameOverlay = null;
            nameInput = null;
            if (accept)
            {
                if (renameIndex >= 0)
                {
                    string[] old = SplitPreset(presets[renameIndex]);
                    string data = old.Length >= 4 ? old[2] + "," + old[3] : ",";
                    presets[renameIndex] = old[0] + "," + old[1] + "," + data + "," + name;
                    editing = false;
                    pendingDelete = -1;
                }
                else
                {
                    string key = PresetKey();
                    int replaced = presets.RemoveAll(item => SameSlot(item, key));
                    presets.Insert(0, key + "," + audio.Pattern.Serialize() + "," + name);
                    if (presets.Count > PresetLimit) presets.RemoveAt(PresetLimit);
                    sheet = Sheet.Closed;
                    Notify((replaced > 0 ? "已更新  " : "已保存  ") + audio.Pattern.Bpm + " BPM");
                }
            }
            Resize();
        }
    }
}
