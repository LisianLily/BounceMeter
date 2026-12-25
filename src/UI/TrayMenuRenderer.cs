using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BounceMeter
{
    internal sealed class TrayMenuRenderer : ToolStripRenderer
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        internal static void UseSmallCorners(IntPtr handle)
        {
            // Let the Windows 11 compositor clip the popup and its shadow together.
            const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
            int roundSmall = 3; // DWMWCP_ROUNDSMALL
            DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref roundSmall, sizeof(int));
        }

        readonly bool dark;
        readonly Color background, foreground, highlight, line;

        TrayMenuRenderer(bool dark)
        {
            this.dark = dark;
            background = dark ? Color.FromArgb(36, 36, 36) : Color.FromArgb(250, 250, 250);
            foreground = dark ? Color.FromArgb(245, 245, 245) : Color.FromArgb(30, 30, 30);
            highlight = dark ? Color.FromArgb(60, 60, 60) : Color.FromArgb(230, 230, 230);
            line = dark ? Color.FromArgb(72, 72, 72) : Color.FromArgb(214, 214, 214);
        }

        internal static void Apply(ContextMenuStrip menu, bool dark)
        {
            if (SystemInformation.HighContrast)
            {
                menu.RenderMode = ToolStripRenderMode.System;
                menu.BackColor = SystemColors.Menu;
                menu.ForeColor = SystemColors.MenuText;
            }
            else
            {
                var current = menu.Renderer as TrayMenuRenderer;
                if (current != null && current.dark == dark) return;
                var renderer = new TrayMenuRenderer(dark);
                menu.BackColor = renderer.background;
                menu.ForeColor = renderer.foreground;
                menu.Renderer = renderer;
            }
            menu.Invalidate(true);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(line))
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2, inset = e.Item.Font.Height / 2;
            using (var pen = new Pen(line))
                e.Graphics.DrawLine(pen, inset, y, e.Item.Width - inset, y);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed) return;
            int pad = Math.Max(1, e.Item.Font.Height / 8);
            var rect = new Rectangle(2 * pad, pad, e.Item.Width - 4 * pad, e.Item.Height - 2 * pad);
            int d = Math.Min(rect.Height, 3 * pad);
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(highlight))
            {
                path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                var previous = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);
                e.Graphics.SmoothingMode = previous;
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            int inset = (int)Math.Round(e.TextFont.Height * 0.72);
            e.TextRectangle = new Rectangle(inset, 0, e.Item.Width - 2 * inset, e.Item.Height);
            e.TextFormat = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            e.TextColor = foreground;
            base.OnRenderItemText(e);
        }
    }
}
