using System;
using System.Windows;
using System.Windows.Input;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        Point down;
        double offset;
        void SelectRow(Point p)
        {
            int row = Math.Max(0, (int)((p.Y - 49) / 48));
            if (sheet == Sheet.Settings)
            {
                if (row == 0)
                {
                    audio.Pattern.Bank = Clamp((int)((p.X - 19) / bankWidth), 0, banks.Length - 1);
                    until = 0;
                    InvalidateVisual();
                    return;
                }

                if (row == 1)
                {
                    appearance = (Appearance)Clamp((int)((p.X - 19) / 94), 0, 2);
                    ApplyAppearance(WindowsDark());
                    return;
                }
            }
            else if (row == 0)
            {
                string prefix = audio.Pattern.Beats + "," + audio.Pattern.Bpm;
                string item = prefix + "," + audio.Pattern.Serialize();
                presets.RemoveAll(s => s == prefix || s.StartsWith(prefix + ","));
                presets.Insert(0, item);
                if (presets.Count > 9)
                    presets.RemoveAt(9);
                Notify("已保存   " + audio.Pattern.Bpm + " BPM");
            }
            else if (row <= presets.Count)
            {
                if (p.X >= 249)
                {
                    presets.RemoveAt(row - 1);
                    return;
                }

                string[] parts = presets[row - 1].Split(',');
                audio.Pattern.Beats = int.Parse(parts[0]);
                audio.Pattern.Bpm = int.Parse(parts[1]);
                if (parts.Length == 4)
                    audio.Pattern.Restore(parts[2], parts[3]);
            }

            sheet = Sheet.Closed;
            Resize();
        }

        int Column(Point p)
        {
            return mini ? 1 : p.X < 90 ? 0 : p.X < 166 ? 1 : 2;
        }

        bool moved;
        void Begin(Point p)
        {
            down = p;
            moved = false;
            offset = 0;
            if (p.Y < 48 && p.X >= 48 && p.X < 100)
                drag = DragTarget.Window;
            else if (sheet == Sheet.Closed && !mini && p.Y >= 295 && p.Y < 468)
                drag = (DragTarget)Column(p);
            else if (sheet == Sheet.Closed && p.Y >= 48 && p.Y < (mini ? 143 : 289))
                drag = DragTarget.Lane;
            else
                drag = DragTarget.Button;
            if (drag == DragTarget.Lane)
            {
                int lane = Lane(p.X);
                if (selected != lane)
                    rotated = -1000;
                selected = lane;
                startVolume = audio.Pattern.Volumes[lane];
                until = 0;
                InvalidateVisual();
            }
            else
                lastHit = -1;
            if (sheet == Sheet.Closed && p.Y > Bottom - 30 && p.X >= 160)
                Tap(clock.ElapsedMilliseconds);
        }

        void Move(Point p)
        {
            if (drag == DragTarget.None)
                return;
            if (!moved && (p - down).Length < 5)
                return;
            moved = true;
            if (drag == DragTarget.Lane)
            {
                lastHit = -1;
                audio.Pattern.Volumes[selected] = Clamp(startVolume + (int)Math.Round((down.Y - p.Y) * 100 / Travel), 0, 100);
                InvalidateVisual();
                return;
            }

            if (drag == DragTarget.Window)
            {
                win.Left += p.X - down.X;
                win.Top += p.Y - down.Y;
            }
            else if (drag < DragTarget.Window)
            {
                offset = p.Y - down.Y;
                int steps = (int)Math.Round(offset / 24);
                if (steps != 0)
                {
                    Step((int)drag, -steps);
                    down.Y += 24 * steps;
                    offset -= 24 * steps;
                }

                InvalidateVisual();
            }
        }

        void End(Point p)
        {
            DragTarget d = drag;
            drag = DragTarget.None;
            offset = 0;
            InvalidateVisual();
            if (d == DragTarget.Lane)
            {
                long now = clock.ElapsedMilliseconds;
                if (!moved && (p - down).Length < 10 && Lane(p.X) == selected)
                {
                    if (lastHit == selected && now - lastHitTime <= 450)
                    {
                        lastHit = -1;
                        Voice();
                    }
                    else
                    {
                        lastHit = selected;
                        lastHitTime = now;
                    }
                }
                else
                    lastHit = -1;
                return;
            }

            if (d == DragTarget.None || moved || (p - down).Length > 10)
                return;
            if (p.Y < 48)
            {
                if (p.X < 48)
                    sheet = sheet == Sheet.Presets ? Sheet.Closed : Sheet.Presets;
                else if (p.X < 100)
                    return;
                else if (p.X < 140)
                {
                    mini = !mini;
                    sheet = Sheet.Closed;
                }
                else if (p.X < 180)
                {
                    win.Topmost = !win.Topmost;
                    Notify(win.Topmost ? "已置顶" : "已取消置顶");
                }
                else if (p.X < 221)
                    sheet = sheet == Sheet.Settings ? Sheet.Closed : Sheet.Settings;
                else if (p.X < 267)
                {
                    win.WindowState = WindowState.Minimized;
                    return;
                }
                else
                {
                    win.Close();
                    return;
                }

                Resize();
            }
            else if (sheet != Sheet.Closed)
                SelectRow(p);
            else if (d < DragTarget.Window && p.Y >= 339 && p.Y <= 453)
                Step((int)d, Clamp((int)Math.Round((p.Y - 396) / 22), -2, 2));
            else if (p.Y > Bottom - 30 && p.X < 160)
                Toggle();
        }

        void KeyPress(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat && (e.Key == Key.Space || e.Key == Key.T || e.Key == Key.B))
                return;
            switch (e.Key)
            {
                case Key.Space:
                    Toggle();
                    break;
                case Key.S:
                    Voice();
                    break;
                case Key.B:
                    audio.Pattern.Bank = (audio.Pattern.Bank + 1) % banks.Length;
                    if (sheet == Sheet.Closed)
                        Notify(banks[audio.Pattern.Bank]);
                    else
                        InvalidateVisual();
                    break;
                case Key.T:
                    Tap(clock.ElapsedMilliseconds);
                    break;
                case Key.Up:
                    Step(1, 1);
                    break;
                case Key.Down:
                    Step(1, -1);
                    break;
                case Key.Left:
                    Step(0, -1);
                    break;
                case Key.Right:
                    Step(0, 1);
                    break;
                case Key.Escape:
                    sheet = Sheet.Closed;
                    Resize();
                    break;
                case Key.M:
                    mini = !mini;
                    sheet = Sheet.Closed;
                    Resize();
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }

        int touch = -1;
        void BindInput(Window w)
        {
            MouseLeftButtonDown += (s, e) =>
            {
                if (touch < 0)
                {
                    CaptureMouse();
                    Begin(e.GetPosition(this));
                }
            };
            MouseMove += (s, e) =>
            {
                if (IsMouseCaptured)
                    Move(e.GetPosition(this));
            };
            MouseLeftButtonUp += (s, e) =>
            {
                if (IsMouseCaptured)
                {
                    End(e.GetPosition(this));
                    ReleaseMouseCapture();
                }
            };
            LostMouseCapture += (s, e) =>
            {
                drag = DragTarget.None;
                InvalidateVisual();
            };
            TouchDown += (s, e) =>
            {
                e.Handled = true;
                if (touch < 0 && CaptureTouch(e.TouchDevice))
                {
                    touch = e.TouchDevice.Id;
                    Begin(e.GetTouchPoint(this).Position);
                }
            };
            TouchMove += (s, e) =>
            {
                e.Handled = true;
                if (e.TouchDevice.Id == touch)
                    Move(e.GetTouchPoint(this).Position);
            };
            TouchUp += (s, e) =>
            {
                e.Handled = true;
                if (e.TouchDevice.Id == touch)
                {
                    End(e.GetTouchPoint(this).Position);
                    ReleaseTouchCapture(e.TouchDevice);
                    touch = -1;
                }
            };
            LostTouchCapture += (s, e) =>
            {
                if (e.TouchDevice.Id == touch)
                {
                    touch = -1;
                    drag = DragTarget.None;
                    InvalidateVisual();
                }
            };
            MouseWheel += (s, e) =>
            {
                if (sheet == Sheet.Closed)
                    Step(e.GetPosition(this).Y < 295 ? 1 : Column(e.GetPosition(this)), Math.Sign(e.Delta));
            };
            w.KeyDown += KeyPress;
        }
    }
}
