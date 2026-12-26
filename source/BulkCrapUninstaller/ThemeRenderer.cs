using System.Drawing;
using System.Windows.Forms;
using Klocman.Forms.Tools;

namespace BulkCrapUninstaller
{
    internal sealed class ThemeRenderer : ToolStripProfessionalRenderer
    {
        public ThemeRenderer() : base(new Palette()) => RoundedEdges = false;

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? UiTheme.Text : UiTheme.Dark ? Color.LightSteelBlue : Color.DimGray;
            base.OnRenderItemText(e);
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
