using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PeriDock;

internal static class UiChecks
{
    static int CheckTheme(string folder, string mode)
    {
        Directory.CreateDirectory(folder);
        UiTheme.Initialize(folder);
        if (UiTheme.Mode != mode) throw new InvalidOperationException($"Cold start loaded '{UiTheme.Mode}', expected '{mode}'.");
        var controller = new Controller(folder, new Diagnostics(folder));
        void Add(string id, string name, string kind, int? percent, bool? charging, string connection)
        {
            var state = new BatteryState(id, name, name, kind);
            state.Apply(new Reading(percent, charging, kind == "mouse" ? 1600 : null, kind == "mouse" ? 1600 : null,
                "UI fixture", "已连接", Connection: connection, Connected: true), DateTimeOffset.Now);
            controller.States.Add(state);
        }
        Add("theme-keyboard", "ROG AZOTH X", "keyboard", 34, null, "蓝牙");
        Add("theme-mouse", "Razer Viper V3 Pro", "mouse", 86, false, "2.4G");
        Add("theme-headset", "Razer BlackShark V3 Pro", "headset", 17, true, "USB");
        Add("theme-other", "备用设备", "other", null, null, "待确认");
        controller.DpiTarget = new DeviceTarget("theme-mouse", "Razer Viper V3 Pro", "mouse", true, Reader: "RazerFeature");
        var now = DateTimeOffset.Now;
        for (var i = 0; i < 97; i++)
            controller.Usage.Record("theme-keyboard", "ROG AZOTH X", "keyboard",
                92 - i * 3 / 4 + (i >= 49 ? 14 : i >= 42 ? (i - 42) * 2 : 0),
                i is >= 42 and <= 49, now.AddMinutes((i - 97) * 5));

        var details = new DetailWindow(controller);
        details.Update(controller.States, false, "暂无错误");
        Capture("devices", details, 640, 558);
        var detailRoot = (FrameworkElement)details.Content;
        var gauges = Descendants(detailRoot).OfType<TextBlock>().ToArray();
        foreach (var (value, color) in new[] { ("34%", UiTheme.WarnText), ("86%", UiTheme.Text), ("17%", UiTheme.DangerText), ("--", UiTheme.Text2) })
            Require(gauges.Any(t => AutomationProperties.GetName(t) == value && t.Foreground is SolidColorBrush brush && brush.Color == color.Color), $"Wrong battery color for {value}.");
        Require(gauges.Any(t => t.Text == "充电未知" && t.Foreground is SolidColorBrush brush && brush.Color == UiTheme.Text2.Color), "Charging state took the battery color.");

        var stats = new BatteryStatsWindow(controller);
        Capture("stats", stats, 960, 836);
        Capture("stats-narrow", stats, 640, 836);
        var statsRoot = (FrameworkElement)stats.Content;
        Click(statsRoot, "7 天"); Click(statsRoot, "30 天"); Click(statsRoot, "24 小时");
        var other = Descendants(statsRoot).OfType<Button>().Single(b => Equals(b.ToolTip, "备用设备"));
        other.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Capture("stats-empty", stats, 640, 660);

        var settings = new SettingsWindow(controller);
        Capture("settings", settings, 640, 900);
        var settingsRoot = (FrameworkElement)settings.Content;
        var combo = Descendants(settingsRoot).OfType<ComboBox>().First();
        combo.IsDropDownOpen = true;
        Pump();
        Require(combo.Template.FindName("PART_Popup", combo) is System.Windows.Controls.Primitives.Popup { IsOpen: true },
            "The dropdown did not open.");
        combo.IsDropDownOpen = false;
        var before = UiTheme.Window.Color;
        Click(settingsRoot, mode == "dark" ? "浅色" : "深色");
        Require(before != UiTheme.Window.Color && ((SolidColorBrush)((Border)detailRoot).Background).Color == UiTheme.Window.Color,
            "Live theme did not update the already constructed windows.");
        Click(settingsRoot, "跟随系统");
        Require(UiTheme.Mode == "system", "System mode did not select.");
        var systemBackground = new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Background);
        Require((UiTheme.Window.Color.R < 128) == (systemBackground.R < 128), "The selected theme did not match Windows.");
        Click(settingsRoot, mode == "dark" ? "深色" : "浅色");
        Require(File.ReadAllText(Path.Combine(folder, "data", "ui-theme")) == mode, "Theme was not persisted.");

