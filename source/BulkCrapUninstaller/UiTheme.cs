using BulkCrapUninstaller.Functions.ApplicationList;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UninstallTools;
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Properties;
using Klocman.Extensions;
using Microsoft.Win32;

namespace BulkCrapUninstaller
{

    internal static class UiTheme
    {
        internal static bool Modern { get; private set; }
        internal static bool Dark { get; private set; }
        internal static bool WindowsDark { get; private set; } = WindowsUsesDarkApps();
        internal static Color Surface => Modern ? Options[Tone.Surface] : SystemColors.Window;
        internal static Color Text => Modern ? Options[Tone.Text] : SystemColors.WindowText;
        internal static Color Hover => Modern ? Options[Tone.Hover] : SystemColors.ControlLight;
        internal static Color Edge => Modern ? Options[Tone.Border] : SystemColors.ControlDark;
        internal static Color Canvas => Modern ? Options[Tone.Canvas] : SystemColors.Control;
        internal static Color Accent => Modern ? Options[Tone.Accent] : SystemColors.HotTrack;
        internal static Color Muted => ThemeOptions.Rgb(ThemeOptions.Blend(Text, Canvas, 23));
        internal static ApplicationListColors Categories { get; private set; }
        private static ThemeOptions Options;
        private static Font InterfaceFont, MenuFont, ListFont, HeaderFont;
        internal static ThemeRenderer Renderer { get; private set; }
        private static readonly ConditionalWeakTable<Control, object> Styled = new();

        static UiTheme() => Reload();

        internal static void Reload()
        {
            WindowsDark = WindowsUsesDarkApps();
            var mode = Settings.Default.AppearanceMode;
            var preset = ThemeCatalog.Resolve(mode, WindowsDark);
            Modern = !SystemInformation.HighContrast && mode != "Classic";
            Dark = Modern && preset.Dark;
            Options = Modern ? Profiles().GetValueOrDefault(preset.Name) ?? preset.Defaults() : ThemeCatalog.Originals[0].Defaults();
            Categories = Options.Categories();
            InterfaceFont = Modern ? ReadFont(Options.Fonts[0], preset.Typeface) : ReadFont(Settings.Default.InterfaceFont);
            MenuFont = Modern ? ReadFont(Options.Fonts[1]) ?? InterfaceFont : InterfaceFont;
            ListFont = ReadFont(Options.Fonts[2]) ?? InterfaceFont;
            HeaderFont = ReadFont(Options.Fonts[3]) ?? ListFont;
            Renderer = new ThemeRenderer();
        }

        internal static Dictionary<string, ThemeOptions> Profiles()
        {
            var profiles = ThemeCatalog.Load(Settings.Default.ThemeProfiles);
            if (string.IsNullOrEmpty(Settings.Default.ThemeProfiles) && !string.IsNullOrEmpty(Settings.Default.InterfaceFont))
            {
                var old = ThemeCatalog.Resolve(Settings.Default.AppearanceMode, WindowsDark);
                var options = old.Defaults();
                options.Fonts[0] = Settings.Default.InterfaceFont;
                profiles[old.Name] = options;
            }
            return profiles;
        }

        private static bool WindowsUsesDarkApps()
        {
            try
            {
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1) is 0;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
            {
                return false;
            }
        }

        internal static Font ReadFont(string value, string fallback = null)
        {
            if (!string.IsNullOrEmpty(value))
            {
                try
                {
                    if (new FontConverter().ConvertFromInvariantString(value) is Font font)
                    {
                        if (font.SizeInPoints is >= 8 and <= 16) return font;
                        font.Dispose();
                    }
                }
                catch (Exception ex) when (ex is ArgumentException or FormatException or NotSupportedException or OverflowException)
                {
                    // A portable installation may have moved to another computer.
                }
            }
            return fallback == null ? null : new Font(fallback, 10f);
        }

        internal static void AddMenu(Form owner, ToolStripMenuItem view, ToolStripMenuItem legacy)
        {
            legacy.Available = !Modern;
            var menu = new ToolStripMenuItem("&Appearance…");
            view.DropDownItems.Insert(view.DropDownItems.IndexOf(legacy), menu);
            menu.Click += (_, _) =>
            {
                using var editor = new AppearanceEditor();
                if (editor.ShowDialog(owner) != DialogResult.OK) return;
                ApplyCurrent(owner);
            };
        }

        internal static void ApplyCurrent(Form owner)
        {
            Reload();
            ToolStripManager.Renderer = Modern ? Renderer : new ToolStripProfessionalRenderer(new Klocman.Forms.Tools.StandardSystemColorTable());
            if (owner is Forms.MainWindow main) main.RefreshAppearance();
            else Apply(owner);
        }

