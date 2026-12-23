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
        static readonly string[] appearances =
        {
            "跟随系统",
            "浅色",
            "深色"
        };
        static bool WindowsDark()
        {
            try
            {
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) as int? == 0;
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
            if (appearance == Appearance.System && (msg == 0x001A || msg == 0x031A))
            {
                bool next = WindowsDark();
                if (dark != next)
                    ApplyAppearance(next);
            }

            return IntPtr.Zero;
        }

        Brush bg, ink, muted, plate, band, edge, active;
        static Brush ColorOf(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
            b.Freeze();
            return b;
        }

        void Theme()
        {
            bg = ColorOf(dark ? "191A1D" : "FFFFFF");
            ink = ColorOf(dark ? "F6F6F7" : "1D1D20");
            muted = ColorOf(dark ? "C1C3C8" : "606166");
            plate = ColorOf(dark ? "292B30" : "F1F1F3");
            band = ColorOf(dark ? "404247" : "E7E7EA");
            edge = ColorOf(dark ? "383A40" : "E4E4E7");
            active = ColorOf(dark ? "63DECA" : "007D70");
            labels.Clear();
        }
    }
}
