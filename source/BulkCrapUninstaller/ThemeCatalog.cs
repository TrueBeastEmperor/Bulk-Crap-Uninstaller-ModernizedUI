using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json;
using BulkCrapUninstaller.Functions.ApplicationList;

namespace BulkCrapUninstaller
{
    internal sealed record ThemePreset(string Name, bool Dark, string Typeface, int Background, int Panel, int Link, int Selection, int? Foreground = null)
    {
        public override string ToString() => Name;

        public ThemeOptions Defaults()
        {
            var surface = ThemeOptions.Rgb(Panel);
            var text = ThemeOptions.Rgb(Foreground ?? (Dark ? 0xEDF2FA : 0x0A101A));
            var link = ThemeOptions.Rgb(Link);
            var categories = Dark ? ApplicationListColors.Dark : ApplicationListColors.Normal;
            var options = new ThemeOptions
            {
                Colors = new[] { Background, Panel, text.ToArgb() & 0xFFFFFF, Link, Selection,
                    ThemeOptions.Blend(surface, link, Dark ? 24 : 13),
                    ThemeOptions.Blend(surface, text, Dark ? 32 : 30),
                    categories.VerifiedColor.ToArgb() & 0xFFFFFF, categories.UnverifiedColor.ToArgb() & 0xFFFFFF,
                    categories.InvalidColor.ToArgb() & 0xFFFFFF, categories.UnregisteredColor.ToArgb() & 0xFFFFFF,
                    categories.WindowsFeatureColor.ToArgb() & 0xFFFFFF, categories.WindowsStoreAppColor.ToArgb() & 0xFFFFFF }
            };

            // Keep the six familiar status hues while adapting them to each dark surface.
            if (Foreground.HasValue && Dark)
            {
                options.Colors[(int)Tone.Hover] = ThemeOptions.Blend(surface, link, 15);
                for (int i = (int)Tone.Verified; i <= (int)Tone.Store; i++)
                    options.Colors[i] = ThemeOptions.Blend(ThemeOptions.Rgb(options.Colors[i]), surface, 24);
            }
            return options;
        }
    }

    internal enum Tone { Canvas, Surface, Text, Accent, Selection, Hover, Border, Verified, Unverified, Invalid, Orphaned, Feature, Store }

    internal sealed class ThemeOptions
    {
        public int[] Colors { get; set; }
        public string[] Fonts { get; set; } = new[] { "", "", "", "" };
        public int RowPadding { get; set; } = 17;
        public int HeaderPadding { get; set; } = 13;
        public int ToolPadding { get; set; } = 2;
        public int ButtonBorder { get; set; } = 1;
        public bool Separators { get; set; } = true;
        public bool GridLines { get; set; }
        public bool Stripes { get; set; }
        public Color this[Tone tone] => Rgb(Colors[(int)tone]);
        [System.Text.Json.Serialization.JsonIgnore]
        public Color SelectionText => Contrast(this[Tone.Selection], Color.White) >= 4.5 ? Color.White : Color.Black;
        public ApplicationListColors Categories() => new(this[Tone.Verified], this[Tone.Unverified], this[Tone.Invalid],
            this[Tone.Orphaned], this[Tone.Feature], this[Tone.Store]);

        internal static Color Rgb(int rgb) => Color.FromArgb(rgb | unchecked((int)0xff000000));
        internal static int Blend(Color a, Color b, int percent)
        {
            int Mix(int x, int y) => (x * (100 - percent) + y * percent) / 100;
            return (Mix(a.R, b.R) << 16) | (Mix(a.G, b.G) << 8) | Mix(a.B, b.B);
        }

        internal static double Contrast(Color a, Color b)
        {
            static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
            static double L(Color c) => .05 + .2126 * Linear(c.R / 255d) + .7152 * Linear(c.G / 255d) + .0722 * Linear(c.B / 255d);
            var ratio = L(a) / L(b);
            return Math.Max(ratio, 1 / ratio);
        }

