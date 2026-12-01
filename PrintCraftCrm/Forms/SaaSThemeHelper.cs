using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PrintCraftCrm.UI
{
    public static class SaaSThemeHelper
    {
        public static readonly Color Sidebar = Color.FromArgb(15, 23, 42);
        public static readonly Color HeaderNavy = Color.FromArgb(30, 58, 138);
        public static readonly Color ActionOrange = Color.FromArgb(249, 115, 22);
        public static readonly Color Canvas = Color.FromArgb(248, 250, 252);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);

        public static void SetPlaceholder(TextBox textBox, string placeholder)
        {
            if (textBox == null) return;
            textBox.HandleCreated += delegate { SendMessage(textBox.Handle, 0x1501, new IntPtr(1), placeholder ?? string.Empty); };
            if (textBox.IsHandleCreated) SendMessage(textBox.Handle, 0x1501, new IntPtr(1), placeholder ?? string.Empty);
        }

        public static void DrawStatusPill(Graphics graphics, Rectangle bounds, string text, Font font, Color fill, Color fore)
        {
            if (graphics == null || bounds.Width < 1 || bounds.Height < 1) return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(bounds, Math.Min(bounds.Height / 2, 12)))
            using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
            TextRenderer.DrawText(graphics, text ?? string.Empty, font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public static void DrawRoundedCard(Graphics graphics, Rectangle bounds, int radius, Color fill, Color border)
        {
            if (graphics == null || bounds.Width < 1 || bounds.Height < 1) return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(bounds, Math.Min(Math.Max(0, radius), Math.Min(bounds.Width, bounds.Height) / 2)))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            var diameter = radius * 2;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