        internal static void Attach(Form form, bool useThemeFont = true)
        {
            if (useThemeFont && InterfaceFont != null)
            {
                form.Font = InterfaceFont;
                foreach (var strip in form.GetComponents().OfType<ToolStrip>())
                    strip.Font = MenuFont ?? Control.DefaultFont;
            }
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                form.HandleCreated += (_, _) => SetTitleBar(form);
                if (form.IsHandleCreated) SetTitleBar(form);
            }
            form.Load += (_, _) => { if (Modern) Apply(form, useThemeFont); };
        }

        internal static void Apply(Form form, bool useThemeFont = true)
        {
            if (form.IsDisposed) return;
            form.SuspendLayout();
            try
            {
                if (useThemeFont) form.Font = InterfaceFont ?? Control.DefaultFont;
                if (form.IsHandleCreated && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
                    SetTitleBar(form);
                Style(form);
                foreach (var menu in form.GetComponents().OfType<ContextMenuStrip>())
                    Style(menu);
            }
            finally { form.ResumeLayout(true); }
            form.Invalidate(true);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private static void SetTitleBar(Form form)
        {
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            {
                int corners = Modern ? 2 : 0;
                DwmSetWindowAttribute(form.Handle, 33, ref corners, sizeof(int));
            }
            int dark = Dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985) ? 20 : 19,
                ref dark, sizeof(int));
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SetWindowTheme(IntPtr window, string app, string classes);

        private static void Style(Control control)
        {
            // Preserve the transparent legend frame, category swatches and rating buttons.
            if (control is Form form && form.TransparencyKey != Color.Empty && form.BackColor == form.TransparencyKey)
            {
                foreach (Control child in control.Controls) Style(child);
                return;
            }
            if (control is Button && control.FindForm() is Forms.RatingPopup)
                return;

            bool first = !Styled.TryGetValue(control, out _);
            if (first)
            {
                Styled.Add(control, new object());
                ModernChrome.Bind(control);
            }
            if (control.ForeColor != Color.OrangeRed && control.ForeColor != Color.LightSalmon)
                control.ForeColor = Text;
            switch (control)
            {
                case ToolStrip strip:
                    if (Modern) strip.Renderer = Renderer;
                    else strip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
                    strip.Font = MenuFont ?? Control.DefaultFont;
                    if (strip is not (ToolStripDropDown or StatusStrip))
                        strip.Padding = new Padding(strip.LogicalToDeviceUnits(Options.ToolPadding));
                    strip.BackColor = Surface;
                    strip.GripStyle = ToolStripGripStyle.Hidden;
                    if (strip is not (MenuStrip or StatusStrip or ToolStripDropDown))
                    {
                        strip.ImageScalingSize = new Size(strip.LogicalToDeviceUnits(18), strip.LogicalToDeviceUnits(18));
                        foreach (ToolStripItem item in strip.Items)
                            if (item is ToolStripButton) item.Padding = new Padding(strip.LogicalToDeviceUnits(4), 3, strip.LogicalToDeviceUnits(4), 3);
                    }
                    break;
                case ObjectListView list:
                    list.Font = ListFont ?? Control.DefaultFont;
                    list.BackColor = Surface;
                    list.GridLines = !Modern || Options.GridLines;
                    if (list.FindForm() is Forms.MainWindow window && list == window.uninstallerObjectListView)
                    {
                        list.RowAccent = Modern ? Accent : Color.Empty;
                        list.RowSeparator = Modern && Options.Separators && !Options.GridLines
                            ? Color.FromArgb(130, Edge) : Color.Empty;
                        list.CellPadding = Modern ? new Rectangle(list.LogicalToDeviceUnits(7), 0, list.LogicalToDeviceUnits(4), 0) : null;
                    }
                    list.UseAlternatingBackColors = Options.Stripes;
                    list.AlternateRowBackColor = ThemeOptions.Rgb(ThemeOptions.Blend(Surface, Hover, 45));
                    list.BorderStyle = BorderStyle.None;
                    list.HeaderUsesThemes = !Modern;
                    var header = new HeaderFormatStyle();
                    header.SetFont(HeaderFont);
                    list.HeaderMinimumHeight = (HeaderFont ?? list.Font).Height + list.LogicalToDeviceUnits(Options.HeaderPadding);
                    header.SetBackColor(Canvas);
                    header.SetForeColor(Text);
                    header.Hot.BackColor = Hover;
                    header.Pressed.BackColor = Hover;
                    list.HeaderFormatStyle = header;
                    list.SelectedBackColor = Modern ? Options[Tone.Selection] : SystemColors.Highlight;
                    list.SelectedForeColor = Modern ? Options.SelectionText : SystemColors.HighlightText;
                    list.UnfocusedSelectedBackColor = Hover;
                    list.UnfocusedSelectedForeColor = Text;
                    list.RowHeight = Modern ? Math.Clamp(list.Font.Height + list.LogicalToDeviceUnits(Options.RowPadding), 16, 255) : -1;
                    if (list.HyperlinkStyle != null)
                    {
                        list.HyperlinkStyle.Normal.ForeColor = Accent;
                        list.HyperlinkStyle.Visited.ForeColor = Accent;
                        list.HyperlinkStyle.Over.ForeColor = Accent;
                    }
                    // Leftover rows exist before Load. ObjectListView caches colors on every subitem.
                    if (!list.VirtualMode)
                    {
                        foreach (OLVListItem row in list.Items)
                        {
                            var color = row.RowObject is ApplicationUninstallerEntry entry
                                ? ApplicationListConstants.GetApplicationBackColor(entry) : Color.Empty;
                            if (color.IsEmpty) color = Options.Stripes && row.Index % 2 == 1 ? list.AlternateRowBackColor : Surface;
                            row.BackColor = color;
                            row.ForeColor = Text;
                            row.Font = list.Font;
                            foreach (ListViewItem.ListViewSubItem cell in row.SubItems)
                            {
                                cell.BackColor = color;
                                cell.ForeColor = cell is OLVListSubItem sub && !string.IsNullOrEmpty(sub.Url) ? Accent : Text;
                                cell.Font = list.Font;
                            }
                        }
                    }
                    break;
                case Button button:
                    button.FlatStyle = Modern ? FlatStyle.Flat : FlatStyle.Standard;
                    button.BackColor = Surface;
                    button.FlatAppearance.BorderSize = Options.ButtonBorder;
                    button.FlatAppearance.BorderColor = Edge;
                    button.FlatAppearance.MouseOverBackColor = Hover;
                    break;
                case LinkLabel link:
                    link.LinkColor = link.VisitedLinkColor = link.ActiveLinkColor = Accent;
                    break;
                case PropertyGrid grid:
                    grid.ViewBackColor = grid.HelpBackColor = grid.CommandsBackColor = Surface;
                    grid.ViewForeColor = grid.HelpForeColor = grid.CommandsForeColor = Text;
                    grid.CategoryForeColor = Text;
                    grid.LineColor = Canvas;
                    return;
                case ComboBox combo:
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Surface;
                    if (first && combo.DropDownStyle == ComboBoxStyle.DropDownList && combo.DrawMode == DrawMode.Normal)
                    {
                        combo.DrawMode = DrawMode.OwnerDrawFixed;
                        combo.DrawItem += (_, e) =>
                        {
                            if (e.Index < 0 || e.Index >= combo.Items.Count) return;
                            bool selected = (e.State & (DrawItemState.Selected | DrawItemState.ComboBoxEdit)) == DrawItemState.Selected;
                            using var brush = new SolidBrush(selected ? Hover : Surface);
                            e.Graphics.FillRectangle(brush, e.Bounds);
                            TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), e.Font, e.Bounds,
                                combo.Enabled ? Text : Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                            e.DrawFocusRectangle();
                        };
                    }
                    break;
                case TextBoxBase or ListControl or ListView or TreeView or UpDownBase:
                    control.BackColor = Surface;
                    break;
                case GroupBox group:
                    group.FlatStyle = Modern ? FlatStyle.Flat : FlatStyle.Standard;
                    group.BackColor = Modern ? Surface : Canvas;
                    break;
                case TabControl tabs when tabs.GetType() == typeof(TabControl):
                    tabs.DrawMode = Modern ? TabDrawMode.OwnerDrawFixed : TabDrawMode.Normal;
                    if (first) tabs.DrawItem += DrawTab;
                    break;
                case TabPage page:
                    page.UseVisualStyleBackColor = false;
                    page.BackColor = Canvas;
                    break;
                case Form or UserControl or SplitterPanel:
                    control.BackColor = Canvas;
                    break;
                default:
                    if (control is Label && control.Parent is FlowLayoutPanel && control.FindForm() is Forms.ListLegendWindow)
                        control.BackColor = Color.Transparent;
                    else if (control is Panel or Label or CheckBox or RadioButton)
                        control.BackColor = control.Parent?.BackColor ?? Canvas;
                    else if (control.BackColor.IsSystemColor) control.BackColor = Canvas;
                    break;
            }
            // The native list draws group headings and scroll bars separately from its rows.
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) &&
                control is ListView or TreeView or TextBoxBase or ListBox)
            {
                if (first) control.HandleCreated += (_, _) => SetWindowTheme(control.Handle, Dark ? "DarkMode_Explorer" : null, null);
                if (control.IsHandleCreated) SetWindowTheme(control.Handle, Dark ? "DarkMode_Explorer" : null, null);
            }

            foreach (Control child in control.Controls) Style(child);
            if (control is Controls.ListLegend legend) legend.UpdateColors();
        }

        private static void DrawTab(object sender, DrawItemEventArgs e)
        {
            var tabs = (TabControl)sender;
            if (e.Index < 0 || e.Index >= tabs.TabCount) return;
            bool selected = tabs.SelectedIndex == e.Index;
            using var brush = new SolidBrush(selected ? Hover : Surface);
            e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds,
                Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.DrawFocusRectangle();
        }
    }
}
