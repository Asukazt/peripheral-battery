using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Rectangle = System.Windows.Shapes.Rectangle;
using static PeriDock.Visuals;
using Point = System.Windows.Point;

namespace PeriDock;

internal sealed class BatteryStatsWindow : Window
{
    sealed record StatsDevice(string Id, string Name, string Kind, int? Percent, int? LastPercent, bool Offline, bool Supported);

    readonly Controller controller;
    readonly StackPanel deviceList, sessionList;
    readonly TextBlock deviceTitle, deviceSubtitle, chargeInfo, footer;
    readonly TextBlock todayValue, todaySub, sessionValue, sessionSub;
    readonly TextBlock rateValue, rateSub, remainingValue, remainingSub;
    readonly Button range24, range7, range30, clear;
    readonly UsageChart chart;
    readonly Dictionary<string, (Button Button, TextBlock Percent, TextBlock Sub, TextBlock Name, Border Marker)> deviceRows = [];
    readonly Rectangle todayOutline, sessionOutline, rateOutline, remainingOutline;
    string deviceKey = "", chartKey = "", selectedId = "";
    TimeSpan range = TimeSpan.FromHours(24);

    internal BatteryStatsWindow(Controller controller)
    {
        this.controller = controller;
        Title = Program.AppName + " · 电池使用统计";
        Width = 960; Height = 740; MinWidth = 640; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        Icon = new System.Windows.Media.Imaging.BitmapImage(
            new Uri(System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "peridock.png")));
        var frame = WindowFrame(this);
        var grid = new Grid(); frame.Child = grid;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(TitleBarHeight) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new Grid { Margin = new Thickness(20, 0, 10, 0) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(Brand());
        var close = Command("x", "关闭", Hide, true);
        EnableTitleBar(this, close);
        Grid.SetColumn(close, 1); header.Children.Add(close);
        grid.Children.Add(new Border { Child = header, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) });

        var body = new Grid { Background = UiTheme.List };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(body, 1); grid.Children.Add(body);

