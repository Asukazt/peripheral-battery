using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Ellipse = System.Windows.Shapes.Ellipse;
using System.Xml.Linq;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace PeriDock;

internal static class Visuals
{
    internal const double TitleBarHeight = 50;
    internal static readonly Brush Ink = UiTheme.Text;
    internal static readonly Brush Muted = UiTheme.Text2;
    internal static readonly Brush Green = UiTheme.OkFill;
    internal static readonly Brush Amber = UiTheme.WarnFill;
    internal static readonly Brush Line = UiTheme.Line;
    internal static readonly Brush Surface = UiTheme.Surface;
    internal static readonly Brush Header = UiTheme.Surface2;
    static readonly Dictionary<string, (long Stamp, ImageSource Source)> ProductSources = [];
    static readonly ResourceDictionary Controls = new() { Source = new Uri("/PeriDock;component/UiControls.xaml", UriKind.Relative) };

    internal static DrawingImage IconSource(string name, Brush brush)
    {
        var xml = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "assets", "icons", name + ".svg"));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
        var pen = new Pen(brush, 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        foreach (var e in xml.Root!.Elements())
        {
            double A(string key, double fallback = 0) => double.TryParse(e.Attribute(key)?.Value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var v) ? v : fallback;
            Geometry? geometry = e.Name.LocalName switch
            {
                "path" => Geometry.Parse(e.Attribute("d")!.Value),
                "rect" => new RectangleGeometry(new Rect(A("x"), A("y"), A("width"), A("height")), A("rx"), A("rx")),
                "circle" => new EllipseGeometry(new Point(A("cx"), A("cy")), A("r"), A("r")),
                "line" => new LineGeometry(new Point(A("x1"), A("y1")), new Point(A("x2"), A("y2"))),
                "polyline" or "polygon" => Geometry.Parse("M" + e.Attribute("points")!.Value + (e.Name.LocalName == "polygon" ? " Z" : "")),
                _ => null
            };
            if (geometry is not null) group.Children.Add(new GeometryDrawing(null, pen, geometry));
        }
        return new DrawingImage(group);
    }

    internal static Image Icon(string name, double size = 18, Brush? brush = null)
        => new() { Source = IconSource(name, brush ?? Ink), Width = size, Height = size, Stretch = Stretch.Uniform };

    internal static Border WindowFrame(Window window)
    {
        window.WindowStyle = WindowStyle.None;
        window.AllowsTransparency = true;
        window.Background = Brushes.Transparent;
        window.Foreground = Ink;
        window.FontFamily = UiTheme.Font;
        window.FontSize = UiTheme.Body;
        window.UseLayoutRounding = true;
        window.Resources.MergedDictionaries.Add(UiTheme.Brushes);
        window.Resources.MergedDictionaries.Add(Controls);
        var frame = new Border
        {
            Background = UiTheme.Window, BorderBrush = UiTheme.LineStrong,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(UiTheme.CardRadius)
        };
        window.Content = frame;
        return frame;
    }

    internal static void EnableTitleBar(Window window, UIElement buttons)
    {
        double resizeBorder = window.ResizeMode == ResizeMode.NoResize ? 0 : 5;
        WindowChrome.SetWindowChrome(window, new WindowChrome
        {
            CaptionHeight = TitleBarHeight - resizeBorder, CornerRadius = new CornerRadius(UiTheme.CardRadius),
            GlassFrameThickness = new Thickness(0), ResizeBorderThickness = new Thickness(resizeBorder)
        });
        WindowChrome.SetIsHitTestVisibleInChrome(buttons, true);
    }

    internal static Image Product(BatteryState state, double width, double height)
    {
        var image = new Image { Width = width, Height = height, Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
        UpdateProduct(image, state);
        return image;
    }

    internal static void UpdateProduct(Image image, BatteryState state)
    {
        var key = state.GenericImage ? "generic:" + state.Kind : state.ProductImagePath ?? "kind:" + state.Kind;
        var stamp = 0L;
        try { if (!state.GenericImage && state.ProductImagePath is not null) stamp = File.GetLastWriteTimeUtc(state.ProductImagePath).Ticks; }
        catch { }
        if (!ProductSources.TryGetValue(key, out var cached) || cached.Stamp != stamp)
        {
            ImageSource? source = null;
            if (!state.GenericImage && state.ProductImagePath is not null)
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(state.ProductImagePath);
                    bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bitmap.DecodePixelWidth = 512;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    source = bitmap;
                }
                catch { }
            }
            source ??= state.GenericImage ? IconSource(state.Kind switch
            {
                "mouse" => "mouse", "keyboard" => "keyboard", "headset" => "headphones", _ => "battery-full"
            }, UiTheme.ThumbIcon) : DefaultProduct(state.Kind);
            ProductSources[key] = (stamp, source);
        }
        image.Source = ProductSources[key].Source;
        AutomationProperties.SetName(image, state.Name + " 产品图");
    }

    static ImageSource DefaultProduct(string kind)
    {
        if (kind is "keyboard" or "mouse" or "headset")
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "assets", kind + "-display.png"));
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch { }
        }
        return IconSource(kind switch
        {
            "mouse" => "mouse", "keyboard" => "keyboard", "headset" => "headphones", _ => "battery-full"
        }, UiTheme.ThumbIcon);
    }

    internal static Button ProductChoice(BatteryState state, Image image, Action choose)
    {
        var button = new Button
        {
            Content = image, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            Padding = new Thickness(0), Cursor = Cursors.Hand, ToolTip = "更换颜色/外观", Template = ButtonTemplate
        };
        AutomationProperties.SetName(button, state.Name + " 更换颜色/外观");
        button.Click += (_, e) => { choose(); e.Handled = true; };
        return button;
    }

    internal static StackPanel Brand()
    {
        var brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        brand.Children.Add(new Image
        {
            Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "assets", "peridock.png"))),
            Width = 20, Height = 20
        });
        var text = Text(Program.AppName, UiTheme.Title, Ink, FontWeights.SemiBold);
        text.Margin = new Thickness(UiTheme.S2, 0, 0, 0);
        brand.Children.Add(text);
        return brand;
    }

    internal static Ellipse Dot(double size = 10) => new()
    {
        Width = size, Height = size, Fill = Muted, VerticalAlignment = VerticalAlignment.Center
    };

    internal static Brush StateBrush(BatteryState state) => state.IsStale(DateTimeOffset.UtcNow) ? Muted :
        state.Charging == true || state.IsLow ? Amber : Green;

    internal static string StateText(BatteryState state) => state.IsStale(DateTimeOffset.UtcNow)
        ? state.Cached ? "缓存" : state.Connected == false ? "未连接" : "未更新"
        : state.Charging == true ? "充电中" : state.Charging == false ? "正常" : "充电未知";

    internal static string ProductName(string id) => id switch
    {
        "keyboard" => "华硕 ROG 夜魔 X",
        "mouse" => "雷蛇毒蝰 V3 Pro",
        _ => "雷蛇旋风黑鲨 V3 Pro"
    };

    internal static System.Drawing.Rectangle PhysicalBounds(Window window)
    {
        var topLeft = window.PointToScreen(new Point(0, 0));
        var bottomRight = window.PointToScreen(new Point(window.ActualWidth, window.ActualHeight));
        return System.Drawing.Rectangle.FromLTRB((int)topLeft.X, (int)topLeft.Y, (int)bottomRight.X, (int)bottomRight.Y);
    }

    internal static readonly ControlTemplate ButtonTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="frame" Background="{TemplateBinding Background}" CornerRadius="7"
                  BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
            <ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                              VerticalAlignment="Center" RecognizesAccessKey="True"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="frame" Property="Background" Value="{DynamicResource UiSurface2}"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="frame" Property="BorderBrush" Value="{DynamicResource UiOkLabel}"/><Setter TargetName="frame" Property="BorderThickness" Value="1"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    internal static TextBlock Text(string text, double size = 14, Brush? brush = null, FontWeight? weight = null)
        => new()
        {
            Text = text, FontSize = size, Foreground = brush ?? Ink, FontWeight = weight ?? FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
        };

    internal static Button Command(string icon, string title, Action action, bool iconOnly = false, bool primary = false)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(Icon(icon, 14, iconOnly ? Muted : UiTheme.ActionIcon));
        if (!iconOnly)
        {
            var label = Text(title, 12, primary ? UiTheme.ActionStrong : UiTheme.Action,
                primary ? FontWeights.Medium : FontWeights.Normal);
            label.Margin = new Thickness(6, 0, 0, 0);
            content.Children.Add(label);
        }
        var button = new Button
        {
            Content = content, ToolTip = title, Background = Brushes.Transparent,
            BorderThickness = new Thickness(0), Padding = new Thickness(10, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand, MinWidth = 30, Height = 30,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Template = ButtonTemplate, FocusVisualStyle = null
        };
        System.Windows.Automation.AutomationProperties.SetName(button, title);
        button.Click += (_, _) => action();
        return button;
    }

    internal static Border Card(UIElement content, Thickness padding) => new()
    {
        Child = content, Background = Surface, BorderBrush = Line, BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(UiTheme.CardRadius), Padding = padding, Effect = UiTheme.CardShadow
    };

    internal static TextBlock Numeric(string text, double size, Brush? brush = null, FontWeight? weight = null)
    {
        var label = Text(text, size, brush, weight);
        label.Typography.NumeralAlignment = FontNumeralAlignment.Tabular;
        return label;
    }

    internal static string DeviceKind(string kind) => kind switch
    {
        "keyboard" => "键盘", "mouse" => "鼠标", "headset" => "耳机", _ => "设备"
    };
}
