using System;
using System.IO;
using System.Windows.Media;
using Microsoft.Win32;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        enum Appearance
        {
            System,
            Light,
            Dark
        }

        Appearance appearance;
        static bool WindowsDark(bool system = false)
        {
            const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            try
            {
                if (system)
                {
                    var light = Registry.GetValue(key, "SystemUsesLightTheme", null) as int?;
                    if (light.HasValue) return light.Value == 0;
                }
                return Registry.GetValue(key, "AppsUseLightTheme", 1) as int? == 0;
            }
            catch (System.Security.SecurityException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }

            return false;
        }

        void ApplyAppearance(bool systemDark)
        {
            dark = appearance == Appearance.System ? systemDark : appearance == Appearance.Dark;
            Theme();
            InvalidateVisual();
        }

        IntPtr OnSettingsChanged(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // WM_SETTINGCHANGE and WM_THEMECHANGED are broadcast to top-level windows.
            if (msg == 0x001A)
                FollowWindowsLanguage();
            if (msg == 0x001A || msg == 0x031A)
            {
                if (tray != null && tray.ContextMenuStrip.Visible)
                    TrayMenuRenderer.Apply(tray.ContextMenuStrip, WindowsDark(system: true));
                if (appearance == Appearance.System)
                {
                    bool next = WindowsDark();
                    if (dark != next)
                        ApplyAppearance(next);
                }
            }

            return IntPtr.Zero;
        }

        Brush bg, ink, muted, plate, band, edge, active, ball;
        static Brush ColorOf(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
            b.Freeze();
            return b;
        }

        void Theme()
        {
            bg = ColorOf(dark ? "0C0C0C" : "FFFFFF");
            ink = ColorOf(dark ? "E5E5E7" : "1D1D20");
            muted = ColorOf(dark ? "999999" : "606166");
            plate = ColorOf(dark ? "191919" : "F1F1F3");
            band = ColorOf(dark ? "1F1F21" : "E7E7EA");
            edge = ColorOf(dark ? "333333" : "E4E4E7");
            active = ColorOf(dark ? "FF9626" : "007D70");
            // The ball fades independently of the other accent-colored controls.
            ball = (dark ? active : ColorOf("434343")).Clone();
            presetTint = ColorOf(dark ? "302215" : "E4F6F2");
            presetBar = ColorOf(dark ? "B47735" : "64757E");
            presetDanger = ColorOf(dark ? "FF918B" : "C23836");
            presetFaint = ColorOf(dark ? "53565B" : "C2C9CD");
            labels.Clear();
        }
    }
}