        var left = new Border
        {
            Background = UiTheme.List, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(UiTheme.S3, UiTheme.S4, UiTheme.S3, UiTheme.S4)
        };
        var sidebar = new DockPanel();
        var sidebarTitle = Text("设备", UiTheme.Body, Muted, FontWeights.SemiBold);
        DockPanel.SetDock(sidebarTitle, Dock.Top); sidebar.Children.Add(sidebarTitle);
        sidebar.Children.Add(new ScrollViewer
        {
            Content = deviceList = new StackPanel { Margin = new Thickness(0, 10, 0, 0) },
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        left.Child = sidebar;
        body.Children.Add(left);

        var right = new StackPanel { Margin = new Thickness(UiTheme.S5) };
        var rightScroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(rightScroll, 1); body.Children.Add(rightScroll);

        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        deviceTitle = Text("电池使用统计", 20, Ink, FontWeight.FromOpenTypeWeight(650));
        deviceSubtitle = Text("正在读取设备记录…", UiTheme.Meta, Muted);
        deviceSubtitle.Margin = new Thickness(0, UiTheme.S1, 0, 0);
        title.Children.Add(deviceTitle); title.Children.Add(deviceSubtitle);
        right.Children.Add(title);

        var ranges = new StackPanel { Orientation = Orientation.Horizontal };
        range24 = RangeButton("24 小时", TimeSpan.FromHours(24));
        range7 = RangeButton("7 天", TimeSpan.FromDays(7));
        range30 = RangeButton("30 天", TimeSpan.FromDays(30));
        ranges.Children.Add(range24); ranges.Children.Add(range7); ranges.Children.Add(range30);
        right.Children.Add(new Border
        {
            Child = ranges, Background = UiTheme.Surface2, CornerRadius = new CornerRadius(UiTheme.ControlRadius),
            Padding = new Thickness(2), Margin = new Thickness(0, UiTheme.S3, 0, UiTheme.S2),
            HorizontalAlignment = HorizontalAlignment.Left, Height = 30
        });
        chargeInfo = Text("", UiTheme.Meta, Muted);
        chargeInfo.ToolTip = "等效循环按区间内电量下降累计，充电不清零；采样中断时按前后读数与间隔估算。";
        chargeInfo.VerticalAlignment = VerticalAlignment.Center;
        chargeInfo.Margin = new Thickness(0, 0, 0, UiTheme.S3);
        right.Children.Add(chargeInfo);

        var metrics = new UniformGrid { Columns = 4, Margin = new Thickness(-4, 0, -4, UiTheme.S1) };
        var todayMetric = Metric("今日放电");
        todayValue = todayMetric.Value; todaySub = todayMetric.Sub; todayOutline = todayMetric.Outline;
        var sessionMetric = Metric("本次放电");
        sessionValue = sessionMetric.Value; sessionSub = sessionMetric.Sub; sessionOutline = sessionMetric.Outline;
        var rateMetric = Metric("平均耗电");
        rateValue = rateMetric.Value; rateSub = rateMetric.Sub; rateOutline = rateMetric.Outline;
        var remainingMetric = Metric("预计剩余");
        remainingValue = remainingMetric.Value; remainingSub = remainingMetric.Sub; remainingOutline = remainingMetric.Outline;
        var todayCard = todayMetric.Card;
        var sessionCard = sessionMetric.Card;
        var rateCard = rateMetric.Card;
        var remainingCard = remainingMetric.Card;
        metrics.Children.Add(todayCard); metrics.Children.Add(sessionCard);
        metrics.Children.Add(rateCard); metrics.Children.Add(remainingCard);
        right.Children.Add(metrics);
        right.SizeChanged += (_, e) => metrics.Columns = e.NewSize.Width >= 536 ? 4 : 2;

        chart = new UsageChart();
        var chartFrame = Card(chart, new Thickness(UiTheme.S3));
        chartFrame.Height = 210;
        right.Children.Add(chartFrame);

        var recent = new StackPanel();
        recent.Children.Add(Text("最近放电", 12, Muted, FontWeights.SemiBold));
        sessionList = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        recent.Children.Add(sessionList);
        var recentCard = Card(recent, new Thickness(UiTheme.S3));
        recentCard.Margin = new Thickness(0, UiTheme.S3, 0, 0);
        right.Children.Add(recentCard);

        var bottom = new StackPanel { Margin = new Thickness(0, UiTheme.S2, 0, 0) };
        footer = Text("仅统计连接且持续放电；充电、休眠、断开不计时，循环按累计放电量计（含间隔）。", 11, Muted);
        footer.VerticalAlignment = VerticalAlignment.Center;
        bottom.Children.Add(footer);
        clear = new Button
        {
            Content = Text("清空该设备统计", 11, Muted),
            Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            Padding = new Thickness(6, 4, 6, 4), Cursor = System.Windows.Input.Cursors.Hand,
            Template = ButtonTemplate, ToolTip = "只删除当前设备的电量历史", HorizontalAlignment = HorizontalAlignment.Right
        };
        clear.Click += (_, _) => ClearSelected();
        bottom.Children.Add(clear);
        right.Children.Add(bottom);

        Closing += (_, e) => { if (!controller.Exiting) { e.Cancel = true; Hide(); } };
        KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Hide(); };
        Update();
    }