        internal double MinimumContrast()
        {
            var foreground = this[Tone.Text];
            var ratios = new List<double> { Contrast(this[Tone.Accent], this[Tone.Canvas]),
                Contrast(this[Tone.Accent], this[Tone.Surface]), Contrast(this[Tone.Selection], SelectionText) };
            foreach (var tone in Enum.GetValues<Tone>())
                if (tone is not (Tone.Text or Tone.Accent or Tone.Selection or Tone.Border))
                    ratios.Add(Contrast(foreground, this[tone]));
            return ratios.Min();
        }

        internal bool Valid() => Colors?.Length == Enum.GetValues<Tone>().Length && Colors.All(c => c is >= 0 and <= 0xffffff)
            && Fonts?.Length == 4 && Fonts.All(f => f != null && f.Length < 512)
            && RowPadding is >= 0 and <= 32 && HeaderPadding is >= 0 and <= 24
            && ToolPadding is >= 0 and <= 12 && ButtonBorder is >= 0 and <= 4;
    }

    internal static class ThemeCatalog
    {
        internal static readonly ThemePreset[] Originals =
        {
            new("Light", false, "Segoe UI", 0xF1F5FA, 0xFFFFFF, 0x0059A9, 0x125DAB),
            new("Porcelain", false, "Calibri", 0xEBEFF3, 0xFCFCFF, 0x354C78, 0x455A80),
            new("Linen", false, "Georgia", 0xF2EBDD, 0xFFFBF2, 0x794221, 0x92502D),
            new("Mint", false, "Verdana", 0xDEF5EB, 0xF6FFFC, 0x006347, 0x007659),
            new("Lilac", false, "Segoe UI", 0xEEE8FA, 0xFCF9FF, 0x6533A4, 0x7545B5),
            new("Coral", false, "Trebuchet MS", 0xFCE7E1, 0xFFFAF8, 0xA32D26, 0xB43831),
            new("Glacier", false, "Tahoma", 0xE0F2FC, 0xF9FDFF, 0x005D7C, 0x006D92),
            new("Sage", false, "Cambria", 0xE5EFDF, 0xFBFFF8, 0x355D34, 0x467043),
            new("Buttercream", false, "Calibri", 0xFCF1CA, 0xFFFDF3, 0x744800, 0x825413),
            new("Rosewater", false, "Segoe UI", 0xFCE6F1, 0xFFFAFD, 0x93205F, 0xAA326D),
            new("Blueprint", false, "Consolas", 0xE3EBFF, 0xF7FAFF, 0x183E9D, 0x254BB1),
            new("Sea Glass", false, "Arial", 0xDEF3F2, 0xF8FFFF, 0x005E60, 0x006E72),
            new("Sandstone", false, "Trebuchet MS", 0xF4E7D6, 0xFFF9F3, 0x804319, 0x965428),
            new("Orchid", false, "Verdana", 0xF7E6FB, 0xFFFAFF, 0x832191, 0x9438A4),
            new("Newsprint", false, "Georgia", 0xE8E8E6, 0xFAFAF9, 0x333333, 0x343434),
            new("Pistachio", false, "Tahoma", 0xEBF4CE, 0xFBFFF0, 0x425D00, 0x536E12),
            new("Periwinkle", false, "Calibri", 0xE9E9FF, 0xFCFCFF, 0x433A9E, 0x504AB2),
            new("Cherry", false, "Arial", 0xFAE5E8, 0xFFF8F9, 0x97102C, 0xB51D41),
            new("Harbor", false, "Segoe UI", 0xE0EBEE, 0xF6FAFB, 0x164F67, 0x265E72),
            new("Apricot", false, "Cambria", 0xFFEACF, 0xFFFCF5, 0x923900, 0xAD4600),
            new("Eucalyptus", false, "Calibri", 0xDAEDE7, 0xF4FFFA, 0x155346, 0x226453),
            new("Silver", false, "Arial", 0xE4E8EF, 0xF8FAFF, 0x384867, 0x485879),
            new("Honey", false, "Verdana", 0xFFF2D9, 0xFFFFF8, 0x764100, 0x915000),
            new("Iris", false, "Trebuchet MS", 0xEBE4F6, 0xFAF8FE, 0x57317F, 0x6B4398),
            new("Ink", false, "Consolas", 0xF6F6F6, 0xFFFFFF, 0x00008B, 0x000000),
            new("Dark", true, "Segoe UI", 0x161C26, 0x202733, 0x85C9FF, 0x125DAB),
            new("Midnight", true, "Calibri", 0x090D20, 0x141C35, 0x9FB6FF, 0x405CB6),
            new("Espresso", true, "Georgia", 0x211713, 0x35241F, 0xFAC697, 0x874D33),
            new("Evergreen", true, "Verdana", 0x071F18, 0x103329, 0x76E7B5, 0x136B50),
            new("Amethyst", true, "Segoe UI", 0x1B132B, 0x302043, 0xD6ADFF, 0x7645B4),
            new("Ember", true, "Trebuchet MS", 0x231415, 0x382023, 0xFFA28E, 0xA23B32),
            new("Polar Night", true, "Tahoma", 0x0D1D28, 0x163248, 0x80DFFF, 0x116485),
            new("Pine", true, "Cambria", 0x142017, 0x233326, 0xA9EBA5, 0x37673D),
            new("Amber Terminal", true, "Consolas", 0x181304, 0x2A210F, 0xFFCA56, 0x875000),
            new("Mulberry", true, "Segoe UI", 0x25101F, 0x3D1D32, 0xFFAFD9, 0x993068),
            new("Cobalt", true, "Consolas", 0x061432, 0x102957, 0x86C5FF, 0x245BBC),
            new("Deep Sea", true, "Arial", 0x061F24, 0x0F343A, 0x62E5E5, 0x006A71),
            new("Copper", true, "Trebuchet MS", 0x241C16, 0x37291F, 0xF6B27E, 0x924C20),
            new("Neon Plum", true, "Verdana", 0x220C29, 0x381940, 0xF39AFF, 0x883599),
            new("Graphite", true, "Georgia", 0x191919, 0x282828, 0xDDDDDD, 0x575757),
            new("Lime", true, "Tahoma", 0x151C0A, 0x243216, 0xC0F064, 0x4C670D),
            new("Twilight", true, "Calibri", 0x16162D, 0x242546, 0xB0B3FF, 0x5250AD),
            new("Garnet", true, "Arial", 0x220910, 0x40141E, 0xFF99AC, 0xA21A3B),
            new("Storm", true, "Segoe UI", 0x152125, 0x233338, 0x95D9EB, 0x306277),
            new("Bonfire", true, "Cambria", 0x261506, 0x3D250E, 0xFFB067, 0xA24509),
            new("Aurora", true, "Calibri", 0x081C22, 0x122F39, 0x69F8CB, 0x126755),
            new("Titanium", true, "Arial", 0x16191E, 0x282F39, 0xC3D7F8, 0x485A77),
            new("Gold Leaf", true, "Verdana", 0x221E11, 0x35301C, 0xFFE38C, 0x795E0A),
            new("Velvet", true, "Trebuchet MS", 0x1C1223, 0x332139, 0xE3B7FA, 0x72428A),
            new("OLED", true, "Consolas", 0x000000, 0x090909, 0x60F7FF, 0x004DB5)
        };

