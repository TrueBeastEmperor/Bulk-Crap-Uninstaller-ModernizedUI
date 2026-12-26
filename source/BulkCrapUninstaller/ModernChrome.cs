using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Klocman.Forms;
using static BulkCrapUninstaller.UiTheme;

namespace BulkCrapUninstaller
{
    internal static class ModernChrome
    {
        internal static GraphicsPath Round(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d < 2) { path.AddRectangle(r); return path; }
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static void Pill(Graphics g, Rectangle rect, Color color, int radius)
        {
            using var brush = new SolidBrush(color);
            using var path = Round(rect, radius);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPath(brush, path);
        }

        internal static void Splash(PictureBox picture)
        {
            if (!Modern) return;
            picture.Image = null;
            picture.BackColor = Canvas;
            picture.Resize += (_, _) => picture.Invalidate();
            picture.Paint += (_, e) =>
            {
                var g = e.Graphics;
                float scale = Math.Min(g.DpiX / 96f, Math.Min(picture.Width / 510f, picture.Height / 380f));
                if (scale <= 0) return;
                g.TranslateTransform(picture.Width / 2f, picture.Height * .42f);
                g.ScaleTransform(scale, scale);
                using var halo = new GraphicsPath();
                halo.AddEllipse(-390,-280,780,560);
                using var glow = new PathGradientBrush(halo) { CenterColor = Color.FromArgb(42, Accent), SurroundColors = new[] { Color.Transparent } };
                g.FillPath(glow,halo);
                Pill(g, new Rectangle(-204,-94,408,188), Surface, 26);
                Pill(g, new Rectangle(-152,-40,69,69), Hover, 17);
                Pill(g, new Rectangle(-141,-29,69,69), Accent, 17);
                using var bold = new Font("Segoe UI", 30, FontStyle.Bold, GraphicsUnit.Pixel);
                using var small = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
                using var ink = new SolidBrush(Text);
                using var muted = new SolidBrush(Muted);
                using var inverse = new SolidBrush(ThemeOptions.Contrast(Accent,Color.White) >= 4.5 ? Color.White : Color.Black);
                g.DrawString("B", bold, inverse, -120, -16);
                g.DrawString("BCUninstaller", bold, ink, -50, -33);
                g.DrawString("Modern UI    /    " + Program.AssemblyVersion.ToString(3), small, muted, -46, 14);
            };
        }

        internal static void Loading(LoadingDialog dialog)
        {
            if (!Modern) return;
            var panel = (Panel)dialog.Controls["panel1"];
            panel.BorderStyle = BorderStyle.None;
            panel.BackColor = dialog.BackColor = Surface;
            panel.Padding = new Padding(dialog.LogicalToDeviceUnits(18));
            foreach (Control child in panel.Controls)
            {
                if (child is LoadingProgress bar)
                {
                    bar.Height = dialog.LogicalToDeviceUnits(16);
                    bar.SetPalette(Surface, Hover, Accent);
                }
                else child.ForeColor = child.Name == "label1" ? Text : Muted;
            }
            void Shape()
            {
                if (dialog.Width < 2 || dialog.Height < 2) return;
                using var path = Round(dialog.ClientRectangle, dialog.LogicalToDeviceUnits(15));
                dialog.Region = new Region(path);
            }
            dialog.Resize += (_, _) => Shape();
            Shape();
        }

        internal static void Bind(Control control)
        {
            if (control is GroupBox) control.Paint += Group;
            if (control is Button button && button.Image == null && button.BackgroundImage == null)
            {
                button.Paint += ButtonFace;
                button.MouseEnter += Repaint;
                button.MouseLeave += Repaint;
                button.GotFocus += Repaint;
                button.LostFocus += Repaint;
            }
            if (control is CheckBox or Label && control is not LinkLabel)
                control.Paint += DisabledCaption;
        }

        private static void Repaint(object sender, EventArgs e) => ((Control)sender).Invalidate();

        private static void Group(object sender, PaintEventArgs e)
        {
            if (!Modern) return;
            var c = (GroupBox)sender;
            if (c.Width < 4 || c.Height < 4) return;
            var g = e.Graphics;
            g.Clear(c.Parent?.BackColor ?? Canvas);
            var rect = new Rectangle(1,1,c.Width-3,c.Height-3);
            Pill(g, rect, Surface, c.LogicalToDeviceUnits(10));
            using var path = Round(rect, c.LogicalToDeviceUnits(10));
            using var line = new Pen(Edge);
            g.DrawPath(line,path);
            var title = new Rectangle(c.LogicalToDeviceUnits(9), 1, Math.Max(0,c.Width-18), c.Font.Height + 2);
            TextRenderer.DrawText(g, c.Text, c.Font, title, c.Enabled ? Accent : Muted,
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
        }

        private static void ButtonFace(object sender, PaintEventArgs e)
        {
            if (!Modern) return;
            var b = (Button)sender;
            if (b.Width < 5 || b.Height < 5 || b.Image != null || b.FindForm() is Forms.RatingPopup) return;
            var g = e.Graphics;
            bool hot = b.Enabled && b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            bool primary = b.Enabled && b == b.FindForm()?.AcceptButton && b.FindForm() is AppearanceEditor;
            bool swatch = b.Text.StartsWith("#", StringComparison.Ordinal) && b.Text.Length == 7;
            var fill = swatch ? b.BackColor : primary ? Accent : hot ? Hover : Surface;
            var ink = !b.Enabled ? Muted : swatch ? b.ForeColor : primary ?
                (ThemeOptions.Contrast(fill, Color.White) >= 4.5 ? Color.White : Color.Black) : Text;
            g.Clear(b.Parent?.BackColor ?? Canvas);
            var area = new Rectangle(2,2,b.Width-5,b.Height-5);
            int radius = b.LogicalToDeviceUnits(8);
            Pill(g, area, fill, radius);
            if (b.Focused || b.FlatAppearance.BorderSize > 0)
            {
                using var path = Round(area,radius);
                using var border = new Pen(b.Focused || hot ? Accent : Edge, b.Focused ? 2 : b.FlatAppearance.BorderSize);
                g.DrawPath(border, path);
            }
            TextRenderer.DrawText(g, b.Text, b.Font, area, ink, TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        private static void DisabledCaption(object sender, PaintEventArgs e)
        {
            var c = (Control)sender;
            if (!Modern || c.Enabled || c.Text.Length == 0 || c.Height > c.Font.Height * 2 || c.RightToLeft == RightToLeft.Yes) return;
            var bounds = c.ClientRectangle;
            if (c is CheckBox) { int pad = c.LogicalToDeviceUnits(17); bounds.X += pad; bounds.Width -= pad; }
            if (bounds.Width < 1) return;
            using var bg = new SolidBrush(c.BackColor);
            e.Graphics.FillRectangle(bg,bounds);
            TextRenderer.DrawText(e.Graphics, c.Text, c.Font, bounds, Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
