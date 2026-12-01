using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Ellipse = System.Windows.Shapes.Ellipse;
using static PeriDock.Visuals;
using Point = System.Windows.Point;

namespace PeriDock;

internal sealed class DeviceRow
{
    internal Grid Root { get; } = new();
    readonly TextBlock percent, status, updated, extra, batteryLabel, name;
    readonly System.Windows.Documents.Run reading = new();
    readonly System.Windows.Documents.Run unit = new() { FontSize = 12, FontWeight = FontWeights.SemiBold };
    readonly Image connectionIcon, image;
    readonly Border fill, card, batteryPill;
    readonly double barWidth;

    internal DeviceRow(BatteryState state, bool compact, Action<BatteryState>? choose = null)
    {
        barWidth = compact ? 174 : 208;
        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(barWidth) });
        card = Card(columns, new Thickness(18, 13, 18, 13));
        Root.Margin = new Thickness(0, 0, 0, 10);
        Root.Children.Add(card);
        image = Product(state, 46, 46);
        columns.Children.Add(new Border
        {
            Width = 56, Height = 56, VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(10),
            Background = UiTheme.Thumbnail, BorderBrush = UiTheme.ThumbBorder, BorderThickness = new Thickness(1),
            Child = choose is null ? image : ProductChoice(state, image, () => choose(state))
        });
        var labels = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(UiTheme.S4, 0, UiTheme.S4, 0)
        };
        Grid.SetColumn(labels, 1); columns.Children.Add(labels);
        name = Text(state.Name, UiTheme.Title, Ink, FontWeights.SemiBold);
        name.TextWrapping = TextWrapping.NoWrap;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        labels.Children.Add(name);
        var connection = new DockPanel { Margin = new Thickness(0, 5, 0, 0) };
        connectionIcon = Icon("ellipsis", 11, UiTheme.ActionIcon);
        connectionIcon.Margin = new Thickness(0, 0, 6, 0);
        connection.Children.Add(connectionIcon);
        extra = Text("", UiTheme.Meta, Muted);
        extra.TextWrapping = TextWrapping.NoWrap;
        extra.TextTrimming = TextTrimming.CharacterEllipsis;
        connection.Children.Add(extra); labels.Children.Add(connection);
        var battery = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(battery, 2); columns.Children.Add(battery);
        percent = Numeric("", UiTheme.Display, Ink, FontWeight.FromOpenTypeWeight(680));
        percent.Inlines.Add(reading);
        percent.Inlines.Add(unit);
        percent.TextAlignment = TextAlignment.Right;
        percent.TextWrapping = TextWrapping.NoWrap;
        battery.Children.Add(percent);
        var track = new Border
        {
            Background = UiTheme.Track, Height = 6, CornerRadius = new CornerRadius(3),
            Margin = new Thickness(0, 5, 0, 7)
        };
        fill = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3)
        };
        track.Child = fill; battery.Children.Add(track);
        var below = new DockPanel { LastChildFill = false };
        updated = Text("", UiTheme.Micro, Muted); below.Children.Add(updated);
        status = Text("", UiTheme.Micro, Muted);
        var statePill = Pill(status);
        DockPanel.SetDock(statePill, Dock.Right); below.Children.Add(statePill);
        batteryLabel = Text("", UiTheme.Micro);
        batteryPill = Pill(batteryLabel);
        batteryPill.Margin = new Thickness(0, 0, UiTheme.S1, 0);
        DockPanel.SetDock(batteryPill, Dock.Right); below.Children.Add(batteryPill);
        battery.Children.Add(below);
        Update(state);
    }

    static Border Pill(TextBlock label) => new()
    {
        Height = 18, Padding = new Thickness(7, 0, 7, 0), CornerRadius = new CornerRadius(9),
        Background = UiTheme.MuteTint, BorderBrush = UiTheme.MuteBorder, BorderThickness = new Thickness(1), Child = label
    };

    internal void Update(BatteryState state)
    {
        UpdateProduct(image, state);
        name.Text = state.Name; name.ToolTip = state.Name;
        var current = state.IsStale(DateTimeOffset.UtcNow) ? null : state.Percent;
        var (foreground, color, tint, border, label) = current switch
        {
            >= 50 => (Ink, UiTheme.OkFill, UiTheme.OkTint, UiTheme.OkBorder, "充足"),
            >= 20 => (UiTheme.WarnText, UiTheme.WarnFill, UiTheme.WarnTint, UiTheme.WarnBorder, "偏低"),
            >= 0 => (UiTheme.DangerText, UiTheme.DangerFill, UiTheme.DangerTint, UiTheme.DangerBorder, "过低"),
            _ => (Muted, UiTheme.MuteText, UiTheme.MuteTint, UiTheme.MuteBorder, "未知")
        };
        reading.Text = state.Percent?.ToString() ?? "--";
        unit.Text = state.Percent.HasValue ? "%" : "";
        System.Windows.Automation.AutomationProperties.SetName(percent, state.PercentText);
        percent.Foreground = foreground;
        fill.Width = barWidth * (state.Percent ?? 0) / 100d;
        fill.Background = color;
        fill.Effect = current is >= 50 ? UiTheme.OkGlow : current is >= 20 ? UiTheme.WarnGlow : null;
        card.Background = current is < 50 ? UiTheme.WarningCard : Surface;
        card.BorderBrush = current is < 50 ? UiTheme.WarnCardLine : Line;
        batteryPill.Background = tint;
        batteryPill.BorderBrush = border;
        batteryLabel.Text = label;
        batteryLabel.Foreground = current is >= 50 ? UiTheme.OkLabel : foreground;
        extra.Text = state.Connection + " · " + DeviceKind(state.Kind) +
            (state.Kind == "mouse" ? " · " + state.DpiText + (state.DpiText == "未知" ? " DPI" : "") : "");
        var icon = state.Connection == "蓝牙" ? "bluetooth" :
            state.Connection == "USB" ? "usb" : state.Connection.Contains("2.4G") ? "radio-tower" : "ellipsis";
        connectionIcon.Source = IconSource(icon, UiTheme.ActionIcon);
        updated.Text = state.LastSuccess.HasValue ? $"{state.LastSuccess.Value.ToLocalTime():HH:mm} 更新" : "尚未读取";
        status.Text = StateText(state);
        status.ToolTip = state.ChargingNote ?? state.Status;
        Root.ToolTip = $"{state.Name}\n{extra.Text}\n{state.Source}\n{state.Status}" +
            (state.ChargingNote is null ? "" : "\n" + state.ChargingNote);
    }
}

