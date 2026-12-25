using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace BounceMeter
{
    internal sealed partial class Meter : FrameworkElement
    {
        readonly Player audio;
        readonly Window win;
        internal readonly System.Windows.Controls.Grid Host = new System.Windows.Controls.Grid();
        readonly Stopwatch clock = Stopwatch.StartNew();
        bool dark, mini, playing;
        enum Sheet
        {
            Closed,
            Settings,
            Presets
        }

        Sheet sheet;
        bool StageVisible { get { return sheet == Sheet.Closed || (!mini && sheet == Sheet.Settings); } }
        enum DragTarget { None = -1, Beats, Bpm, Tempo, Window, Lane, Button, PresetList }
        DragTarget drag = DragTarget.None;
        int HeightNow
        {
            get
            {
                if (!mini || sheet == Sheet.Presets) return 540;
                return sheet == Sheet.Settings ? 254 : 206;
            }
        }

        int Bottom
        {
            get
            {
                return HeightNow - 36;
            }
        }

        internal void Resize()
        {
            win.Height = HeightNow;
            if (win.Top + win.Height > SystemParameters.WorkArea.Bottom && win.Top < SystemParameters.WorkArea.Bottom && win.Top >= 0)
                win.Top = Math.Max(0, SystemParameters.WorkArea.Bottom - win.Height);
            InvalidateVisual();
        }

        internal Meter(Window w, Player player, bool test)
        {
            win = w;
            audio = player;
            Host.Children.Add(this);
            for (int i = 0; i < padOffsets.Length; i++)
                padOffsets[i] = new TranslateTransform();
            SetLanguage(LanguageMode.System);
            if (!test)
                LoadSettings(settingsFile);
            ApplyAppearance(WindowsDark());
            w.SourceInitialized += (s, e) =>
            {
                windowHandle = new WindowInteropHelper(w).Handle;
                var source = HwndSource.FromHwnd(windowHandle);
                source.AddHook(OnSettingsChanged);
                SyncTrayIcon();
            };
            BindInput(w);
            BindTray(test);
            w.Activated += (s, e) => FollowWindowsLanguage();
            w.StateChanged += (s, e) =>
            {
                if (w.WindowState != WindowState.Minimized)
                {
                    InvalidateVisual();
                    Animate();
                }
            };
            w.Closed += (s, e) =>
            {
                StopAnimation();
                audio.Stop();
                if (!test)
                    Save(settingsFile);
            };
        }
    }
}
