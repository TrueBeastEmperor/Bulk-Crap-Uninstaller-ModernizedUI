using System.Collections.Generic;
using BulkCrapUninstaller.Functions.ApplicationList;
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
    // Keep a single palette for the session, including dialogs opened after a preference change.
    internal static class UiTheme
    {
        private static readonly string Mode = Settings.Default.AppearanceMode;
        internal static readonly bool Modern = !SystemInformation.HighContrast && Mode != "Classic";
        internal static readonly bool WindowsDark = WindowsUsesDarkApps();
        private static readonly ThemePreset Preset = ThemeCatalog.Resolve(Mode, WindowsDark);
        internal static readonly bool Dark = Modern && Preset.Dark;
        private static readonly ThemeOptions Options = Profiles().GetValueOrDefault(Preset.Name) ?? Preset.Defaults();
        internal static readonly Color Surface = Options[Tone.Surface];
        internal static readonly Color Text = Options[Tone.Text];
        internal static readonly Color Hover = Options[Tone.Hover];
        internal static readonly Color Edge = Options[Tone.Border];
        internal static readonly Color Canvas = Options[Tone.Canvas];
        private static readonly Color Accent = Options[Tone.Accent];
        internal static readonly ApplicationListColors Categories = Options.Categories();
        private static readonly Font InterfaceFont = Modern ? ReadFont(Options.Fonts[0], Preset.Typeface) : ReadFont(Settings.Default.InterfaceFont);
        private static readonly Font MenuFont = Modern ? ReadFont(Options.Fonts[1]) ?? InterfaceFont : InterfaceFont;
        private static readonly Font ListFont = ReadFont(Options.Fonts[2]) ?? InterfaceFont;
        private static readonly Font HeaderFont = ReadFont(Options.Fonts[3]) ?? ListFont;
        internal static readonly ThemeRenderer Renderer = new();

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
                editor.ShowDialog(owner);
            };
        }

        internal static void Attach(Form form, bool useThemeFont = true)
        {
            if (useThemeFont && InterfaceFont != null)
            {
                form.Font = InterfaceFont;
                foreach (var strip in form.GetComponents().OfType<ToolStrip>())
                    strip.Font = MenuFont;
            }
            if (!Modern) return;
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                form.HandleCreated += (_, _) => SetTitleBar(form);
                if (form.IsHandleCreated) SetTitleBar(form);
            }
            form.Load += (_, _) =>
            {
                Style(form);
                foreach (var menu in form.GetComponents().OfType<ContextMenuStrip>())
                    Style(menu);
            };
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private static void SetTitleBar(Form form)
        {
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

            if (control.ForeColor != Color.OrangeRed && control.ForeColor != Color.LightSalmon)
                control.ForeColor = Text;
            switch (control)
            {
                case ToolStrip strip:
                    strip.Renderer = Renderer;
                    strip.Font = MenuFont;
                    if (strip is not (ToolStripDropDown or StatusStrip))
                        strip.Padding = new Padding(strip.LogicalToDeviceUnits(Options.ToolPadding));
                    strip.BackColor = Surface;
                    strip.GripStyle = ToolStripGripStyle.Hidden;
                    break;
                case ObjectListView list:
                    list.Font = ListFont;
                    list.BackColor = Surface;
                    list.GridLines = Options.GridLines;
                    list.UseAlternatingBackColors = Options.Stripes;
                    list.AlternateRowBackColor = ThemeOptions.Rgb(ThemeOptions.Blend(Surface, Hover, 45));
                    list.BorderStyle = BorderStyle.None;
                    list.HeaderUsesThemes = false;
                    var header = new HeaderFormatStyle();
                    header.SetFont(HeaderFont);
                    list.HeaderMinimumHeight = HeaderFont.Height + list.LogicalToDeviceUnits(Options.HeaderPadding);
                    header.SetBackColor(Canvas);
                    header.SetForeColor(Text);
                    header.Hot.BackColor = Hover;
                    header.Pressed.BackColor = Hover;
                    list.HeaderFormatStyle = header;
                    list.SelectedBackColor = Options[Tone.Selection];
                    list.SelectedForeColor = Options.SelectionText;
                    list.UnfocusedSelectedBackColor = Hover;
                    list.UnfocusedSelectedForeColor = Text;
                    list.RowHeight = Math.Max(list.RowHeight, list.Font.Height + list.LogicalToDeviceUnits(Options.RowPadding));
                    break;
                case Button button:
                    button.FlatStyle = FlatStyle.Flat;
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
                    break;
                case TextBoxBase or ListControl or ListView or TreeView or UpDownBase:
                    control.BackColor = Surface;
                    break;
                case GroupBox group:
                    group.FlatStyle = FlatStyle.Flat;
                    break;
                case TabControl tabs when tabs.GetType() == typeof(TabControl):
                    tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                    tabs.DrawItem += DrawTab;
                    break;
                case TabPage page:
                    page.UseVisualStyleBackColor = false;
                    page.BackColor = Canvas;
                    break;
                case Form or UserControl or SplitterPanel:
                    control.BackColor = Canvas;
                    break;
                default:
                    if (control.BackColor.IsSystemColor) control.BackColor = Canvas;
                    break;
            }
            // The native list draws group headings and scroll bars separately from its rows.
            if (Dark && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) &&
                control is ListView or TreeView or TextBoxBase or ListBox)
            {
                control.HandleCreated += (_, _) => SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
                if (control.IsHandleCreated) SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }

            foreach (Control child in control.Controls) Style(child);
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