internal sealed class Popover : Window
{
    readonly Controller controller;
    readonly List<DeviceRow> rows = [];
    readonly StackPanel list;
    string rowKey = "";
    readonly TextBlock footer;
    readonly Button refresh;
    internal bool Pinned { get; set; }

    internal Popover(Controller controller)
    {
        this.controller = controller;
        Title = Program.AppName + " · 电量"; Width = 540; Height = 426;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false;
        var frame = WindowFrame(this);
        var grid = new Grid(); frame.Child = grid;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(TitleBarHeight) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        var header = new DockPanel { LastChildFill = true, Margin = new Thickness(20, 0, 14, 0) };
        refresh = Command("refresh-cw", "刷新", () => _ = controller.Refresh(), true);
        EnableTitleBar(this, refresh);
        SourceInitialized += (_, _) => ((HwndSource)PresentationSource.FromVisual(this)).AddHook(CaptionDoubleClick);
        DockPanel.SetDock(refresh, Dock.Right); header.Children.Add(refresh);
        header.Children.Add(Brand());
        var headerFrame = new Border { Child = header, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
        grid.Children.Add(headerFrame);
        list = new StackPanel { Margin = new Thickness(16, 13, 16, 3) };
        var scroll = new ScrollViewer { Content = list, Background = UiTheme.List, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
        footer = Text("等待首次读取", 13, Muted); footer.Margin = new Thickness(20, 0, 20, 0);
        var bottom = new Border { Child = footer, BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0) };
        Grid.SetRow(bottom, 2); grid.Children.Add(bottom);
        MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) controller.ShowDetails(); };
        Deactivated += (_, _) => { if (Pinned) { Pinned = false; Hide(); } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Pinned = false; Hide(); } };
        Closing += (_, e) => { if (!controller.Exiting) { e.Cancel = true; Hide(); Pinned = false; } };
    }

    nint CaptionDoubleClick(nint hwnd, int message, nint hitTest, nint position, ref bool handled)
    {
        const int wmNcLeftButtonDoubleClick = 0xA3, caption = 2;
        if (message == wmNcLeftButtonDoubleClick && hitTest == caption)
        {
            handled = true;
            controller.ShowDetails();
        }
        return 0;
    }

    internal void Update(IReadOnlyList<BatteryState> states, bool refreshing)
    {
        var key = string.Join("|", states.Select(s => s.Id));
        if (key != rowKey || rows.Count == 0)
        {
            rowKey = key; rows.Clear(); list.Children.Clear();
            foreach (var state in states)
            {
                var row = new DeviceRow(state, true, controller.ChooseAppearance); rows.Add(row); list.Children.Add(row.Root);
            }
            if (states.Count == 0) list.Children.Add(Text("未发现已适配外设", 14, Muted));
        }
        for (var i = 0; i < rows.Count; i++) rows[i].Update(states[i]);
        refresh.IsEnabled = !refreshing;
        var last = states.Select(s => s.LastSuccess).DefaultIfEmpty().Max();
        footer.Text = refreshing ? "正在更新…" : last.HasValue ? $"更新于 {last.Value.ToLocalTime():HH:mm}" : "等待首次读取";
    }

    internal void OpenAt(System.Drawing.Rectangle anchor, bool pinned)
    {
        Pinned |= pinned;
        if (!IsVisible) Show();
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var bottomRight = transform.Transform(new Point(anchor.Right, anchor.Top));
        var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(anchor.Right, anchor.Top));
        var min = transform.Transform(new Point(screen.WorkingArea.Left, screen.WorkingArea.Top));
        var max = transform.Transform(new Point(screen.WorkingArea.Right, screen.WorkingArea.Bottom));
        Left = Math.Clamp(bottomRight.X - Width, min.X + 8, Math.Max(min.X + 8, max.X - Width - 8));
        Top = Math.Clamp(bottomRight.Y - Height - 8, min.Y + 8, Math.Max(min.Y + 8, max.Y - Height - 8));
        if (pinned) Activate();
    }
}