    internal void Update()
    {
        if (controller.Exiting) return;
        var devices = CollectDevices();
        var key = string.Join("|", devices.Select(d => d.Id + "~" + d.Name));
        if (key != deviceKey)
        {
            deviceKey = key;
            RebuildDevices(devices);
        }
        if (selectedId.Length == 0 || devices.All(d => d.Id != selectedId))
            selectedId = devices.FirstOrDefault()?.Id ?? "";
        for (var i = 0; i < devices.Count; i++)
        {
            var item = devices[i];
            if (!deviceRows.TryGetValue(item.Id, out var row)) continue;
            var percent = item.Percent ?? item.LastPercent;
            row.Percent.Text = percent.HasValue ? percent + "%" : "--";
            row.Percent.Foreground = item.Percent.HasValue ? Ink : Muted;
            row.Sub.Text = item.Offline ? "离线" : KindName(item.Kind);
            if (!item.Supported) row.Sub.Text += " · 暂未适配电量";
            else if (!item.Percent.HasValue && item.LastPercent.HasValue) row.Sub.Text += " · 上次电量";
            var active = item.Id == selectedId;
            row.Button.BorderBrush = active ? Line : Brushes.Transparent;
            row.Button.Background = active ? Surface : Brushes.Transparent;
            row.Name.Foreground = active ? Ink : Muted;
            row.Marker.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            System.Windows.Automation.AutomationProperties.SetItemStatus(row.Button, active ? "已选中" : "");
        }

        StyleRange(range24, range == TimeSpan.FromHours(24));
        StyleRange(range7, range == TimeSpan.FromDays(7));
        StyleRange(range30, range == TimeSpan.FromDays(30));

        var selected = devices.FirstOrDefault(d => d.Id == selectedId);
        var samples = selectedId.Length == 0 ? [] : controller.Usage.SamplesFor(selectedId);
        var summary = BatteryUsage.Compute(samples, DateTimeOffset.UtcNow, range, selected?.Percent);
        deviceTitle.Text = selected?.Name ?? "电池使用统计";
        deviceSubtitle.Text = selected is null ? "未发现已适配外设" :
            KindName(selected.Kind) + (selected.Offline ? " · 离线" : "") +
            (selected.Percent is { } currentBattery ? $" · 当前 {currentBattery}%" :
                selected.LastPercent is { } lastBattery ? $" · 上次记录 {lastBattery}%" : " · 电量未知");
        chargeInfo.Text = $"充电 {summary.ChargeCount} 次 · 上次充电 {Ago(summary.LastChargeEnd)}" + Environment.NewLine +
            (summary.FullCycleTime is { } cycle
                ? $"区间等效循环 {summary.EquivalentCycles:0.###} 次 · 每累计耗电 100% {BatteryUsage.Remaining(cycle)}"
                : $"区间等效循环 {summary.EquivalentCycles:0.###} 次 · 每累计耗电 100% 样本不足");

        todayValue.Text = summary.SampleCount == 0 ? "暂无数据" : BatteryUsage.Duration(summary.TodayDischarge);
        todaySub.Text = summary.SampleCount == 0 ? "等待首次记录" : $"下降 {summary.TodayDrop:0.#}%";
        sessionValue.Text = summary.CurrentSession is { } session
            ? BatteryUsage.Duration(session.Duration) : "暂无数据";
        sessionSub.Text = summary.CurrentSession is { } current
            ? $"{current.StartPercent}% → {current.EndPercent}%" + (current.Ongoing ? " · 进行中" : "")
            : "等待完整放电记录";
        rateValue.Text = summary.SampleCount == 0 ? "暂无数据" : BatteryUsage.Rate(summary.DrainPerHour);
        rateSub.Text = summary.SampleCount == 0 ? "等待首次记录" : $"区间下降 {summary.PercentDropped:0.#}%";
        remainingValue.Text = summary.SampleCount == 0 ? "暂无数据" : BatteryUsage.Remaining(summary.EstimatedRemaining);
        remainingSub.Text = summary.EstimatedRemaining.HasValue ? "按连续放电速度" :
            selected?.Percent is null ? "等待当前电量" : "需要至少 1 小时放电样本";

        StyleMetric(todayValue, todayOutline, summary.SampleCount == 0);
        StyleMetric(sessionValue, sessionOutline, summary.CurrentSession is null);
        StyleMetric(rateValue, rateOutline, summary.DrainPerHour is null);
        StyleMetric(remainingValue, remainingOutline, summary.EstimatedRemaining is null);

        var nextChartKey = selectedId + "|" + range.Ticks + "|" + summary.SampleCount + "|" +
            (samples.LastOrDefault()?.Time.Ticks ?? 0);
        if (nextChartKey != chartKey)
        {
            chartKey = nextChartKey;
            chart.SetData(samples, summary.RangeStart, summary.RangeEnd, range);
        }
        RenderSessions(summary);
        clear.IsEnabled = samples.Count > 0;
    }

    List<StatsDevice> CollectDevices()
    {
        var result = new List<StatsDevice>();
        var savedDevices = controller.Usage.Devices().ToDictionary(d => d.Id);
        foreach (var group in controller.States.GroupBy(s => BatteryUsage.DeviceId(s.Id, s.Name, s.Kind)))
        {
            var state = group.OrderByDescending(s => s.LastReadSucceeded)
                .ThenByDescending(s => s.Charging == true).ThenByDescending(s => s.LastSuccess).First();
            savedDevices.Remove(group.Key, out var saved);
            result.Add(new StatsDevice(group.Key, state.Name, state.Kind, state.LastReadSucceeded ? state.Percent : null,
                saved?.Percent, group.All(s => s.Connected == false), saved is not null || group.Any(s => s.Supported)));
        }
        foreach (var saved in savedDevices.Values)
            result.Add(new StatsDevice(saved.Id, saved.Name, saved.Kind, null, saved.Percent, true, true));
        return result;
    }