        // Independent adaptations for WinForms. Palette references are linked in the README.
        internal static readonly ThemePreset[] PopularDark =
        {
            new("Dracula", true, "Segoe UI", 0x21222C, 0x282A36, 0xBD93F9, 0xFF79C6, 0xF8F8F2),
            new("Catppuccin Mocha", true, "Segoe UI", 0x181825, 0x1E1E2E, 0xCBA6F7, 0x89B4FA, 0xCDD6F4),
            new("Catppuccin Macchiato", true, "Calibri", 0x1E2030, 0x24273A, 0x8BD5CA, 0xF5BDE6, 0xCAD3F5),
            new("Catppuccin Frappé", true, "Tahoma", 0x292C3C, 0x303446, 0x99D1DB, 0xCA9EE6, 0xC6D0F5),
            new("Tokyo Night", true, "Segoe UI", 0x16161E, 0x1A1B26, 0x7AA2F7, 0xBB9AF7, 0xC0CAF5),
            new("Tokyo Night Storm", true, "Calibri", 0x1F2335, 0x24283B, 0x7DCFFF, 0x7AA2F7, 0xC0CAF5),
            new("Tokyo Night Moon", true, "Consolas", 0x1E2030, 0x222436, 0xC099FF, 0x82AAFF, 0xC8D3F5),
            new("Nord", true, "Segoe UI", 0x242933, 0x2E3440, 0x88C0D0, 0x81A1C1, 0xECEFF4),
            new("Gruvbox Hard", true, "Consolas", 0x161A1B, 0x1D2021, 0xFABD2F, 0xB8BB26, 0xEBDBB2),
            new("Gruvbox Soft", true, "Trebuchet MS", 0x282828, 0x32302F, 0x8EC07C, 0xFE8019, 0xFBF1C7),
            new("Solarized Dark", true, "Consolas", 0x002B36, 0x073642, 0x5ED5CA, 0xE2B440, 0xEEE8D5),
            new("Rosé Pine", true, "Georgia", 0x191724, 0x1F1D2E, 0xEBBCBA, 0xC4A7E7, 0xE0DEF4),
            new("Rosé Pine Moon", true, "Segoe UI", 0x232136, 0x2A273F, 0x9CCFD8, 0xEA9A97, 0xE0DEF4),
            new("Kanagawa Wave", true, "Cambria", 0x16161D, 0x1F1F28, 0x7FB4CA, 0xE6C384, 0xDCD7BA),
            new("Kanagawa Dragon", true, "Consolas", 0x12120F, 0x181616, 0x8BA4B0, 0xC4B28A, 0xD2CBB9),
            new("Everforest Hard", true, "Verdana", 0x1E2326, 0x272E33, 0xA7C080, 0x83C092, 0xD3C6AA),
            new("Everforest Soft", true, "Calibri", 0x293136, 0x333C43, 0xB8D598, 0xE6B783, 0xE6DCC6),
            new("One Dark", true, "Segoe UI", 0x21252B, 0x282C34, 0x61AFEF, 0xC678DD, 0xD3D7DF),
            new("GitHub Dark", true, "Segoe UI", 0x010409, 0x0D1117, 0x58A6FF, 0x388BFD, 0xE6EDF3),
            new("GitHub Dimmed", true, "Arial", 0x1C2128, 0x22272E, 0x6CB6FF, 0x539BF5, 0xCDD9E5),
            new("Ayu Dark", true, "Tahoma", 0x080B0F, 0x0B0E14, 0xFFB454, 0xE6B450, 0xD8DEE9),
            new("Ayu Mirage", true, "Calibri", 0x171B24, 0x1F2430, 0x73D0FF, 0xFFCC66, 0xD9D7CE),
            new("Night Owl", true, "Consolas", 0x000B17, 0x011627, 0x82AAFF, 0x7FDBCA, 0xD6DEEB),
            new("SynthWave 84", true, "Trebuchet MS", 0x1A1429, 0x262335, 0x36F9F6, 0xFF7EDB, 0xF8F3FF),
            new("Dracula Black", true, "Segoe UI", 0x000000, 0x101017, 0x50FA7B, 0xBD93F9, 0xF8F8F2)
        };

        internal static readonly ThemePreset[] All = Originals.Concat(PopularDark).ToArray();

        internal static ThemePreset Resolve(string mode, bool windowsDark) =>
            All.FirstOrDefault(x => x.Name == mode) ?? All.First(x => x.Dark == (mode == "Windows" && windowsDark));

        internal static Dictionary<string, ThemeOptions> Load(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var saved = JsonSerializer.Deserialize<Dictionary<string, ThemeOptions>>(json);
                    if (saved != null) return saved.Where(x => x.Value?.Valid() == true && All.Any(t => t.Name == x.Key))
                        .ToDictionary(x => x.Key, x => x.Value);
                }
                catch (JsonException) { }
            }
            return new();
        }
    }
}
