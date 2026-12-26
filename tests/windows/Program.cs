using System.Reflection;
using System.Runtime.Loader;
using System.Drawing.Imaging;


internal static class Probe
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static T Field<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, Flags)!.GetValue(instance)!;
    static object Property(object instance, string name) => instance.GetType().GetProperty(name, Flags)!.GetValue(instance)!;
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Run(args);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Run(string[] args)
    {
        var dir = args[0];
        var output = Path.GetFullPath("evidence");
        int index = int.Parse(args[1]);
        Directory.SetCurrentDirectory(dir);
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            var path = Path.Combine(dir, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
        var app = Assembly.LoadFrom(Path.Combine(dir, "BCUninstaller.dll"));
        Type App(string name) => app.GetType("BulkCrapUninstaller." + name, true)!;
        App("Program").GetMethod("PrepareSettings", Flags)!.Invoke(null, null);
        var settings = App("Properties.Settings").GetProperty("Default", Flags)!.GetValue(null)!;
        if (index == 78)
        {
            App("CultureConfigurator").GetMethod("SetupCulture", Flags)!.Invoke(null, null);
            // The separate launch job runs a normal scan. Keep this interaction test short.
            foreach (var key in "ScanRegistry ScanChocolatey ScanScoop ScanSteam ScanDrives ScanOculus ScanStoreApps ScanWinUpdates ScanWinFeatures CacheAppInfo".Split(' '))
                settings.GetType().GetProperty(key, Flags)!.SetValue(settings, false);
            using var main = (Form)Activator.CreateInstance(App("Forms.MainWindow"), true)!;
            main.Show();
            var view = Field<ToolStripMenuItem>(main, "viewToolStripMenuItem");
            var listView = Field<ListView>(main, "uninstallerObjectListView");
            var deadline = DateTime.UtcNow.AddMinutes(2);
            while (!view.Enabled && DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(20); }
            Check(view.Enabled, "Main window unavailable");
            var menu = view.DropDownItems.OfType<ToolStripMenuItem>().Single(x => x.Text!.Contains("Appearance"));
            foreach (var g in new[] { 3, 1 })
            {
                object target = null;
                using var timer = new System.Windows.Forms.Timer { Interval = 200 };
                timer.Tick += (_, _) =>
                {
                    var dialog = Application.OpenForms.Cast<Form>().Single(f => f.GetType().Name == "AppearanceEditor");
                    timer.Stop();
                    Field<ComboBox>(dialog, "_mode").SelectedIndex = g;
                    var presets = Field<ComboBox>(dialog, "_themes");
                    presets.SelectedIndex = g == 3 ? 0 : 1;
                    target = presets.SelectedItem;
                    ((Button)dialog.AcceptButton!).PerformClick();
                };
                timer.Start();
                menu.PerformClick();
                Application.DoEvents();
                int Expected(string key) => (int)Property(target!, key) | unchecked((int)0xff000000);
                Check(main.BackColor.ToArgb() == Expected("Background") && listView.BackColor.ToArgb() == Expected("Panel"), "Main view mismatch");
                Check(view.Enabled && main.Visible, "Main menu unavailable after Apply");
                Check(!((Color)Property(listView, "RowSeparator")).IsEmpty && !((Color)Property(listView, "RowAccent")).IsEmpty, "Missing app list styling");
                Console.WriteLine("PASS live main window switch to " + target);
                using var screen = new Bitmap(main.Width, main.Height);
                using (var graphics = Graphics.FromImage(screen)) graphics.CopyFromScreen(main.Location, Point.Empty, screen.Size);
                screen.Save(Path.Combine(output, $"main-{g}.png"), ImageFormat.Png);
            }
            // Exercise the populated, inactive list and the preloaded leftover rows.
            // This synthetic path is never created or deleted.
            var rowType = Assembly.Load("UninstallTools").GetType("UninstallTools.Junk.Containers.FileSystemJunk", true)!;
            var rows = Array.CreateInstance(rowType, 1);
            rows.SetValue(Activator.CreateInstance(rowType, new object[] { new FileInfo(@"C:\Sample\Demo.config"), null, null }), 0);
            using var junk = (Form)Activator.CreateInstance(App("Forms.JunkRemoveWindow"), new object[] { rows })!;
            main.Enabled = false;
            junk.Show(main);
            Application.DoEvents();
            var leftovers = Field<ListView>(junk, "objectListViewMain");
            Check(leftovers.Items.Count == 1 && leftovers.BackColor == listView.BackColor, "Incorrect leftover panel");
            foreach (ListViewItem.ListViewSubItem cell in leftovers.Items[0].SubItems)
                Check(cell.BackColor == leftovers.BackColor && cell.ForeColor == leftovers.ForeColor, "Incorrect leftover cell colors");
            using var snapshot = new Bitmap(junk.Width, junk.Height);
            using (var graphics = Graphics.FromImage(snapshot)) graphics.CopyFromScreen(junk.Location, Point.Empty, snapshot.Size);
            snapshot.Save(Path.Combine(output, "leftovers.png"), ImageFormat.Png);
            Console.WriteLine("PASS preloaded leftover row and subitems");
            junk.Close();
            main.Enabled = true;
            main.Close();
            return;
        }
        using var editor = (Form)Activator.CreateInstance(App("AppearanceEditor"), true)!;
        editor.Show();
        Application.DoEvents();
        var group = Field<ComboBox>(editor, "_mode");
        var choices = Field<ComboBox>(editor, "_themes");
        var tabs = Field<TabControl>(editor, "_tabs");
        var families = Field<ComboBox[]>(editor, "_families");
        var points = Field<NumericUpDown[]>(editor, "_points");
        var bold = Field<CheckBox[]>(editor, "_bold");
        var italic = Field<CheckBox[]>(editor, "_italic");
        var resets = Field<Button[]>(editor, "_resetFont");
        var names = new List<string>();
        var loaded = (string)Property(settings, "AppearanceMode");
        Check(choices.Text == loaded || choices.SelectedItem?.ToString() == loaded, "Incorrect initial preset " + loaded);
        // Each process verifies the previous editor save before choosing the next preset.
        if (index > 0)
        {
            var expected = File.ReadAllText(Path.Combine(output, "expected.txt"));
            Check(expected == loaded, $"Expected {expected}, loaded {loaded}");
            var preset = choices.SelectedItem!;
            int ColorOf(string name) => (int)Property(preset, name) | unchecked((int)0xff000000);
            using var form = new Form { Width = 700, Height = 350 };
            var strip = new MenuStrip();
            strip.Items.Add("View");
            var list = (ListView)Activator.CreateInstance(Assembly.Load("ObjectListView").GetType("BrightIdeasSoftware.ObjectListView", true)!)!;
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            form.Controls.Add(list);
            form.Controls.Add(strip);
            App("UiTheme").GetMethod("Attach", Flags)!.Invoke(null, new object[] { form, true });
            form.Show();
            Application.DoEvents();
            Check(form.BackColor.ToArgb() == ColorOf("Background") && list.BackColor.ToArgb() == ColorOf("Panel"), "Surface mismatch " + loaded);
            Check(((Color)Property(list, "SelectedBackColor")).ToArgb() == ColorOf("Selection"), "Selection mismatch");
            var header = (Font)Property(Property(Property(list, "HeaderFormatStyle"), "Normal"), "Font");
            Font[] applied = { form.Font, strip.Font, list.Font, header };
            var family = (string)Property(preset, "Typeface");
            for (int i = 0; i < applied.Length; i++)
            {
                using var desired = index == 76 ? Custom(i) : new Font(family, 10);
                var actual = applied[i];
                Check(actual.Name == (index == 76 ? desired.Name : family) &&
                    Math.Abs(actual.SizeInPoints - desired.SizeInPoints) < .1 && actual.Style == desired.Style,
                    $"{loaded} role {i} expected {desired} got {actual}");
            }
            Console.WriteLine($"PASS {index}: {loaded} {string.Join(", ", applied.Select(f => f.Name + " " + f.SizeInPoints + " " + f.Style))}");
            form.Close();
        }
        if (index == 77) return;
        if (index == 0)
        {
            for (int g = 1; g <= 3; g++)
            {
                group.SelectedIndex = g;
                Check(choices.Items.Count == 25, "Incorrect collection size");
                names.AddRange(choices.Items.Cast<object>().Select(t => t.ToString()!));
            }
            Check(names.Distinct().Count() == 75, "Duplicate presets");
            File.WriteAllLines(Path.Combine(output, "catalog.txt"), names);
        }
        if (index < 75)
        {
            group.SelectedIndex = 1 + index / 25;
            choices.SelectedIndex = index % 25;
            var preset = choices.SelectedItem!;
            Check((bool)Property(preset, "Dark") == (index < 50), "Wrong group");
            var colors = Field<Button[]>(editor, "_colors");
            Check(colors.Length == 13 && colors[0].BackColor.ToArgb() == Color.FromArgb((int)Property(preset,"Background") | unchecked((int)0xff000000)).ToArgb(), "Swatch mismatch");
        }
        else
        {
            group.SelectedIndex = 1;
            choices.SelectedIndex = 0;
            tabs.SelectedIndex = 2;
            for (int i=0; i<4; i++)
            {
                using var f = Custom(i);
                if (index == 75)
                {
                    families[i].SelectedItem = f.Name;
                    points[i].Value = (decimal)f.SizeInPoints;
                    bold[i].Checked = f.Bold;
                    italic[i].Checked = f.Italic;
                }
                else
                    resets[i].PerformClick();
            }
        }
        Application.DoEvents();
        using var image = new Bitmap(editor.Width,editor.Height);
        editor.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
        image.Save(Path.Combine(output, $"preset-{index:00}.png"), ImageFormat.Png);
        File.WriteAllText(Path.Combine(output, "expected.txt"), choices.SelectedItem!.ToString()!);
        using var owner = new Form();
        var ui = App("UiTheme");
        ui.GetMethod("Attach", Flags)!.Invoke(null, new object[] { owner, true });
        owner.Show();
        var selected = choices.SelectedItem!;
        ((Button)editor.AcceptButton!).PerformClick();
        Check(editor.DialogResult == DialogResult.OK, "Save did not complete");
        ui.GetMethod("ApplyCurrent", Flags)!.Invoke(null, new object[] { owner });
        Application.DoEvents();
        Check(owner.BackColor.ToArgb() == ((int)Property(selected,"Background") | unchecked((int)0xff000000)), "Live color did not apply");
        Check(owner.Font.Name == (index == 75 ? "Arial" : (string)Property(selected,"Typeface")), "Live typeface did not apply");
        owner.Close();
        settings.GetType().GetMethod("Save", Type.EmptyTypes)!.Invoke(settings, null);
    }

    static Font Custom(int role) => role switch
    {
        0 => new Font("Arial", 11, FontStyle.Bold),
        1 => new Font("Tahoma", 8),
        2 => new Font("Consolas", 12, FontStyle.Italic),
        _ => new Font("Verdana", 16, FontStyle.Bold)
    };
}
