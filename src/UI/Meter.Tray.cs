using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using Forms = System.Windows.Forms;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        bool closeToTray, exiting;
        Forms.NotifyIcon tray;
        bool TrayVisible { get { return tray != null && tray.Visible; } }

        void SyncTrayIcon()
        {
            // Settings load before the window has a handle. Offscreen self-tests
            // never create a window and should not add an icon to the desktop.
            if (windowHandle == IntPtr.Zero) return;
            if (!closeToTray)
            {
                if (tray != null) tray.Visible = false;
                return;
            }
            if (!TrayVisible && !ShowTrayIcon())
            {
                closeToTray = false;
                Notify(ui.TrayUnavailable);
            }
        }

        void UpdateTrayTempo()
        {
            if (tray != null)
                tray.Text = "BounceMeter · " + audio.Pattern.Bpm + " BPM";
        }

        void BindTray(bool test)
        {
            Application.Current.SessionEnding += OnSessionEnding;
            win.Closing += (s, e) =>
            {
                // Intercept both the custom close button and Alt+F4. Never
                // interfere with sign-out, system shutdown or explicit Exit.
                if (!closeToTray || exiting || !win.IsVisible || e.Cancel) return;
                e.Cancel = true;
                SyncTrayIcon();
                if (!TrayVisible) return;

                CancelDrag();
                StopAnimation();
                win.Hide();
                if (!test) Save(settingsFile);
            };
            win.Closed += (s, e) =>
            {
                Application.Current.SessionEnding -= OnSessionEnding;
                if (tray == null) return;
                tray.Visible = false;
                tray.ContextMenuStrip.Dispose();
                tray.Icon.Dispose();
                tray.Dispose();
                tray = null;
            };
        }

        void OnSessionEnding(object sender, SessionEndingCancelEventArgs e)
        {
            exiting = true;
        }

        bool ShowTrayIcon()
        {
            try
            {
                if (tray == null)
                {
                    var icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                    if (icon == null) return false;
                    tray = new Forms.NotifyIcon { Icon = icon, ContextMenuStrip = CreateTrayMenu() };
                    tray.MouseClick += (s, e) =>
                    {
                        if (e.Button == Forms.MouseButtons.Left) RestoreWindow();
                    };
                }
                UpdateTrayTempo();
                tray.Visible = true;
                return true;
            }
            catch (Win32Exception) { return false; }
            catch (ArgumentException) { return false; }
        }

        Forms.ContextMenuStrip CreateTrayMenu()
        {
            var menu = new Forms.ContextMenuStrip { ShowImageMargin = false };
            menu.HandleCreated += (s, e) => TrayMenuRenderer.UseSmallCorners(menu.Handle);
            var open = menu.Items.Add(ui.ShowWindow, null, (s, e) => RestoreWindow());
            var play = menu.Items.Add(ui.Start, null, (s, e) => Toggle());
            menu.Items.Add(new Forms.ToolStripSeparator());
            var exit = menu.Items.Add(ui.Exit, null, (s, e) =>
            {
                exiting = true;
                win.Close();
            });
            int pad = (int)Math.Round(menu.Font.Height * 0.36);
            foreach (var item in new[] { open, play, exit })
                item.Padding = new Forms.Padding(0, pad, 0, pad);
            menu.Opening += (s, e) =>
            {
                open.Text = ui.ShowWindow;
                play.Text = playing ? ui.Stop : ui.Start;
                exit.Text = ui.Exit;
                // The tray belongs to the Windows shell, even when the app
                // itself is pinned to a different appearance.
                TrayMenuRenderer.Apply(menu, WindowsDark(system: true));
            };
            return menu;
        }

        void RestoreWindow()
        {
            if (!TrayVisible || exiting) return;
            if (win.WindowState == WindowState.Minimized)
                win.WindowState = WindowState.Normal;
            if (!win.IsVisible) win.Show();
            win.Activate();
            InvalidateVisual();
            if (NeedsAnimation) Animate();
        }
    }
}
