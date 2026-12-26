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
        internal static readonly bool Dark = Modern && (Mode == "Dark" || Mode == "Windows" && WindowsUsesDarkApps());
        internal static readonly Color Surface = Dark ? Color.FromArgb(32, 39, 51) : Color.White;
        internal static readonly Color Text = Dark ? Color.FromArgb(237, 242, 250) : Color.FromArgb(10, 16, 26);
        internal static readonly Color Hover = Dark ? Color.FromArgb(51, 72, 98) : Color.FromArgb(216, 233, 255);
        internal static readonly Color Edge = Dark ? Color.FromArgb(84, 100, 122) : Color.FromArgb(171, 187, 206);
        private static readonly Color Canvas = Dark ? Color.FromArgb(22, 28, 38) : Color.FromArgb(241, 245, 250);
        private static readonly Color Accent = Dark ? Color.FromArgb(133, 201, 255) : Color.FromArgb(0, 89, 169);
        private static readonly Font InterfaceFont = ReadFont(Settings.Default.InterfaceFont);
        internal static readonly ThemeRenderer Renderer = new();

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

        private static Font ReadFont(string value)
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
            return Modern ? new Font("Segoe UI", 10f) : null;
        }

        internal static void AddMenu(Form owner, ToolStripMenuItem view, ToolStripMenuItem legacy)
        {
            legacy.Available = !Modern;
            var menu = new ToolStripMenuItem("&Appearance");
            view.DropDownItems.Insert(view.DropDownItems.IndexOf(legacy), menu);
            var settings = Settings.Default;
            foreach (var mode in new[] { "Windows", "Light", "Dark", "Classic" })
            {
                var choice = new ToolStripMenuItem(mode == "Windows" ? "Follow Windows" : mode);
                choice.Click += (_, _) => settings.AppearanceMode = mode;
                menu.DropDownOpening += (_, _) => choice.Checked = settings.AppearanceMode == mode;
                menu.DropDownItems.Add(choice);
            }

            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add("Choose &font…", null, (_, _) =>
            {
                using var initial = ReadFont(settings.InterfaceFont);
                using var dialog = new FontDialog
                {
                    Font = initial ?? owner.Font,
                    MinSize = 8, MaxSize = 16, ShowEffects = false, FontMustExist = true
                };
                if (dialog.ShowDialog(owner) == DialogResult.OK)
                    settings.InterfaceFont = new FontConverter().ConvertToInvariantString(dialog.Font);
            });
            menu.DropDownItems.Add("Reset font", null, (_, _) => settings.InterfaceFont = string.Empty);
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(new ToolStripMenuItem("Changes apply on next launch") { Enabled = false });
        }

        internal static void Attach(Form form)
        {
            if (InterfaceFont != null)
            {
                form.Font = InterfaceFont;
                foreach (var strip in form.GetComponents().OfType<ToolStrip>())
                    strip.Font = InterfaceFont;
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
                    strip.BackColor = Surface;
                    strip.GripStyle = ToolStripGripStyle.Hidden;
                    break;
                case ObjectListView list:
                    list.BackColor = Surface;
                    list.BorderStyle = BorderStyle.None;
                    list.HeaderUsesThemes = false;
                    var header = new HeaderFormatStyle();
                    header.SetBackColor(Canvas);
                    header.SetForeColor(Text);
                    header.Hot.BackColor = Hover;
                    header.Pressed.BackColor = Hover;
                    list.HeaderFormatStyle = header;
                    list.SelectedBackColor = Color.FromArgb(18, 93, 171);
                    list.SelectedForeColor = Color.White;
                    list.UnfocusedSelectedBackColor = Hover;
                    list.UnfocusedSelectedForeColor = Text;
                    list.RowHeight = Math.Max(list.RowHeight, list.Font.Height + list.LogicalToDeviceUnits(10));
                    break;
                case Button button:
                    button.FlatStyle = FlatStyle.Flat;
                    button.BackColor = Surface;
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
                selected ? Accent : Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.DrawFocusRectangle();
        }
    }
}
