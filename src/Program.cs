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
            var meter = new Meter(w, test);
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
