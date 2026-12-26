using System.Drawing;
using System.Windows.Forms;
using Klocman.Forms.Tools;

namespace BulkCrapUninstaller
{
    internal sealed class ThemeRenderer : ToolStripProfessionalRenderer
    {
        public ThemeRenderer() : base(new Palette()) => RoundedEdges = false;

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (!UiTheme.Dark || e.ToolStrip is ToolStripDropDown || e.Item is not ToolStripButton || e.Image == null)
            {
                base.OnRenderItemImage(e);
                return;
            }

            // Recolor the monochrome command glyphs without changing shared image resources.
            var ink = e.Item.Enabled ? UiTheme.Text : UiTheme.Muted;
            using var attributes = new System.Drawing.Imaging.ImageAttributes();
            attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix
            {
                Matrix00 = 0, Matrix11 = 0, Matrix22 = 0,
                Matrix40 = ink.R / 255f, Matrix41 = ink.G / 255f, Matrix42 = ink.B / 255f
            });
            e.Graphics.DrawImage(e.Image, e.ImageRectangle, 0, 0, e.Image.Width, e.Image.Height,
                GraphicsUnit.Pixel, attributes);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled)
            {
                TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, UiTheme.Muted, e.TextFormat);
                return;
            }
            e.TextColor = UiTheme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Pressed || e.Item.Selected || e.Item is ToolStripButton { Checked: true })
                ModernChrome.Pill(e.Graphics, new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2), UiTheme.Hover, 7);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
                ModernChrome.Pill(e.Graphics, new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2), UiTheme.Hover, 6);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = UiTheme.Text;
            base.OnRenderArrow(e);
        }

        private sealed class Palette : SingleColorTable
        {
            public Palette() : base(UiTheme.Surface) { }
            public override Color ToolStripDropDownBackground => UiTheme.Surface;
            public override Color ToolStripBorder => UiTheme.Edge;
            public override Color MenuBorder => UiTheme.Edge;
            public override Color MenuItemBorder => UiTheme.Hover;
            public override Color MenuItemSelected => UiTheme.Hover;
            public override Color MenuItemSelectedGradientBegin => UiTheme.Hover;
            public override Color MenuItemSelectedGradientEnd => UiTheme.Hover;
            public override Color MenuItemPressedGradientBegin => UiTheme.Hover;
            public override Color MenuItemPressedGradientMiddle => UiTheme.Hover;
            public override Color MenuItemPressedGradientEnd => UiTheme.Hover;
            public override Color ImageMarginGradientBegin => UiTheme.Surface;
            public override Color ImageMarginGradientMiddle => UiTheme.Surface;
            public override Color ImageMarginGradientEnd => UiTheme.Surface;
            public override Color SeparatorDark => UiTheme.Edge;
            public override Color SeparatorLight => UiTheme.Surface;
            public override Color ButtonSelectedBorder => UiTheme.Edge;
            public override Color ButtonSelectedGradientBegin => UiTheme.Hover;
            public override Color ButtonSelectedGradientMiddle => UiTheme.Hover;
            public override Color ButtonSelectedGradientEnd => UiTheme.Hover;
            public override Color ButtonPressedGradientBegin => UiTheme.Hover;
            public override Color ButtonPressedGradientMiddle => UiTheme.Hover;
            public override Color ButtonPressedGradientEnd => UiTheme.Hover;
            public override Color ButtonCheckedGradientBegin => UiTheme.Hover;
            public override Color ButtonCheckedGradientMiddle => UiTheme.Hover;
            public override Color ButtonCheckedGradientEnd => UiTheme.Hover;
            public override Color CheckBackground => UiTheme.Hover;
            public override Color CheckSelectedBackground => UiTheme.Hover;
        }
    }
}
