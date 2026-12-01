using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Windows.UI.ViewManagement;

namespace PeriDock;

internal static class UiTheme
{
    internal const double CardRadius = 12, ControlRadius = 8;
    internal const double S1 = 4, S2 = 8, S3 = 12, S4 = 16, S5 = 24, S6 = 32;
    internal const double Display = 22, Title = 13.5, Body = 13, Meta = 11.5, Micro = 10.5;
    internal static readonly FontFamily Font = new("Segoe UI Variable, Segoe UI, PingFang SC, Microsoft YaHei");
    internal static readonly ResourceDictionary Brushes = new();
    static readonly List<(DependencyObject Source, Color Dark, Color Light)> palette = [];

    internal static readonly SolidColorBrush Window = Token("Window", "#0B0D10", "#FFFFFF");
    internal static readonly SolidColorBrush Summary = Token("Summary", "#0E1115", "#FFFFFF");
    internal static readonly SolidColorBrush List = Token("List", "#0B0D10", "#F5F6F8");
    internal static readonly SolidColorBrush Bar = Token("Bar", "#0B0D10", "#FFFFFF");
    internal static readonly SolidColorBrush Surface = Token("Surface", "#14171C", "#FFFFFF");
    internal static readonly SolidColorBrush Surface2 = Token("Surface2", "#1A1E24", "#F1F3F6");
    internal static readonly SolidColorBrush Track = Token("Track", "#22262D", "#E7EAEF");
    internal static readonly SolidColorBrush Line = Token("Line", "#11FFFFFF", "#E6E9ED");
    internal static readonly SolidColorBrush LineStrong = Token("LineStrong", "#1FFFFFFF", "#D5DAE1");
    internal static readonly SolidColorBrush Text = Token("Text", "#EDF0F5", "#10141A");
    internal static readonly SolidColorBrush Text2 = Token("Text2", "#8B93A0", "#5D6673");
    internal static readonly SolidColorBrush Text3 = Token("Text3", "#6B7280", "#8A929E");

    internal static readonly SolidColorBrush OkFill = Token("OkFill", "#34D399", "#10B981");
    internal static readonly SolidColorBrush OkText = Token("OkText", "#34D399", "#0B8A5F");
    internal static readonly SolidColorBrush WarnFill = Token("WarnFill", "#F5A524", "#F0A020");
    internal static readonly SolidColorBrush WarnText = Token("WarnText", "#F5A524", "#A85D06");
    internal static readonly SolidColorBrush DangerFill = Token("DangerFill", "#F46A6A", "#EF4444");
    internal static readonly SolidColorBrush DangerText = Token("DangerText", "#F46A6A", "#C0392B");
    internal static readonly SolidColorBrush MuteText = Token("MuteText", "#8B93A0", "#8A929E");
    internal static readonly SolidColorBrush OkTint = Token("OkTint", "#1A34D399", "#ECFDF5");
    internal static readonly SolidColorBrush OkBorder = Token("OkBorder", "#3834D399", "#CBEEE0");
    internal static readonly SolidColorBrush WarnTint = Token("WarnTint", "#1AF5A524", "#FFF8EB");
    internal static readonly SolidColorBrush WarnBorder = Token("WarnBorder", "#3DF5A524", "#F5DFB8");
    internal static readonly SolidColorBrush DangerTint = Token("DangerTint", "#1AF46A6A", "#FEF2F2");
    internal static readonly SolidColorBrush DangerBorder = Token("DangerBorder", "#3DF46A6A", "#F7D4D4");
    internal static readonly SolidColorBrush MuteTint = Token("MuteTint", "#0BFFFFFF", "#F3F5F7");
    internal static readonly SolidColorBrush MuteBorder = Token("MuteBorder", "#17FFFFFF", "#E1E5EA");
    internal static readonly SolidColorBrush WarnCardLine = Token("WarnCardLine", "#33F5A524", "#F3DFBE");
    internal static readonly SolidColorBrush ThumbBorder = Token("ThumbBorder", "#12FFFFFF", "#E1E5EA");
    internal static readonly SolidColorBrush ThumbForeground = Token("ThumbForeground", "#6C7583", "#98A1AE");
    internal static readonly SolidColorBrush Action = Token("Action", "#98A1AE", "#5D6673");
    internal static readonly SolidColorBrush ActionIcon = Token("ActionIcon", "#7D8695", "#7A8494");
    internal static readonly SolidColorBrush ActionStrong = Token("ActionStrong", "#CBD2DB", "#10141A");
    internal static readonly SolidColorBrush Caption = Token("Caption", "#7C8593", "#8A929E");