internal sealed class DetailWindow : Window
{
    readonly Controller controller;
    readonly List<DeviceRow> rows = [];
    readonly StackPanel list;
    string rowKey = "";
    readonly TextBlock status, connected, lowest, lowCount;
    readonly Ellipse dot;
    readonly StackPanel lowNotice;
    readonly Border summaryDivider;
    readonly Button refresh;

    internal DetailWindow(Controller controller)
    {
        this.controller = controller;
        Title = Program.AppName + " · 外设电量";
        Width = 760; Height = 520; MinWidth = 640; MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "peridock.png")));
        var frame = WindowFrame(this);
        var grid = new Grid(); frame.Child = grid;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(TitleBarHeight) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
        var header = new Grid { Margin = new Thickness(20, 0, 10, 0) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(Brand());
        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        EnableTitleBar(this, tools);
        Grid.SetColumn(tools, 1); header.Children.Add(tools);
        tools.Children.Add(Command("minus", "最小化", () => WindowState = WindowState.Minimized, true));
        var maximize = Command("square", "最大化", ToggleMaximize, true);
        tools.Children.Add(maximize);
        tools.Children.Add(Command("x", "关闭", Close, true));
        StateChanged += (_, _) =>
        {
            ((Image)((StackPanel)maximize.Content).Children[0]).Source =
                IconSource(WindowState == WindowState.Maximized ? "copy" : "square", Muted);
            maximize.ToolTip = WindowState == WindowState.Maximized ? "还原" : "最大化";
            System.Windows.Automation.AutomationProperties.SetName(maximize, (string)maximize.ToolTip);
        };
        var headerFrame = new Border { Child = header, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
        grid.Children.Add(headerFrame);
        var summary = new DockPanel { Margin = new Thickness(20, 0, 20, 0) };
        connected = Numeric("", UiTheme.Body, Muted);
        summary.Children.Add(connected);
        summaryDivider = new Border
        {
            Background = UiTheme.LineStrong, Width = 1, Height = 12,
            Margin = new Thickness(14, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center
        };
        summary.Children.Add(summaryDivider);
        lowNotice = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var lowDot = Dot(6); lowDot.Fill = UiTheme.WarnText; lowDot.Margin = new Thickness(0, 0, 6, 0);
        lowNotice.Children.Add(lowDot);
        lowCount = Numeric("", UiTheme.Body, UiTheme.WarnText);
        lowNotice.Children.Add(lowCount);
        DockPanel.SetDock(lowNotice, Dock.Right); summary.Children.Add(lowNotice);
        lowest = Numeric("", UiTheme.Body, Muted);
        lowest.Margin = new Thickness(0, 0, 10, 0);
        lowest.TextWrapping = TextWrapping.NoWrap; lowest.TextTrimming = TextTrimming.CharacterEllipsis;
        summary.Children.Add(lowest);
        var summaryFrame = new Border { Child = summary, Background = UiTheme.Summary, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
        Grid.SetRow(summaryFrame, 1); grid.Children.Add(summaryFrame);

        list = new StackPanel { Margin = new Thickness(16, 13, 16, 3) };
        var scroll = new ScrollViewer { Content = list, Background = UiTheme.List, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 2); grid.Children.Add(scroll);
        var bottom = new DockPanel { LastChildFill = true, Margin = new Thickness(18, 0, 22, 0) };
        var bottomFrame = new Border { Child = bottom, Background = UiTheme.Bar, BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0) };
        Grid.SetRow(bottomFrame, 3); grid.Children.Add(bottomFrame);
        var commands = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(commands, Dock.Left); bottom.Children.Add(commands);
        refresh = Command("refresh-cw", "刷新", () => _ = controller.Refresh(), primary: true); commands.Children.Add(refresh);
        commands.Children.Add(Command("battery-full", "电池统计", controller.ShowBatteryUsage));
        commands.Children.Add(Command("folder-open", "打开日志目录", controller.OpenLogs));
        commands.Children.Add(Command("download", "导出诊断包", controller.Export));
        commands.Children.Add(Command("ellipsis", "外设设置", controller.ShowSettings, true));
        var health = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        dot = Dot(6); dot.Margin = new Thickness(0, 0, 6, 0); health.Children.Add(dot);
        status = Text("正在读取…", UiTheme.Meta, Muted);
        status.MaxWidth = 180; status.TextWrapping = TextWrapping.NoWrap; status.TextTrimming = TextTrimming.CharacterEllipsis;
        health.Children.Add(status); bottom.Children.Add(health);
        Closing += (_, e) => { if (!controller.Exiting) { e.Cancel = true; Hide(); } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
    }

    void ToggleMaximize()
    {
        if (WindowState == WindowState.Maximized) { WindowState = WindowState.Normal; return; }
        WindowState = WindowState.Maximized;
    }

    internal void Update(IReadOnlyList<BatteryState> states, bool refreshing, string message)
    {
        var key = string.Join("|", states.Select(s => s.Id));
        if (key != rowKey || rows.Count == 0)
        {
            rowKey = key; rows.Clear(); list.Children.Clear();
            foreach (var state in states)
            {
                var row = new DeviceRow(state, false, controller.ChooseAppearance); rows.Add(row); list.Children.Add(row.Root);
            }
            if (states.Count == 0) list.Children.Add(Text("未发现已适配外设", 16, Muted));
        }
        for (var i = 0; i < rows.Count; i++) rows[i].Update(states[i]);
        refresh.IsEnabled = !refreshing;
        var now = DateTimeOffset.UtcNow;
        var online = states.Where(s => s.Connected == true || (s.Connected is null && s.LastReadSucceeded)).ToArray();
        var live = online.Where(s => s.Percent.HasValue && !s.IsStale(now)).ToArray();
        var minimum = live.MinBy(s => s.Percent);
        var low = live.Count(s => s.Percent < 50);
        connected.Text = $"{online.Length} 台设备已连接";
        lowest.Text = minimum is null ? "" : $"最低 {minimum.PercentText} · {minimum.Name}";
        lowest.ToolTip = lowest.Text;
        summaryDivider.Visibility = minimum is null ? Visibility.Collapsed : Visibility.Visible;
        lowNotice.Visibility = low == 0 ? Visibility.Collapsed : Visibility.Visible;
        lowCount.Text = $"{low} 台电量偏低";
        status.Text = refreshing ? "正在读取…" : message;
        status.ToolTip = message;
        dot.Fill = refreshing ? Muted : message == "暂无错误" ? UiTheme.OkLabel : UiTheme.WarnText;
    }
}
