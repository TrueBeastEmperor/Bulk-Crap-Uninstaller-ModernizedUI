using System.Linq;
using System.Text.Json;
using BulkCrapUninstaller;
using BulkCrapUninstaller.Functions.ApplicationList;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class ThemeCatalogTests
    {
        [TestMethod]
        public void PresetsAreDistinctAndReadable()
        {
            var themes = ThemeCatalog.All;
            Assert.AreEqual(50, themes.Count(t => t.Dark));
            Assert.AreEqual(25, ThemeCatalog.PopularDark.Length);
            Assert.IsTrue(ThemeCatalog.PopularDark.All(t => t.Dark));
            Assert.AreEqual(25, themes.Count(t => !t.Dark));
            Assert.AreEqual(75, themes.Select(t => t.Name).Distinct().Count());
            Assert.AreEqual(75, themes.Select(t => (t.Background, t.Panel, t.Link)).Distinct().Count());
            foreach (var theme in themes)
            {
                var defaults = theme.Defaults();
                Assert.IsTrue(defaults.Valid(), theme.Name);
                Assert.IsTrue(defaults.MinimumContrast() >= 4.5, theme.Name);
                var accessible = theme.Dark ? ApplicationListColors.DarkColorBlind : ApplicationListColors.ColorBlind;
                foreach (var color in new[] { accessible.VerifiedColor, accessible.UnverifiedColor, accessible.InvalidColor,
                    accessible.UnregisteredColor, accessible.WindowsFeatureColor, accessible.WindowsStoreAppColor })
                    Assert.IsTrue(ThemeOptions.Contrast(defaults[Tone.Text], color) >= 4.5, theme.Name);
                Assert.AreEqual(theme, ThemeCatalog.Resolve(theme.Name, !theme.Dark));
            }
        }

        [TestMethod]
        public void ProfilesRoundTripWithoutChangingDefaults()
        {
            var profiles = ThemeCatalog.All.ToDictionary(t => t.Name, t => t.Defaults());
            foreach (var options in profiles.Values)
            {
                options.Fonts[1] = "Georgia, 12pt";
                options.Colors[(int)Tone.Border] = 0x123456;
                options.Stripes = true;
                options.RowPadding = 12;
            }

            var json = JsonSerializer.Serialize(profiles);
            var saved = ThemeCatalog.Load(json);
            foreach (var theme in ThemeCatalog.All)
            {
                Assert.AreEqual(JsonSerializer.Serialize(profiles[theme.Name]), JsonSerializer.Serialize(saved[theme.Name]));
                Assert.AreEqual("", theme.Defaults().Fonts[1]);
            }
        }

        [TestMethod]
        public void IncompleteSettingsFallBackToDefaults()
        {
            Assert.AreEqual(0, ThemeCatalog.Load("{").Count);
            Assert.AreEqual(0, ThemeCatalog.Load("{\"Dark\":{}}").Count);
            Assert.AreEqual("Light", ThemeCatalog.Resolve("Windows", false).Name);
            Assert.AreEqual("Dark", ThemeCatalog.Resolve("Windows", true).Name);
            Assert.AreEqual("Light", ThemeCatalog.Resolve("missing", true).Name);
        }
    }
}
