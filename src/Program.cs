using System;
using System.Windows;
using System.Windows.Media;

namespace BounceMeter
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool test = args.Length > 0 && args[0] == "--test";
            // Open the device in parallel with WPF loading the window and fonts.
            using (var audio = new Player { SilentTest = test })
            {
                audio.Prepare();
                Run(audio, test);
            }
        }

        static void Run(Player audio, bool test)
        {
            var app = new Application();
            var w = new Window
            {
                Title = "BounceMeter",
                Width = 320,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                Topmost = true,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            var meter = new Meter(w, audio, test);
            w.Content = meter.Host;
            meter.Resize();
            if (test)
            {
                try
                {
                    meter.Test();
                }
                catch (Exception error)
                {
                    System.IO.File.WriteAllText("test.log", error.ToString());
                    Environment.ExitCode = 1;
                }
                return;
            }

            app.Run(w);
        }
    }
}