    // The reference palette stays intact. Small text and interactive outlines use accessible variants.
    internal static readonly SolidColorBrush OkLabel = Token("OkLabel", "#34D399", "#08734E");
    internal static readonly SolidColorBrush ThumbIcon = Token("ThumbIcon", "#6C7583", "#7A8494");
    internal static readonly SolidColorBrush ControlLine = Token("ControlLine", "#6B7280", "#858E9B");
    internal static readonly SolidColorBrush CheckMark = Token("CheckMark", "#FFFFFF", "#FFFFFF");
    internal static readonly SolidColorBrush CheckFill = Token("CheckFill", "#08734E", "#08734E");
    internal static readonly LinearGradientBrush Area = new() { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
    internal static readonly LinearGradientBrush WarningCard = new() { StartPoint = new Point(0, .5), EndPoint = new Point(1, .5) };
    internal static readonly RadialGradientBrush DarkThumb = new()
    {
        Center = new Point(.3, .2), GradientOrigin = new Point(.3, .2), RadiusX = .8, RadiusY = .95,
        GradientStops = [new(Parse("#1E232A"), 0), new(Parse("#101317"), 1)]
    };
    internal static readonly LinearGradientBrush LightThumb = new(Parse("#F6F8FA"), Parse("#EDF0F4"), 90);
    internal static readonly DrawingBrush Thumbnail = new(new GeometryDrawing(DarkThumb, null, new RectangleGeometry(new Rect(0, 0, 1, 1))));
    internal static readonly DropShadowEffect CardShadow = new() { BlurRadius = 3, ShadowDepth = 1, Color = Parse("#101828"), Opacity = 0 };
    internal static readonly DropShadowEffect OkGlow = new() { BlurRadius = 10, ShadowDepth = 0 };
    internal static readonly DropShadowEffect WarnGlow = new() { BlurRadius = 10, ShadowDepth = 0 };
    internal static string Mode { get; private set; } = "system";
    static string? path;
    static UISettings? system;
    static Dispatcher? dispatcher;

    static UiTheme()
    {
        // WPF freezes theme resources when it can. Bind the mutable resources so existing visuals stay live.
        foreach (var brush in new Brush[] { Thumbnail, Area, WarningCard })
            BindingOperations.SetBinding(brush, Brush.OpacityProperty, new Binding { Source = 1d });
        foreach (var effect in new[] { CardShadow, OkGlow, WarnGlow })
            BindingOperations.SetBinding(effect, DropShadowEffect.BlurRadiusProperty, new Binding { Source = effect.BlurRadius });
        Apply(dark: true);
    }

    internal static void Initialize(string root)
    {
        path = Path.Combine(root, "data", "ui-theme");
        try
        {
            var saved = File.Exists(path) ? File.ReadAllText(path).Trim() : "system";
            Mode = saved is "dark" or "light" ? saved : "system";
        }
        catch (IOException) { Mode = "system"; }
        catch (UnauthorizedAccessException) { Mode = "system"; }

        if (system is null)
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            system = new UISettings();
            system.ColorValuesChanged += (_, _) => dispatcher.BeginInvoke(() =>
            {
                if (Mode == "system") Apply(ResolveDark());
            });
        }
        Apply(ResolveDark());
    }

    internal static bool SetMode(string mode)
    {
        Mode = mode;
        Apply(ResolveDark());
        if (path is null) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", mode);
            File.Move(path + ".tmp", path, true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    static bool ResolveDark() => Mode switch
    {
        "dark" => true,
        "light" => false,
        _ => system is null || system.GetColorValue(UIColorType.Background).R < 128
    };

    static void Apply(bool dark)
    {
        foreach (var (source, night, day) in palette) source.SetValue(ColorSource.ValueProperty, dark ? night : day);
        ((GeometryDrawing)Thumbnail.Drawing).Brush = dark ? DarkThumb : LightThumb;
        // The dark start stop is the reference amber tint composited onto the opaque surface.
        WarningCard.GradientStops = [new(Parse(dark ? "#201F1C" : "#FFFBF2"), 0), new(Surface.Color, .42)];
        var ok = OkFill.Color;
        Area.GradientStops = [new(Color.FromArgb(20, ok.R, ok.G, ok.B), 0), new(Color.FromArgb(0, ok.R, ok.G, ok.B), 1)];
        CardShadow.Opacity = dark ? 0 : .07;
        OkGlow.Color = ok; OkGlow.Opacity = dark ? .32 : 0;
        WarnGlow.Color = WarnFill.Color; WarnGlow.Opacity = dark ? .28 : 0;
    }

    static Color Parse(string color) => (Color)ColorConverter.ConvertFromString(color);

    static SolidColorBrush Token(string name, string dark, string light)
    {
        var night = Parse(dark);
        var source = new ColorSource();
        source.SetValue(ColorSource.ValueProperty, night);
        var brush = new SolidColorBrush();
        BindingOperations.SetBinding(brush, SolidColorBrush.ColorProperty, new Binding("Value") { Source = source });
        palette.Add((source, night, Parse(light)));
        Brushes.Add("Ui" + name, brush);
        return brush;
    }

    sealed class ColorSource : DependencyObject
    {
        internal static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(Color), typeof(ColorSource));

        public Color Value => (Color)GetValue(ValueProperty);
    }
}