        if (mode == "light")
        {
            foreach (var (fg, bg, min) in new[]
            {
                (UiTheme.Text, UiTheme.Surface, 4.5), (UiTheme.Text2, UiTheme.Surface, 4.5),
                (UiTheme.Text2, UiTheme.List, 4.5), (UiTheme.Text2, UiTheme.MuteTint, 4.5),
                (UiTheme.OkLabel, UiTheme.OkTint, 4.5), (UiTheme.WarnText, UiTheme.WarnTint, 4.5),
                (UiTheme.DangerText, UiTheme.DangerTint, 4.5), (UiTheme.Action, UiTheme.Bar, 4.5),
                (UiTheme.CheckMark, UiTheme.CheckFill, 3), (UiTheme.ActionIcon, UiTheme.Surface, 3),
                (UiTheme.ControlLine, UiTheme.Surface, 3)
            })
            {
                var contrast = (Math.Max(Luminance(fg.Color), Luminance(bg.Color)) + .05) /
                    (Math.Min(Luminance(fg.Color), Luminance(bg.Color)) + .05);
                Require(contrast >= min, $"Contrast {fg.Color} / {bg.Color}: {contrast:0.00}; required {min:0.0}.");
                Console.WriteLine($"Contrast {fg.Color} / {bg.Color}: {contrast:0.00}:1");
            }
            foreach (var stop in UiTheme.LightThumb.GradientStops)
            {
                var contrast = (Luminance(stop.Color) + .05) / (Luminance(UiTheme.ThumbIcon.Color) + .05);
                Require(contrast >= 3, $"Thumbnail icon contrast {contrast:0.00} is below 3:1.");
            }
        }
        settings.Hide(); stats.Hide(); details.Hide();
        Console.WriteLine($"{mode}: cold start, pages, theme persistence, 640-DIP layout and controls passed.");
        return 0;

        void Capture(string name, Window window, double width, double height)
        {
            window.Width = width; window.Height = height;
            window.ShowInTaskbar = false; window.ShowActivated = false;
            if (!window.IsVisible)
            {
                var firstFrame = false;
                window.ContentRendered += (_, _) =>
                {
                    firstFrame = true;
                    Require(((SolidColorBrush)((Border)window.Content).Background).Color == UiTheme.Window.Color,
                        $"{name}: wrong theme on the first rendered frame.");
                };
                window.Show();
                Pump();
                Require(firstFrame, $"{name}: no first rendered frame.");
            }
            Pump();
            var root = (FrameworkElement)window.Content;
            Require(Math.Abs(window.ActualWidth - width) < 1, $"{name}: expected width {width}, got {window.ActualWidth}.");
            Require(Descendants(root).OfType<ScrollViewer>().All(s => s.ScrollableWidth < 1), $"{name}: horizontal overflow.");
            foreach (var bar in Descendants(root).OfType<System.Windows.Controls.Primitives.ScrollBar>()
                .Where(b => b.IsVisible && b.Orientation == Orientation.Vertical))
                Require(bar.ActualWidth <= 8.5,
                    $"{name}: scrollbar {bar.Name} is {bar.ActualWidth} DIP (Width: {bar.Width}, MaxWidth: {bar.MaxWidth}).");
            Require(((SolidColorBrush)((Border)root).Background).Color == UiTheme.Window.Color, $"{name}: wrong initial theme.");
            var bitmap = new RenderTargetBitmap((int)width, (int)height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(folder, $"{mode}-{name}.png"));
            encoder.Save(file);
        }

