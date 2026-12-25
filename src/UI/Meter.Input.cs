using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        Point down;
        double offset;
        IntPtr windowHandle;
        Point? pendingOrigin;

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        void QueueWindowMove(Point p)
        {
            // Resolve coordinates before the window moves. Keep the most recent
            // screen-pixel target for both touch and mouse, even at high DPI.
            Point target = PointToScreen(new Point(p.X - down.X, p.Y - down.Y));
            target = new Point(Math.Round(target.X), Math.Round(target.Y));
            if (target == PointToScreen(new Point()))
            {
                pendingOrigin = null;
                return;
            }
            pendingOrigin = target;
            Animate();
        }

        void FlushWindowMove()
        {
            if (!pendingOrigin.HasValue) return;
            Point target = pendingOrigin.Value;
            pendingOrigin = null;
            if (drag != DragTarget.Window || windowHandle == IntPtr.Zero) return;
            // A pure translation needs no WM_WINDOWPOSCHANGING negotiation.
            // This avoids stalling WPF's render thread on every pointer update.
            const uint noSize = 0x1, noZOrder = 0x4, noActivate = 0x10, noSendChanging = 0x400;
            SetWindowPos(windowHandle, IntPtr.Zero, (int)target.X, (int)target.Y,
                0, 0, noSize | noZOrder | noActivate | noSendChanging);
        }

        void SelectRow(Point p)
        {
            int row = Math.Max(0, (int)((p.Y - 49) / 48));
            if (sheet == Sheet.Settings)
            {
                int choice = Clamp((int)((p.X - 19) / ChoiceWidth), 0, 2);
                if (row == 0)
                {
                    audio.Pattern.Bank = choice;
                    until = 0;
                    InvalidateVisual();
                    return;
                }

                if (row == 1)
                {
                    appearance = (Appearance)choice;
                    ApplyAppearance(WindowsDark());
                    return;
                }

                if (row == 2)
                {
                    SetLanguage((LanguageMode)choice);
                    return;
                }

                if (row == 3 && p.X >= 17 && p.X <= 303)
                {
                    closeToTray = !closeToTray;
                    SyncTrayIcon();
                    InvalidateVisual();
                    return;
                }
            }
            else
            {
                SelectPreset(p);
                return;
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
            else if (sheet == Sheet.Presets && p.Y >= ListTop && p.Y < ListTop + ListHeight)
            {
                drag = DragTarget.PresetList;
                scrollStart = presetOffset;
            }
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
            if (sheet == Sheet.Presets) InvalidateVisual();
            if (sheet == Sheet.Closed && drag == DragTarget.Button && p.Y > Bottom - 30)
            {
                if (p.X < 160) Toggle();
                else Tap(clock.ElapsedMilliseconds);
            }
        }

        void Move(Point p)
        {
            if (drag == DragTarget.None)
                return;
            if (!moved && (p - down).Length < 5)
                return;
            moved = true;
            if (drag == DragTarget.PresetList)
            {
                ScrollPresets(scrollStart + down.Y - p.Y);
                return;
            }
            if (drag == DragTarget.Lane)
            {
                lastHit = -1;
                audio.Pattern.Volumes[selected] = Clamp(startVolume + (int)Math.Round((down.Y - p.Y) * 100 / Travel), 0, 100);
                InvalidateVisual();
                return;
            }

            if (drag == DragTarget.Window)
                QueueWindowMove(p);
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
            if (d == DragTarget.Window)
            {
                if (moved)
                {
                    QueueWindowMove(p);
                    FlushWindowMove();
                }
                drag = DragTarget.None;
                return;
            }
            drag = DragTarget.None;
            offset = 0;
            // Play and TAP have already handled the press.
            if (d == DragTarget.Button && sheet == Sheet.Closed && down.Y > Bottom - 30)
                return;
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
                {
                    ResetPresetPanel();
                    sheet = sheet == Sheet.Presets ? Sheet.Closed : Sheet.Presets;
                }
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
                    Notify(win.Topmost ? ui.Pinned : ui.Unpinned);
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
        }

        void KeyPress(object sender, KeyEventArgs e)
        {
            if (nameOverlay != null)
                return;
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
                    audio.Pattern.Bank = (audio.Pattern.Bank + 1) % ui.Sounds.Length;
                    if (sheet == Sheet.Closed)
                        Notify(ui.Sounds[audio.Pattern.Bank]);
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

        void CancelDrag()
        {
            if (drag == DragTarget.None) return;
            pendingOrigin = null;
            drag = DragTarget.None;
            InvalidateVisual();
        }

        int touch = -1;
        void BindInput(Window w)
        {
            Stylus.SetIsPressAndHoldEnabled(this, false);
            Stylus.SetIsFlicksEnabled(this, false);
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
            LostMouseCapture += (s, e) => CancelDrag();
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
                    CancelDrag();
                }
            };
            MouseWheel += (s, e) =>
            {
                if (sheet == Sheet.Closed)
                    Step(e.GetPosition(this).Y < 295 ? 1 : Column(e.GetPosition(this)), Math.Sign(e.Delta));
                else if (sheet == Sheet.Presets)
                    ScrollPresets(presetOffset - RowHeight * e.Delta / 120.0);
            };
            w.KeyDown += KeyPress;
        }
    }
}