    void RebuildDevices(IReadOnlyList<StatsDevice> devices)
    {
        deviceList.Children.Clear();
        deviceRows.Clear();
        if (devices.Count == 0)
        {
            deviceList.Children.Add(Text("未发现已适配外设", 12, Muted));
            return;
        }
        foreach (var item in devices)
        {
            var name = Text(item.Name, UiTheme.Body, Muted, FontWeights.Medium);
            name.TextWrapping = TextWrapping.NoWrap;
            name.TextTrimming = TextTrimming.CharacterEllipsis; name.ToolTip = item.Name;
            var sub = Text("", UiTheme.Meta, Muted);
            var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 4, 6, 4) };
            labels.Children.Add(name); labels.Children.Add(sub);
            var percent = Numeric("", UiTheme.Body, Ink, FontWeights.SemiBold);
            percent.Margin = new Thickness(0, 0, 9, 0);
            percent.TextWrapping = TextWrapping.NoWrap;
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(labels);
            Grid.SetColumn(percent, 1); row.Children.Add(percent);
            var marker = new Border { Background = Green, Width = 2, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
            row.Children.Add(marker);
            var button = new Button
            {
                Content = row, Height = 54, Margin = new Thickness(0, 0, 0, 6),
                Background = Brushes.Transparent,
                BorderBrush = Line, BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Template = ButtonTemplate,
                ToolTip = item.Name
            };
            var id = item.Id;
            button.Click += (_, _) => { selectedId = id; Update(); };
            deviceList.Children.Add(button);
            deviceRows[id] = (button, percent, sub, name, marker);
        }
    }

    void RenderSessions(BatteryUsageSummary summary)
    {
        sessionList.Children.Clear();
        sessionList.Children.Add(SessionRow(true, "时间", "时长", "区间", "变化"));
        if (summary.Sessions.Count == 0)
        {
            var empty = Text("还没有完整的一次放电记录", UiTheme.Meta, Muted);
            empty.Margin = new Thickness(0, UiTheme.S2, 0, 0);
            sessionList.Children.Add(empty);
            return;
        }
        foreach (var session in summary.Sessions.Take(3))
        {
            var difference = session.EndPercent - session.StartPercent;
            var time = $"{session.Start.ToLocalTime():M/d HH:mm}–{session.End.ToLocalTime():HH:mm}";
            sessionList.Children.Add(SessionRow(false, time + (session.Ongoing ? "\n进行中" : ""),
                BatteryUsage.Duration(session.Duration), $"{session.StartPercent}% → {session.EndPercent}%",
                difference.ToString("+0;-0;0", CultureInfo.CurrentCulture) + "%"));
        }
    }

    static Border SessionRow(bool header, params string[] values)
    {
        var columns = new Grid();
        double[] widths = [2.2, 1.3, 1.65, .75];
        for (var i = 0; i < values.Length; i++)
        {
            columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[i], GridUnitType.Star) });
            var cell = Numeric(values[i], header ? UiTheme.Micro : UiTheme.Meta, header ? Muted : Ink);
            cell.TextAlignment = i == 0 ? TextAlignment.Left : TextAlignment.Right;
            Grid.SetColumn(cell, i); columns.Children.Add(cell);
        }
        return new Border { Child = columns, MinHeight = 32, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    void ClearSelected()
    {
        var selected = CollectDevices().FirstOrDefault(d => d.Id == selectedId);
        if (selected is null) return;
        if (MessageBox.Show(this, $"确定删除「{selected.Name}」的全部电量历史？此操作不可恢复。",
                "清空统计", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        controller.Usage.Delete(selected.Id);
        chartKey = "";
        Update();
    }

    Button RangeButton(string label, TimeSpan value)
    {
        var button = new Button
        {
            Content = Text(label, 12, Muted), Padding = new Thickness(10, 0, 10, 0), Height = 26,
            Background = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Center,
            BorderBrush = Line, BorderThickness = new Thickness(1), Template = ButtonTemplate,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += (_, _) => { range = value; chartKey = ""; Update(); };
        return button;
    }

    static void StyleRange(Button button, bool selected)
    {
        button.BorderBrush = selected ? Line : Brushes.Transparent;
        button.Background = selected ? Surface : Brushes.Transparent;
        ((TextBlock)button.Content).Foreground = selected ? Ink : Muted;
        System.Windows.Automation.AutomationProperties.SetItemStatus(button, selected ? "已选中" : "");
    }

    static (Grid Card, TextBlock Value, TextBlock Sub, Rectangle Outline) Metric(string title)
    {
        var value = Numeric("暂无数据", 20, Ink, FontWeight.FromOpenTypeWeight(650));
        var sub = Text("等待记录", UiTheme.Micro, Muted);
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(Text(title, UiTheme.Micro, Muted));
        panel.Children.Add(value);
        panel.Children.Add(sub);
        var outline = new Rectangle
        {
            RadiusX = UiTheme.CardRadius, RadiusY = UiTheme.CardRadius,
            StrokeThickness = 1, IsHitTestVisible = false
        };
        var card = Card(panel, new Thickness(16, 14, 16, 14));
        card.BorderBrush = Brushes.Transparent;
        var frame = new Grid { Margin = new Thickness(4, 0, 4, UiTheme.S2), MinHeight = 94, Children = { card, outline } };
        return (frame, value, sub, outline);
    }

    static void StyleMetric(TextBlock value, Rectangle outline, bool missing)
    {
        value.Foreground = missing ? Muted : Ink;
        outline.Stroke = missing ? UiTheme.LineStrong : Line;
        outline.StrokeDashArray = missing ? new DoubleCollection([3, 3]) : null;
    }

    static string KindName(string kind) => kind switch
    {
        "keyboard" => "键盘", "mouse" => "鼠标", "headset" => "耳机", _ => "设备"
    };

    static string Ago(DateTimeOffset? value)
    {
        if (value is null) return "无记录";
        var span = DateTimeOffset.UtcNow - value.Value;
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;
        if (span.TotalMinutes < 1) return "刚刚";
        if (span.TotalHours < 1) return $"{Math.Round(span.TotalMinutes)} 分钟前";
        if (span.TotalDays < 1) return $"{Math.Round(span.TotalHours)} 小时前";
        return $"{Math.Round(span.TotalDays)} 天前";
    }
}

internal sealed class UsageChart : FrameworkElement
{
    IReadOnlyList<BatterySample> samples = [];
    DateTimeOffset start, end;
    TimeSpan range;
    Point? pointer;

    internal UsageChart() => System.Windows.Automation.AutomationProperties.SetName(this, "电量趋势图");

    internal void SetData(IReadOnlyList<BatterySample> data, DateTimeOffset from, DateTimeOffset to, TimeSpan span)
    {
        samples = data.Where(s => s.Time >= from.AddHours(-2) && s.Time <= to).OrderBy(s => s.Time).ToArray();
        start = from; end = to; range = span;
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        pointer = e.GetPosition(this);
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        pointer = null;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 140 || height < 90) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var pixels = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface(UiTheme.Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        FormattedText Label(string text, Brush? color = null, double fontSize = UiTheme.Micro) => new(
            text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, fontSize, color ?? Muted, pixels);
        var plot = new Rect(35, 8, width - 64, height - 30);
        double Y(int percent) => plot.Bottom - plot.Height * percent / 100;
        var gridPen = new Pen(Line, 1);
        var hasData = samples.Count >= 2;
        for (var percent = 0; percent <= 100; percent += hasData ? 25 : 100)
        {
            var y = Y(percent);
            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            var label = Label(percent + "%");
            dc.DrawText(label, new Point(plot.Left - label.Width - 5, y - label.Height / 2));
        }
        if (!hasData)
        {
            var hint = Label("记录中…", fontSize: UiTheme.Meta);
            dc.DrawText(hint, new Point(plot.Left + (plot.Width - hint.Width) / 2,
                plot.Top + (plot.Height - hint.Height) / 2));
            return;
        }
        var format = range <= TimeSpan.FromHours(26) ? "HH:mm" : "M/d";
        for (var i = 0; i <= 2; i++)
        {
            var time = start + TimeSpan.FromTicks((end - start).Ticks * i / 2);
            var label = Label(time.ToLocalTime().ToString(format, CultureInfo.CurrentCulture));
            var x = plot.Left + plot.Width * i / 2 - (i == 0 ? 0 : i == 2 ? label.Width : label.Width / 2);
            dc.DrawText(label, new Point(x, plot.Bottom + 5));
        }

        Point Map(BatterySample sample)
        {
            var total = (end - start).TotalSeconds;
            var x = total <= 0 ? plot.Left : plot.Left + (sample.Time - start).TotalSeconds / total * plot.Width;
            return new Point(Math.Clamp(x, plot.Left - 2, plot.Right + 2), Y(Math.Clamp(sample.Percent, 0, 100)));
        }

        dc.PushClip(new RectangleGeometry(plot));
        var area = new StreamGeometry();
        using (var geometry = area.Open())
        {
            var first = 0;
            while (first < samples.Count - 1)
            {
                var last = first;
                while (last + 1 < samples.Count && samples[last + 1].Time - samples[last].Time <= BatteryUsage.GapLimit)
                    last++;
                if (last > first)
                {
                    geometry.BeginFigure(new Point(Map(samples[first]).X, plot.Bottom), true, true);
                    for (var i = first; i <= last; i++) geometry.LineTo(Map(samples[i]), true, false);
                    geometry.LineTo(new Point(Map(samples[last]).X, plot.Bottom), true, false);
                }
                first = last + 1;
            }
        }
        dc.DrawGeometry(UiTheme.Area, null, area);
        var threshold = new Pen(UiTheme.WarnBorder, 1) { DashStyle = DashStyles.Dash };
        dc.DrawLine(threshold, new Point(plot.Left, Y(15)), new Point(plot.Right, Y(15)));
        var dischargePen = new Pen(Green, 2);
        var chargePen = new Pen(Amber, 2);
        for (var i = 1; i < samples.Count; i++)
        {
            var a = samples[i - 1]; var b = samples[i];
            if (b.Time - a.Time > BatteryUsage.GapLimit) continue;
            dc.DrawLine(a.Charging == true || b.Charging == true ? chargePen : dischargePen, Map(a), Map(b));
        }
        var latest = samples[^1];
        dc.DrawEllipse(latest.Charging == true ? Amber : Green, null, Map(latest), 3, 3);
        BatterySample? hovered = null;
        if (pointer is { } mouse && plot.Contains(mouse))
        {
            hovered = samples.Where(s => s.Time >= start).MinBy(s => Math.Abs(Map(s).X - mouse.X));
            if (hovered is not null)
            {
                var point = Map(hovered);
                var crosshair = new Pen(UiTheme.LineStrong, 1) { DashStyle = DashStyles.Dash };
                dc.DrawLine(crosshair, new Point(point.X, plot.Top), new Point(point.X, plot.Bottom));
                dc.DrawLine(crosshair, new Point(plot.Left, point.Y), new Point(plot.Right, point.Y));
                dc.DrawEllipse(hovered.Charging == true ? Amber : Green, null, point, 3, 3);
            }
        }
        dc.Pop();
        var thresholdLabel = Label("15%", UiTheme.WarnText);
        dc.DrawText(thresholdLabel, new Point(plot.Right + 4, Y(15) - thresholdLabel.Height / 2));
        if (hovered is null) return;
        var tooltip = Label($"{hovered.Time.ToLocalTime():M/d HH:mm}  ·  {hovered.Percent}%" +
            (hovered.Charging == true ? " · 充电中" : ""), Ink, UiTheme.Meta);
        var anchor = Map(hovered);
        var size = new Size(tooltip.Width + 16, tooltip.Height + 10);
        var box = new Rect(Math.Clamp(anchor.X + 10, 0, Math.Max(0, width - size.Width)),
            Math.Max(0, anchor.Y - size.Height - 8), size.Width, size.Height);
        dc.DrawRoundedRectangle(Surface, new Pen(Line, 1), box, UiTheme.ControlRadius, UiTheme.ControlRadius);
        dc.DrawText(tooltip, new Point(box.X + 8, box.Y + 5));
    }
}
