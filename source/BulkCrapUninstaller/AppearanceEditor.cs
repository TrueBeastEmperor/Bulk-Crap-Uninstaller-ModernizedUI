using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller
{
    internal sealed class AppearanceEditor : Form
    {
        private readonly Dictionary<string, ThemeOptions> _profiles = UiTheme.Profiles();
        private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 178 };
        private readonly ComboBox _themes = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 269, MaxDropDownItems = 14 };
        private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
        private readonly Panel _sample = new() { Dock = DockStyle.Fill, AccessibleName = "Appearance preview" };
        private readonly Label _status = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 6) };
        private readonly Button _reset = new() { Text = "Reset preset", AutoSize = true };
        private readonly Button[] _colors = new Button[Enum.GetValues<Tone>().Length];
        private readonly ComboBox[] _families = new ComboBox[4];
        private readonly NumericUpDown[] _points = new NumericUpDown[4];
        private readonly CheckBox[] _bold = new CheckBox[4], _italic = new CheckBox[4];
        private readonly Button[] _resetFont = new Button[4];
        private readonly NumericUpDown[] _sizes = new NumericUpDown[4];
        private readonly CheckBox _separators = new() { Text = "Slim app separators", AutoSize = true };
        private readonly CheckBox _lines = new() { Text = "Grid lines", AutoSize = true };
        private readonly CheckBox _stripes = new() { Text = "Alternate row shading", AutoSize = true };
        private readonly string[] _roles = { "Interface", "Menus and toolbars", "List rows", "Column headers" };
        private readonly string[] _names = { "Background", "Panels and lists", "Text", "Links", "Selection", "Hover", "Borders",
            "Verified", "Unverified", "Invalid", "Orphaned", "Windows features", "Store apps" };
        private string _classicFont = Settings.Default.InterfaceFont;
        private bool _refreshing;
        private enum Mode { Windows, Popular, Dark, Light, Classic }
        private Mode Group => (Mode)_mode.SelectedIndex;
        private bool Classic => Group == Mode.Classic;
        private ThemeOptions Current { get; set; }
        private ThemePreset Preset => _themes.SelectedItem as ThemePreset ?? ThemeCatalog.Resolve("Windows", UiTheme.WindowsDark);

        public AppearanceEditor()
        {
            Text = "Appearance";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            ClientSize = new Size(852, 602);
            MinimumSize = new Size(690, 480);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
            _mode.Items.AddRange(new object[] { "Follow Windows", "Popular dark", "Original dark", "Light presets", "Classic" });
            _mode.AccessibleName = "Appearance mode";
            _themes.AccessibleName = "Theme preset";
            _themes.DrawMode = DrawMode.OwnerDrawFixed;
            _themes.ItemHeight = Font.Height + 8;
            _themes.DrawItem += DrawPreset;
            var mode = Settings.Default.AppearanceMode;
            var initial = ThemeCatalog.Resolve(mode, UiTheme.WindowsDark);
            _mode.SelectedIndex = (int)(mode == "Windows" ? Mode.Windows : mode == "Classic" ? Mode.Classic
                : ThemeCatalog.PopularDark.Contains(initial) ? Mode.Popular : initial.Dark ? Mode.Dark : Mode.Light);
            top.Controls.AddRange(new Control[] { _mode, _themes, _reset });
            layout.Controls.Add(top, 0, 0);
            layout.SetColumnSpan(top, 2);
            layout.Controls.Add(_tabs, 0, 1);
            layout.Controls.Add(_sample, 1, 1);
            layout.Controls.Add(_status, 0, 2);
            layout.SetColumnSpan(_status, 2);
            var bottom = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = "Apply changes", AutoSize = true };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
            bottom.Controls.AddRange(new Control[] { save, cancel, Caption("Applies immediately on save") });
            layout.Controls.Add(bottom, 0, 3);
            layout.SetColumnSpan(bottom, 2);
            AcceptButton = save;
            CancelButton = cancel;

            var colors = Page("Colors");
            var labels = Page("Categories");
            var fonts = Page("Fonts");
            var spacing = Page("Layout");
            for (int i = 0; i < _colors.Length; i++)
            {
                int index = i;
                var button = _colors[i] = new Button { Width = 122, Height = 32, FlatStyle = FlatStyle.Flat, AccessibleName = _names[i] };
                button.Click += (_, _) =>
                {
                    using var picker = new ColorDialog { Color = Current[(Tone)index], FullOpen = true };
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    Current.Colors[index] = picker.Color.ToArgb() & 0xFFFFFF;
                    Changed();
                };
                Row(i < 7 ? colors : labels, _names[i], button);
            }
            labels.Controls.Add(Caption("Color-blind mode uses its own category colors."));
            var names = FontFamily.Families.Select(f => f.Name).Distinct().OrderBy(n => n).ToArray();
            for (int i = 0; i < _families.Length; i++)
            {
                int index = i;
                var family = _families[i] = new ComboBox { Width = 194, DropDownStyle = ComboBoxStyle.DropDownList,
                    AccessibleName = _roles[i] + " font", AutoCompleteSource = AutoCompleteSource.ListItems, AutoCompleteMode = AutoCompleteMode.SuggestAppend };
                family.Items.AddRange(names);
                var points = _points[i] = new NumericUpDown { Width = 65, Minimum = 8, Maximum = 16, DecimalPlaces = 1,
                    Increment = .5m, AccessibleName = _roles[i] + " point size" };
                var bold = _bold[i] = new CheckBox { Text = "Bold", AutoSize = true, AccessibleName = _roles[i] + " bold" };
                var italic = _italic[i] = new CheckBox { Text = "Italic", AutoSize = true, AccessibleName = _roles[i] + " italic" };
                var reset = _resetFont[i] = new Button { Text = "Reset", Width = 78, Height = 30, AccessibleName = "Reset " + _roles[i] };
                reset.Click += (_, _) => SetFontChoice(index, "");
                fonts.Controls.Add(Caption(_roles[i]));
                Row(fonts, null, family, points, Caption("pt"));
                Row(fonts, null, bold, italic, reset);
                void UpdateFont(object sender, EventArgs args)
                {
                    if (_refreshing || family.SelectedItem == null) return;
                    var style = (bold.Checked ? FontStyle.Bold : 0) | (italic.Checked ? FontStyle.Italic : 0);
                    using var selected = new Font((string)family.SelectedItem, (float)points.Value, style);
                    SetFontChoice(index, new FontConverter().ConvertToInvariantString(selected));
                }
                family.SelectedIndexChanged += UpdateFont;
                points.ValueChanged += UpdateFont;
                bold.CheckedChanged += UpdateFont;
                italic.CheckedChanged += UpdateFont;
            }

            var sizes = new[] { ("Row padding", 32), ("Header padding", 24), ("Toolbar padding", 12), ("Button border", 4) };
            for (int i = 0; i < sizes.Length; i++)
            {
                var size = _sizes[i] = new NumericUpDown { Maximum = sizes[i].Item2, Width = 80, AccessibleName = sizes[i].Item1 };
                Row(spacing, sizes[i].Item1, size);
                size.ValueChanged += UpdateLayout;
            }
            spacing.Controls.AddRange(new Control[] { _separators, _lines, _stripes });
            _separators.CheckedChanged += UpdateLayout;
            _lines.CheckedChanged += UpdateLayout;
            _stripes.CheckedChanged += UpdateLayout;
            _sample.AutoScroll = true;
            _sample.Paint += PaintSample;
            _sample.Resize += (_, _) => _sample.Invalidate();
            _mode.SelectedIndexChanged += (_, _) => PopulatePresets();
            _themes.SelectedIndexChanged += (_, _) =>
            {
                if (!_refreshing) SelectTheme();
            };
            _reset.Click += (_, _) =>
            {
                if (Classic) _classicFont = "";
                else _profiles.Remove(Preset.Name);
                SelectTheme();
            };
            save.Click += (_, _) =>
            {
                Settings.Default.ThemeProfiles = JsonSerializer.Serialize(_profiles);
                Settings.Default.InterfaceFont = _classicFont;
                Settings.Default.AppearanceMode = Classic ? "Classic" : Group == Mode.Windows ? "Windows" : Preset.Name;
                DialogResult = DialogResult.OK;
            };
            PopulatePresets(initial);
            // Keep the editor usable even when the saved palette has very low contrast.
            if (UiTheme.Modern && ThemeOptions.Contrast(UiTheme.Text, UiTheme.Surface) >= 4.5 &&
                ThemeOptions.Contrast(UiTheme.Text, UiTheme.Canvas) >= 4.5)
            {
                UiTheme.Attach(this, useThemeFont: false);
                Load += (_, _) => RefreshSample();
            }
        }

        private void DrawPreset(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _themes.Items.Count) return;
            e.DrawBackground();
            var theme = (ThemePreset)_themes.Items[e.Index];
            var options = _profiles.GetValueOrDefault(theme.Name) ?? theme.Defaults();
            int size = Math.Max(1, e.Bounds.Height - 8);
            int x = e.Bounds.Left + 4;
            foreach (var tone in new[] { Tone.Canvas, Tone.Selection, Tone.Accent })
            {
                using var brush = new SolidBrush(options[tone]);
                e.Graphics.FillRectangle(brush, x, e.Bounds.Top + 4, size, size);
                x += size + 2;
            }
            var bounds = Rectangle.FromLTRB(x + 4, e.Bounds.Top, e.Bounds.Right, e.Bounds.Bottom);
            TextRenderer.DrawText(e.Graphics, _themes.Items[e.Index].ToString(), e.Font, bounds, e.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        private FlowLayoutPanel Page(string title)
        {
            var page = new TabPage(title);
            var body = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false,
                Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6) };
            page.Controls.Add(body);
            _tabs.TabPages.Add(page);
            return body;
        }

        private static Label Caption(string text) => new() { Text = text, AutoSize = true, Padding = new Padding(0, 6, 0, 0) };

        private static void Row(Control parent, string label, params Control[] children)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            if (label != null) row.Controls.Add(new Label { Text = label, Width = 137, Height = 29, TextAlign = ContentAlignment.MiddleLeft });
            row.Controls.AddRange(children);
            parent.Controls.Add(row);
        }

        private void PopulatePresets(ThemePreset initial = null)
        {
            _refreshing = true;
            _themes.BeginUpdate();
            _themes.Items.Clear();
            var presets = Group switch
            {
                Mode.Popular => ThemeCatalog.PopularDark,
                Mode.Dark => ThemeCatalog.Originals.Where(t => t.Dark).ToArray(),
                Mode.Light => ThemeCatalog.Originals.Where(t => !t.Dark).ToArray(),
                _ => new[] { ThemeCatalog.Resolve("Windows", UiTheme.WindowsDark) }
            };
            _themes.Items.AddRange(presets);
            _themes.SelectedIndex = Math.Max(0, Array.IndexOf(presets, initial));
            _themes.Enabled = Group != Mode.Windows;
            _themes.EndUpdate();
            SelectTheme();
        }

        private void SelectTheme()
        {
            _refreshing = true;
            _themes.Visible = !Classic;
            Current = _profiles.GetValueOrDefault(Preset.Name) ?? Preset.Defaults();
            _sizes[0].Value = Current.RowPadding;
            _sizes[1].Value = Current.HeaderPadding;
            _sizes[2].Value = Current.ToolPadding;
            _sizes[3].Value = Current.ButtonBorder;
            _separators.Checked = Current.Separators;
            _lines.Checked = Current.GridLines;
            _stripes.Checked = Current.Stripes;
            for (int i = 0; i < _tabs.TabCount; i++) _tabs.TabPages[i].Controls[0].Enabled = !Classic || i == 2;
            if (Classic) _tabs.SelectedIndex = 2;
            for (int i = 1; i < 4; i++)
                _families[i].Parent.Enabled = _bold[i].Parent.Enabled = !Classic;
            _refreshing = false;
            RefreshSample();
        }

        private void UpdateLayout(object sender, EventArgs e)
        {
            if (_refreshing) return;
            Current.RowPadding = (int)_sizes[0].Value;
            Current.HeaderPadding = (int)_sizes[1].Value;
            Current.ToolPadding = (int)_sizes[2].Value;
            Current.ButtonBorder = (int)_sizes[3].Value;
            Current.Separators = _separators.Checked;
            Current.GridLines = _lines.Checked;
            Current.Stripes = _stripes.Checked;
            Changed();
        }

        private void Changed()
        {
            if (!Classic) _profiles[Preset.Name] = Current;
            RefreshSample();
        }

        private Font SampleFont(int index)
        {
            if (Classic) return UiTheme.ReadFont(_classicFont) ?? (Font)Control.DefaultFont.Clone();
            if (index == 0) return UiTheme.ReadFont(Current.Fonts[0], Preset.Typeface);
            return UiTheme.ReadFont(Current.Fonts[index]) ?? SampleFont(index == 3 ? 2 : 0);
        }

        private void SetFontChoice(int index, string value)
        {
            if (Classic) _classicFont = value;
            else Current.Fonts[index] = value;
            Changed();
        }

        private void RefreshSample()
        {
            for (int i = 0; i < _colors.Length; i++)
            {
                var color = Current[(Tone)i];
                var button = _colors[i];
                button.BackColor = color;
                button.ForeColor = ThemeOptions.Contrast(color, Color.White) >= 4.5 ? Color.White : Color.Black;
                button.Text = $"#{Current.Colors[i]:X6}";
            }
            _refreshing = true;
            for (int i = 0; i < _families.Length; i++)
            {
                using var font = SampleFont(i);
                _families[i].SelectedItem = font.Name;
                _points[i].Value = Math.Clamp((decimal)font.SizeInPoints, 8, 16);
                _bold[i].Checked = font.Bold;
                _italic[i].Checked = font.Italic;
            }
            _refreshing = false;
            double ratio = Current.MinimumContrast();
            _status.Text = SystemInformation.HighContrast ? "Windows High Contrast overrides preset colors."
                : Classic ? "Classic uses Windows controls and the interface font."
                : $"{Preset.Name}    ·    Minimum contrast {ratio:F2}∶1" + (ratio < 4.5 ? "    ·    Low contrast. Adjust colors for readability." : "");
            _themes.Invalidate();
            _sample.Invalidate();
        }

        private void PaintSample(object sender, PaintEventArgs e)
        {
            if (Current == null) return;
            var g = e.Graphics;
            using var body = SampleFont(0);
            using var menu = SampleFont(1);
            using var rows = SampleFont(2);
            using var header = SampleFont(3);
            if (Classic)
            {
                _sample.AutoScrollMinSize = Size.Empty;
                g.Clear(SystemColors.Control);
                TextRenderer.DrawText(g, "Classic   ·   Installed applications", body, _sample.ClientRectangle, SystemColors.ControlText);
                return;
            }

            g.TranslateTransform(0, _sample.AutoScrollPosition.Y);
            int Px(int units) => _sample.LogicalToDeviceUnits(units);
            int y = Px(8), x = Px(10), width = Math.Max(1, _sample.Width - 2 * x);
            Color text = Current[Tone.Text], surface = Current[Tone.Surface], canvas = Current[Tone.Canvas];
            g.Clear(canvas);
            void Line(string title, Font font, Color back, Color fore, int padding, bool grid = false)
            {
                var area = new Rectangle(x, y, width, font.Height + Px(padding));
                using var brush = new SolidBrush(back);
                g.FillRectangle(brush, area);
                if (grid && Current.GridLines) ControlPaint.DrawBorder(g, area, Current[Tone.Border], ButtonBorderStyle.Solid);
                else if (grid && Current.Separators)
                {
                    using var pen = new Pen(Color.FromArgb(130, Current[Tone.Border]));
                    g.DrawLine(pen, area.Left + Px(8), area.Bottom - 1, area.Right - Px(8), area.Bottom - 1);
                }
                area.Inflate(-Px(8), 0);
                TextRenderer.DrawText(g, title, font, area, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsTranslateTransform);
                y += area.Height;
            }
            Line("File      View      Tools      Help", menu, surface, text, 8 + 2 * Current.ToolPadding);
            Line("Installed applications", body, canvas, text, 14);
            Line("Application name", header, Current[Tone.Hover], text, Current.HeaderPadding);
            Line("Calendar", rows, surface, text, Current.RowPadding, true);
            Line("Notes", rows, Current.Stripes ? ThemeOptions.Rgb(ThemeOptions.Blend(surface, Current[Tone.Hover], 45)) : surface,
                text, Current.RowPadding, true);
            Line("Photo editor", rows, Current[Tone.Selection], Current.SelectionText, Current.RowPadding, true);
            Line("View details", body, canvas, Current[Tone.Accent], 10);
            var categories = Settings.Default.MiscColorblind
                ? (Preset.Dark ? Functions.ApplicationList.ApplicationListColors.DarkColorBlind : Functions.ApplicationList.ApplicationListColors.ColorBlind)
                : Current.Categories();
            var swatches = new[] { categories.VerifiedColor, categories.UnverifiedColor, categories.InvalidColor,
                categories.UnregisteredColor, categories.WindowsFeatureColor, categories.WindowsStoreAppColor };
            for (int i = 0; i < swatches.Length; i++)
                Line(_names[7 + i], rows, swatches[i], text, 4);
            _sample.AutoScrollMinSize = new Size(0, y + Px(8));
        }
    }
}
