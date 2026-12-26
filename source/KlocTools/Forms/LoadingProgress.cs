using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Klocman.Forms
{
    // Keep the normal ProgressBar API for LoadingDialogInterface.
    public sealed class LoadingProgress : ProgressBar
    {
        private Timer _animation;

        public void SetPalette(Color background, Color track, Color accent)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = background;
            ForeColor = accent;
            _track = track;
            _animation = new Timer { Interval = 40 };
            _animation.Tick += (_, _) => Invalidate();
            _animation.Start();
        }

        private Color _track;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_animation == null) { base.OnPaint(e); return; }
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Math.Max(4, LogicalToDeviceUnits(6));
            int y = Height / 2;
            if (Width <= h) return;
            using var pen = new Pen(_track, h) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, h / 2, y, Width - h / 2, y);
            pen.Color = ForeColor;
            if (Style == ProgressBarStyle.Marquee)
            {
                var x = (int)((1 + Math.Sin(Environment.TickCount64 / 385d)) * (Width - h) * .34);
                g.DrawLine(pen, h / 2 + x, y, h / 2 + x + (Width - h) * .32f, y);
            }
            else if (Value > Minimum)
                g.DrawLine(pen, h / 2, y, h / 2 + (Width - h) * (Value - Minimum) / (float)(Maximum - Minimum), y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animation?.Dispose();
            base.Dispose(disposing);
        }
    }
}