        static void Click(FrameworkElement root, string text)
        {
            Descendants(root).OfType<Button>()
                .Single(b => b.Content is TextBlock label && label.Text == text)
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
        }

        static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        static void Require(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(message);
        }
        static double Luminance(Color color)
        {
            static double Linear(byte value)
            {
                var s = value / 255d;
                return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
            }
            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        var repoRoot = Directory.GetCurrentDirectory();
        if (args is ["--themes", var folder, var mode])
            return CheckTheme(folder, mode);
        if (args is ["--detail-caption"])
            return CheckWindowCaptions();
        if (args.Length >= 2 && args[0] == "--images")
        {
            var images = new OfficialProductImages(repoRoot, new Diagnostics(repoRoot));
            foreach (var name in args.Skip(1))
            {
                try
                {
                    var options = images.GetOptionsAsync(name).GetAwaiter().GetResult();
                    Console.WriteLine(name + ":");
                    foreach (var option in options)
                        Console.WriteLine($"  {option.Id} | {option.Label} | {option.FilePath ?? "-"}");
                }
                catch (Exception ex) { Console.WriteLine($"{name}: FAIL {ex.GetType().Name}: {ex.Message}"); }
            }
            return 0;
        }
        if (args.Length >= 3 && args[0] == "--appearance")
        {
            var name = args[1];
            var images = new OfficialProductImages(repoRoot, new Diagnostics(repoRoot));
            var state = new BatteryState("preview", name, name, DeviceCatalog.Kind(name));
            var window = new AppearanceWindow(state, "auto",
                () => images.GetOptionsAsync(name), _ => false, file => images.ImportAsync(name, file))
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -3000, Top = -3000, ShowInTaskbar = false, ShowActivated = false
            };
            window.Show();
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer(TimeSpan.FromSeconds(15), DispatcherPriority.Background,
                (_, _) => frame.Continue = false, Dispatcher.CurrentDispatcher);
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            var root = (FrameworkElement)window.Content;
            root.Measure(new Size(window.Width, window.Height));
            root.Arrange(new Rect(0, 0, window.Width, window.Height));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)window.Width, (int)window.Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(args[2])) encoder.Save(file);
            window.Close();
            Console.WriteLine("saved " + args[2]);
            return 0;
        }
        var output = Path.Combine(repoRoot, "ui-output");
        Directory.CreateDirectory(output);
        var checkRoot = Path.Combine(Path.GetTempPath(), "PeriDock-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(checkRoot);
        var controller = new Controller(checkRoot, new Diagnostics(checkRoot));
        using var snapshot = JsonDocument.Parse(File.ReadAllText(args.FirstOrDefault() ?? Path.Combine(repoRoot, "data", "status.json")));
        foreach (var value in snapshot.RootElement.EnumerateArray())
        {
            var id = value.GetProperty("Id").GetString()!;
            var state = controller.States.FirstOrDefault(s => s.Id == id);
            if (state is null)
            {
                controller.States.Add(new BatteryState(id,
                    value.TryGetProperty("Name", out var name) ? name.GetString()! : id,
                    value.TryGetProperty("ShortName", out var shortName) ? shortName.GetString()! : id,
                    value.TryGetProperty("Kind", out var kind) ? kind.GetString() : null));
                state = controller.States[^1];
            }
            int? Number(string key) => value.GetProperty(key).ValueKind == JsonValueKind.Null ? null : value.GetProperty(key).GetInt32();
            var charging = value.GetProperty("Charging");
            state.Apply(new Reading(Number("Percent"), charging.ValueKind == JsonValueKind.Null ? null : charging.GetBoolean(),
                Number("DpiX"), Number("DpiY"), value.GetProperty("Source").GetString()!,
                value.GetProperty("Status").GetString()!,
                value.TryGetProperty("Cached", out var cached) && cached.GetBoolean(),
                value.TryGetProperty("Connection", out var connection) ? connection.GetString()! : "待确认",
                value.TryGetProperty("Connected", out var connected) && connected.ValueKind != JsonValueKind.Null ? connected.GetBoolean() : null,
                value.TryGetProperty("ChargingNote", out var note) ? note.GetString() : null), DateTimeOffset.Now);
        }
        var fixtureMouse = controller.States.FirstOrDefault(s => s.Kind == "mouse");
        if (fixtureMouse is not null)
            controller.DpiTarget = new DeviceTarget(fixtureMouse.Id, fixtureMouse.Name, fixtureMouse.Kind, true, Reader: "RazerFeature");
        var seedStart = DateTimeOffset.Now.AddHours(-8);
        for (var deviceIndex = 0; deviceIndex < controller.States.Count; deviceIndex++)
        {
            var state = controller.States[deviceIndex];
            for (var sample = 0; sample <= 96; sample++)
            {
                var charging = sample is >= 40 and <= 45;
                var percent = Math.Clamp(96 - sample / 6 - deviceIndex * 4 + (charging ? (sample - 40) * 2 : 0), 5, 100);
                controller.Usage.Record(state.Id, state.Name, state.Kind, percent, charging,
                    seedStart.AddMinutes(sample * 5));
            }
        }
        var failures = new List<string>();
        if (fixtureMouse is not null)
        {
            var alternate = new BatteryState("fixture-mouse-usb", fixtureMouse.Name, fixtureMouse.ShortName, fixtureMouse.Kind);
            controller.States.Add(alternate);
            controller.Usage.Record("fixture-mouse-old", fixtureMouse.Name, fixtureMouse.Kind, 90, false, DateTimeOffset.Now);
            var stats = new BatteryStatsWindow(controller);
            var root = (FrameworkElement)stats.Content;
            root.Measure(new Size(stats.Width, stats.Height));
            root.Arrange(new Rect(0, 0, stats.Width, stats.Height));
            Button[] Rows() => Descendants(root).OfType<Button>().Where(b => Equals(b.ToolTip, fixtureMouse.Name)).ToArray();
            var rows = Rows();
            if (rows.Length != 1)
                failures.Add($"stats: expected one row for {fixtureMouse.Name}, found {rows.Length}");
            else
            {
                rows[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                controller.States.Remove(alternate);
                var index = controller.States.IndexOf(fixtureMouse);
                controller.States.RemoveAt(index);
                stats.Update();
                if (Rows().Length != 1 || !Descendants(root).OfType<TextBlock>().Any(t => t.Text.Contains("离线 · 上次记录")))
                    failures.Add("stats: selected device must keep its timeline and show last recorded battery after disconnecting");
                controller.States.Insert(index, fixtureMouse);
            }
        }
        var windows = new List<(string Name, Window Window)>();
        void AddWindows(string suffix)
        {
            var details = new DetailWindow(controller);
            details.Update(controller.States, false, "暂无错误");
            windows.Add(("PeriDock-details" + suffix, details));
            var popover = new Popover(controller);
            popover.Update(controller.States, false);
            windows.Add(("PeriDock-popover" + suffix, popover));
            var dock = new DockWindow(controller);
            dock.Update(controller.States);
            windows.Add(("PeriDock-dock" + suffix, dock));
            var stats = new BatteryStatsWindow(controller);
            stats.Update();
            windows.Add(("PeriDock-stats" + suffix, stats));
        }
        AddWindows("");
        var settings = new SettingsWindow(controller);
        settings.Update();
        windows.Add(("PeriDock-settings", settings));
        controller.States[0].Apply(new Reading(40, true, null, null, "ROG HID", "已连接",
            Connection: "蓝牙", Connected: true), DateTimeOffset.Now);
        controller.States[1].Apply(new Reading(50, false, 1600, 1600, "Razer HID", "已连接",
            Connection: "USB", Connected: true), DateTimeOffset.Now);
        controller.States[2].Apply(new Reading(60, true, null, null, "BlackShark HID", "多路连接",
            Connection: "USB + 2.4G + 蓝牙", Connected: true), DateTimeOffset.Now);
        AddWindows("-multi-test");
        foreach (var state in controller.States)
            state.Apply(new Reading(100, false, 1600, 1600, state.Source, "已连接",
                Connection: state.Connection, Connected: true), DateTimeOffset.Now);
        AddWindows("-full-test");
        foreach (var state in controller.States)
            state.Apply(new Reading(null, null, null, null, state.Source, "未连接",
                Connection: "未连接", Connected: false), DateTimeOffset.Now);
        AddWindows("-offline-test");
        foreach (var (name, window) in windows)
        {
            var root = (FrameworkElement)window.Content;
            void Layout(double width, double height)
            {
                root.Measure(new Size(width, height));
                root.Arrange(new Rect(0, 0, width, height));
                root.UpdateLayout();
            }
            Layout(window.Width, window.Height);
            if (window is Popover && root is Border frame && frame.Child is FrameworkElement panel &&
                panel.DesiredSize.Height + frame.Padding.Top + frame.Padding.Bottom +
                frame.BorderThickness.Top + frame.BorderThickness.Bottom > window.Height + 0.5)
                failures.Add($"{name}: content is clipped by the fixed window height");
            foreach (var text in Descendants(root).OfType<TextBlock>())
            {
                if (text.Visibility != Visibility.Visible || string.IsNullOrEmpty(text.Text)) continue;
                var bounds = text.TransformToAncestor(root).TransformBounds(new Rect(text.RenderSize));
                var viewport = new Rect(0, 0, window.Width, window.Height);
                for (var parent = VisualTreeHelper.GetParent(text); parent is not null && parent != root; parent = VisualTreeHelper.GetParent(parent))
                {
                    if (parent is not ScrollContentPresenter presenter) continue;
                    var clip = presenter.TransformToAncestor(root).TransformBounds(new Rect(presenter.RenderSize));
                    viewport.Intersect(new Rect(0, clip.Top, window.Width, clip.Height));
                }
                if (viewport.IsEmpty) continue;
                if (viewport.Height < window.Height)
                {
                    if (bounds.Bottom <= viewport.Top || bounds.Top >= viewport.Bottom) continue;
                    bounds.Intersect(new Rect(bounds.Left, viewport.Top, bounds.Width, viewport.Height));
                }
                if (bounds.Left < -0.5 || bounds.Top < -0.5 ||
                    bounds.Right > window.Width + 0.5 || bounds.Bottom > window.Height + 0.5)
                    failures.Add($"{name}: text outside window: {text.Text}; {bounds}");
                for (var parent = VisualTreeHelper.GetParent(text); parent is not null && parent != root; parent = VisualTreeHelper.GetParent(parent))
                {
                    if (parent is not FrameworkElement element || element is not Border && element is not StackPanel) continue;
                    var local = text.TransformToAncestor(element).TransformBounds(new Rect(text.RenderSize));
                    if (local.Bottom > element.ActualHeight + 0.5)
                        failures.Add($"{name}: text overflows {element.GetType().Name}: {text.Text}");
                }
            }
            if (window is DetailWindow)
            {
                Layout(window.MinWidth, window.MinHeight);
                foreach (var grid in Descendants(root).OfType<Grid>().Where(g => g.RowDefinitions.Count > 1))
                foreach (var child in grid.Children.OfType<StackPanel>())
                {
                    var row = Grid.GetRow(child);
                    var top = grid.RowDefinitions.Take(row).Sum(r => r.ActualHeight);
                    var bounds = child.TransformToAncestor(grid).TransformBounds(new Rect(child.RenderSize));
                    if (bounds.Top < top - 0.5 || bounds.Bottom > top + grid.RowDefinitions[row].ActualHeight + 0.5)
                        failures.Add($"{name}: content overlaps another row at minimum window size");
                }
                Layout(window.Width, window.Height);
            }
            foreach (var dpi in new[] { 96d, 144d, 192d })
            {
                var bitmap = new RenderTargetBitmap((int)(window.Width * dpi / 96), (int)(window.Height * dpi / 96), dpi, dpi, PixelFormats.Pbgra32);
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    dc.DrawRectangle(window.Background, null, new Rect(0, 0, window.Width, window.Height));
                    dc.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, window.Width, window.Height));
                }
                bitmap.Render(visual);
                var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
                bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
                if (pixels.Count(b => b != 0) < pixels.Length / 4) failures.Add(name + ": blank rendering");
                var centerOffset = ((bitmap.PixelHeight / 2) * bitmap.PixelWidth + 4) * 4;
                if (pixels[centerOffset] > 90 || pixels[centerOffset + 1] > 90 || pixels[centerOffset + 2] > 90)
                    failures.Add(name + ": unexpected light window surface");
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create(Path.Combine(output, $"{name}-{(int)(dpi / 96 * 100)}.png"));
                encoder.Save(file);
            }
            Console.WriteLine($"{name}: rendered at 100%, 150%, 200%");
        }
        foreach (var failure in failures) Console.WriteLine("FAIL " + failure);
        Console.WriteLine(failures.Count == 0 ? "PASS window text bounds and nonblank DPI renders" : $"FAIL {failures.Count} layout checks");
        Directory.Delete(checkRoot, true);
        return failures.Count == 0 ? 0 : 1;
    }

    static int CheckWindowCaptions()
    {
        var root = Path.Combine(Path.GetTempPath(), "PeriDock-ui-" + Guid.NewGuid().ToString("N"));
        var controller = new Controller(root, new Diagnostics(root));
        var failures = 0;
        foreach (var window in new Window[]
        {
            new DetailWindow(controller), new BatteryStatsWindow(controller), new SettingsWindow(controller), new Popover(controller)
        })
        {
            failures += CheckWindowCaption(window);
        }
        return failures == 0 ? 0 : 1;
    }

    static int CheckWindowCaption(Window window)
    {
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
        window.UpdateLayout();
        var handle = new WindowInteropHelper(window).Handle;
        var failures = 0;

        void Check(string label, Point screen, int expected)
        {
            const uint wmNcHitTest = 0x84;
            var position = ((int)Math.Round(screen.Y) << 16) | ((int)Math.Round(screen.X) & 0xffff);
            var actual = SendMessage(handle, wmNcHitTest, 0, position);
            if (actual != expected) failures++;
            Console.WriteLine($"{(actual == expected ? "PASS" : "FAIL")} {window.GetType().Name}: {label}: expected {expected}, got {actual}");
        }

        const int client = 1, caption = 2, resizeLeft = 10;
        Check("blank title area drags", window.PointToScreen(new Point(400, 32)), caption);
        Check("content is still clickable", window.PointToScreen(new Point(400, 80)), client);
        if (window is Popover)
            Check("left edge stays fixed", window.PointToScreen(new Point(2, 100)), client);
        else
            Check("left edge still resizes", window.PointToScreen(new Point(2, 100)), resizeLeft);
        var buttonNames = window switch
        {
            DetailWindow => new[] { "最小化", "最大化", "关闭" },
            Popover => new[] { "刷新" },
            _ => new[] { "关闭" }
        };
        foreach (var name in buttonNames)
        {
            var button = Descendants(window).OfType<Button>().Single(b => AutomationProperties.GetName(b) == name);
            Check($"{name} button is still clickable",
                button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2)), client);
        }
        window.Hide();
        return failures;
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }
}
