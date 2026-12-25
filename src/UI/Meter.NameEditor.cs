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

        string PresetName(string[] parts)
        {
            // Older releases stored the generated Chinese label literally.
            if (parts.Length == 5 && !string.IsNullOrWhiteSpace(parts[4]) &&
                parts[4] != UiText.Chinese.DefaultName(parts[0], parts[1]))
                return parts[4];
            return ui.DefaultName(parts[0], parts[1]);
        }

        void RefreshNameEditor()
        {
            string draft = nameInput.Text;
            bool generated = draft == defaultName;
            int start = nameInput.SelectionStart, length = nameInput.SelectionLength;
            FinishNameEditor(false);
            ShowNameEditor(renameIndex);
            if (!generated)
            {
                nameInput.Text = draft;
                nameInput.Select(start, length);
            }
        }

        static Trigger PillState(DependencyProperty state, DependencyProperty property, Brush brush)
        {
            var trigger = new Trigger { Property = state, Value = true };
            trigger.Setters.Add(new Setter(property, brush, "Pill"));
            return trigger;
        }

        Button NameButton(bool accept, string label)
        {
            // All states paint the same rounded surface. A stock Button would
            // draw its rectangular hover background over the dialog corners.
            var pill = new FrameworkElementFactory(typeof(Border), "Pill");
            pill.SetValue(Border.CornerRadiusProperty, new CornerRadius(23));
            pill.SetValue(Border.BorderThicknessProperty, new Thickness(2));
            pill.SetValue(Border.BackgroundProperty, accept ? active : dark ? ColorOf("38383A") : band);
            var caption = new FrameworkElementFactory(typeof(ContentPresenter));
            caption.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            caption.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            pill.AppendChild(caption);

            var template = new ControlTemplate(typeof(Button)) { VisualTree = pill };
            var hover = accept ? ColorOf(dark ? "FFAB50" : "006D62") : ColorOf(dark ? "48484B" : "DCDCE1");
            var pressed = accept ? ColorOf(dark ? "E6841E" : "005C53") : ColorOf(dark ? "56565A" : "CCCCD2");
            template.Triggers.Add(PillState(IsMouseOverProperty, Border.BackgroundProperty, hover));
            template.Triggers.Add(PillState(Button.IsPressedProperty, Border.BackgroundProperty, pressed));
            template.Triggers.Add(PillState(IsKeyboardFocusedProperty, Border.BorderBrushProperty, accept ? ink : active));

            var button = new Button
            {
                Template = template, FocusVisualStyle = null, Cursor = Cursors.Hand,
                Content = label, Foreground = accept ? bg : ink, FontSize = 15,
                FontWeight = accept ? FontWeights.SemiBold : FontWeights.Normal
            };
            button.Click += (s, e) => FinishNameEditor(accept);
            return button;
        }

        void ShowNameEditor(int rename = -1)
        {
            if (nameOverlay != null) return;
            renameIndex = rename;
            string key = PresetKey();
            string record = rename >= 0 ? presets[rename] : presets.Find(row => SameSlot(row, key));
            string[] parts = record == null ? key.Split(',') : SplitPreset(record);
            defaultName = ui.DefaultName(parts[0], parts[1]);
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = rename >= 0 ? ui.RenameTitle : record == null ? ui.SaveTitle : ui.UpdateTitle,
                FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = ink,
                TextAlignment = TextAlignment.Center, Margin = new Thickness(12, 19, 12, 14)
            });
            nameInput = new TextBox
            {
                Text = PresetName(parts), Foreground = ink, Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), CaretBrush = active, FontSize = 16,
                SelectionBrush = active, SelectionOpacity = 0.28,
                MaxLength = 60, Padding = new Thickness(7, 0, 7, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden
            };
            System.Windows.Automation.AutomationProperties.SetName(nameInput, ui.NameLabel);
            var field = new Border
            {
                Margin = new Thickness(16, 0, 16, 16), Height = 40,
                CornerRadius = new CornerRadius(10), Background = plate,
                BorderBrush = edge, BorderThickness = new Thickness(1), Child = nameInput
            };
            nameInput.IsKeyboardFocusedChanged += (s, e) => field.BorderBrush = (bool)e.NewValue ? active : edge;
            content.Children.Add(field);

            // Reserve two pixels around the 42-unit buttons for the focus ring.
            var buttons = new Grid { Height = 46, Margin = new Thickness(14, 0, 14, 14) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            var confirm = NameButton(true, rename < 0 && record != null ? ui.Update : ui.Save);
            Grid.SetColumn(confirm, 2);
            buttons.Children.Add(NameButton(false, ui.Cancel));
            buttons.Children.Add(confirm);
            content.Children.Add(buttons);
            nameOverlay = new Border
            {
                Background = ColorOf("85000000"), CornerRadius = new CornerRadius(15),
                Child = new Border
                {
                    Width = 272, CornerRadius = new CornerRadius(17), VerticalAlignment = VerticalAlignment.Center,
                    Background = dark ? ColorOf("242424") : bg, Child = content
                }
            };
            nameOverlay.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Escape && !(e.Key == Key.Return && e.OriginalSource == nameInput)) return;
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
            // Empty means automatic. Custom names are never translated.
            if (name == defaultName) name = "";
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
                    Notify((replaced > 0 ? ui.Updated : ui.Saved) + "  " + audio.Pattern.Bpm + " BPM");
                }
            }
            Resize();
        }
    }
}
