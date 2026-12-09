using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using CyberLifeTerminal.Models;
using CyberLifeTerminal.Services;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Devices.Geolocation;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using Windows.UI;
using Windows.UI.Text;

namespace CyberLifeTerminal;

public sealed partial class MainWindow : Window
{
    // ─────────── 基础设施 ───────────
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly Random _rng = new();
    private readonly CancellationTokenSource _cts = new();
    private bool _closed;

    // ─────────── 计时器 ───────────
    private readonly DispatcherTimer _clockTimer = new();
    private readonly DispatcherTimer _healthTimer = new();
    private readonly DispatcherTimer _hotTimer = new();
    private readonly DispatcherTimer _weatherTimer = new();
    private readonly DispatcherTimer _alertTimer = new();
    private readonly DispatcherTimer _alertHideTimer = new();
    private readonly DispatcherTimer _backgroundTimer = new();
    private readonly DispatcherTimer _waveTimer = new();
    private readonly DispatcherTimer _marqueeTimer = new();
    private readonly DispatcherTimer _glitchTimer = new();
    private readonly DispatcherTimer _cursorTimer = new();

    // ─────────── 状态 ───────────
    private readonly List<TodoItem> _todos;
    private string? _editingTodoId;
    private GeoInfo _geo;
    private int _searchPlatform;
    private int _hotSourceIndex;
    private List<HotItem> _hotItems = [];
    private HotItem? _heroItem;
    private readonly List<Button> _platformChips = [];
    private string _activePlatform = "WEIBO";
    private int _cpu = 42, _mem = 61, _net = 28;
    private int _quoteIndex;
    private double _wavePhase;

    // ─────────── Win2D ───────────
    private CanvasTextFormat? _matrixFormat;
    private float[] _drops = [];
    private int _matrixColumns;
    private readonly string _matrixChars = "01アイウエオカキクケコサシスセソタチツテトナニヌネノ";

    private static readonly string[] Weekdays = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];

    private static readonly string[] AlertMessages =
    [
        "INTRUSION ATTEMPT BLOCKED // PORT 8080",
        "MEMORY DEFRAGMENTED // +12MB RECLAIMED",
        "CITY GRID PING: 12ms // NOMINAL",
        "NEW GOSSIP DETECTED // PROCESSING...",
        "CAFFEINE LEVEL: CRITICAL // REFILL RECOMMENDED",
        "BACKGROUND TASK COMPLETE: anxiety.exe",
        "NETWORK LATENCY: 3ms // SUBOPTIMAL",
    ];

    private static readonly string[] SystemQuotes =
    [
        "城市不会睡着，只会把疲惫切换成夜间模式。",
        "生活建议：如果任务无法完成，先确认自己是否已经充电。",
        "伪新闻快讯：本地咖啡因指数突破警戒线，办公室仍保持表面平静。",
        "赛博名言：别和红灯赛跑，它背后有整个交通系统撑腰。",
        "街头广播：今日适合低调生存，高亮完成一个小目标。",
        "系统提示：记忆体已不足，建议删除本日焦虑缓存。",
        "城市情报：午夜便利店仍为人类保留温暖补丁。",
    ];

    public MainWindow()
    {
        App.Log("MainWindow ctor begin");
        InitializeComponent();
        App.Log("InitializeComponent done");

        _geo = AppStorage.LoadGeo();
        _todos = AppStorage.LoadTodos();
        if (_todos.Count == 0)
        {
            _todos.Add(new TodoItem { Text = "补充咖啡因" });
            _todos.Add(new TodoItem { Text = "清空今日小型任务队列" });
            AppStorage.SaveTodos(_todos);
        }

        ConfigureWindow();
        App.Log("ConfigureWindow done");
        InitializeSearchPlatforms();
        BuildPlatformChips();
        App.Log("Platform chips done");
        RebuildTodoList();
        App.Log("Todo list done");
        UpdateClock();
        UpdateHealthBars();
        App.Log("Ctor end");

        TickerHost.SizeChanged += TickerHost_SizeChanged;
        RootGrid.SizeChanged += (_, _) => UpdateHealthBars();

        RootGrid.Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    // ══════════════════════════════════════════════════════════
    //  窗口
    // ══════════════════════════════════════════════════════════

    private void ConfigureWindow()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // 按当前显示器工作区适配初始尺寸（AppWindow 使用物理像素，
        // 高 DPI 下固定 1280x880 会超出屏幕）
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var work = display.WorkArea;
        var width = Math.Min((int)(work.Width * 0.94), 1600);
        var height = Math.Min((int)(work.Height * 0.94), 1000);
        var x = work.X + (work.Width - width) / 2;
        var y = work.Y + (work.Height - height) / 2;
        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = 900;
            presenter.PreferredMinimumHeight = 560;
        }

        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = Color.FromArgb(255, 0, 255, 255);
        titleBar.ButtonInactiveForegroundColor = Color.FromArgb(255, 102, 215, 255);
        titleBar.ButtonHoverBackgroundColor = Color.FromArgb(51, 0, 255, 255);
        titleBar.ButtonHoverForegroundColor = Colors.White;
        titleBar.ButtonPressedBackgroundColor = Color.FromArgb(89, 0, 255, 255);
        titleBar.ButtonPressedForegroundColor = Colors.White;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        App.Log("RootGrid.Loaded");
        StartTimers();
        _ = RunBootSequenceAsync();
        _ = RunFooterLoopAsync(_cts.Token);
        await LoadHotAsync(0);
        await LoadWeatherAsync();
    }

    private void StartTimers()
    {
        _clockTimer.Interval = TimeSpan.FromSeconds(1);
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();

        _healthTimer.Interval = TimeSpan.FromSeconds(2);
        _healthTimer.Tick += (_, _) => UpdateHealth();
        _healthTimer.Start();

        _hotTimer.Interval = TimeSpan.FromSeconds(10);
        _hotTimer.Tick += async (_, _) =>
        {
            _hotSourceIndex = (_hotSourceIndex + 1) % Platforms.All.Length;
            await LoadHotAsync(_hotSourceIndex);
        };
        _hotTimer.Start();

        _weatherTimer.Interval = TimeSpan.FromMinutes(10);
        _weatherTimer.Tick += async (_, _) => await LoadWeatherAsync();
        _weatherTimer.Start();

        _backgroundTimer.Interval = TimeSpan.FromMilliseconds(55);
        _backgroundTimer.Tick += (_, _) => Backdrop.Invalidate();
        _backgroundTimer.Start();

        _waveTimer.Interval = TimeSpan.FromMilliseconds(50);
        _waveTimer.Tick += (_, _) => WaveformCanvas.Invalidate();
        _waveTimer.Start();

        _marqueeTimer.Interval = TimeSpan.FromMilliseconds(33);
        _marqueeTimer.Tick += (_, _) => TickMarquee();
        _marqueeTimer.Start();

        _glitchTimer.Interval = TimeSpan.FromMilliseconds(120);
        _glitchTimer.Tick += (_, _) => TickGlitch();
        _glitchTimer.Start();

        _cursorTimer.Interval = TimeSpan.FromMilliseconds(500);
        _cursorTimer.Tick += (_, _) => CursorBlock.Opacity = CursorBlock.Opacity > 0.5 ? 0 : 1;
        _cursorTimer.Start();

        _alertTimer.Interval = TimeSpan.FromSeconds(1.6);
        _alertTimer.Tick += (_, _) =>
        {
            _alertTimer.Stop();
            _alertHideTimer.Stop();
            _alertHideTimer.Interval = TimeSpan.FromSeconds(3.5);
            _alertHideTimer.Start();
            ShowAlert();
            _alertTimer.Interval = TimeSpan.FromMilliseconds(_rng.Next(15000, 25000));
            _alertTimer.Start();
        };
        _alertTimer.Start();

        _alertHideTimer.Tick += (_, _) =>
        {
            _alertHideTimer.Stop();
            HideAlert();
        };
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        _closed = true;
        _cts.Cancel();

        foreach (var timer in new[]
                 {
                     _clockTimer, _healthTimer, _hotTimer, _weatherTimer, _alertTimer,
                     _alertHideTimer, _backgroundTimer, _waveTimer, _marqueeTimer,
                     _glitchTimer, _cursorTimer,
                 })
        {
            timer.Stop();
        }

        Backdrop.RemoveFromVisualTree();
        WaveformCanvas.RemoveFromVisualTree();
        _matrixFormat?.Dispose();
        _http.Dispose();
    }

    // ══════════════════════════════════════════════════════════
    //  启动动画
    // ══════════════════════════════════════════════════════════

    private async Task RunBootSequenceAsync()
    {
        var lines = new (string Text, int Delay)[]
        {
            ("> INITIALIZING NETWATCH TERMINAL v3.0-WINUI...", 0),
            ("> LOADING NEURAL INTERFACE DRIVERS...", 300),
            ("> CONNECTING TO CITY GRID [NEO-SHANGHAI L3]...", 700),
            ("> SIGNAL LOCK ACQUIRED // STRENGTH 94%", 1100),
            ("> HOT_SEARCH: DIRECT HTTP -> vvhan.com // REAL-TIME", 1500),
            ("> WEATHER NODE: OPEN-METEO API CONNECTED", 1800),
            ("> TODO QUEUE: %LOCALAPPDATA%\\NETWATCH MOUNTED", 2100),
            ("> ALL SYSTEMS NOMINAL. WELCOME, CITIZEN.", 2500),
        };

        // 进度条与启动日志并行推进，避免日志播完才从 0 开始
        AnimateBootBar();

        var started = Environment.TickCount64;
        foreach (var line in lines)
        {
            var wait = line.Delay - (Environment.TickCount64 - started);
            if (wait > 0) await Task.Delay((int)wait);
            if (_closed) return;

            BootLines.Children.Add(new TextBlock
            {
                Text = line.Text,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                CharacterSpacing = 60,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 57, 255, 20)),
            });
        }

        // 等进度条走满并留出阅读“ALL SYSTEMS NOMINAL”的时间
        await Task.Delay(800);
        if (_closed) return;

        var fade = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(500),
        };
        Storyboard.SetTarget(animation, BootOverlay);
        Storyboard.SetTargetProperty(animation, "Opacity");
        fade.Children.Add(animation);
        fade.Completed += (_, _) =>
        {
            BootOverlay.Visibility = Visibility.Collapsed;
        };
        fade.Begin();
    }

    private void AnimateBootBar()
    {
        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = 0,
            To = 400,
            Duration = TimeSpan.FromSeconds(2.8),
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(animation, BootBar);
        Storyboard.SetTargetProperty(animation, "Width");
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    // ══════════════════════════════════════════════════════════
    //  状态栏 / 系统监控
    // ══════════════════════════════════════════════════════════

    private void UpdateClock()
    {
        var now = DateTime.Now;
        SysTimeText.Text = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        SysHexText.Text = $"{now.Hour:X2}:{now.Minute:X2}:{now.Second:X2}";
        DateText.Text = $"{now:yyyy.MM.dd} {Weekdays[(int)now.DayOfWeek]}";
        CountdownText.Text = GetCountdown(18, 0);
    }

    private static string GetCountdown(int targetHour, int targetMinute)
    {
        var now = DateTime.Now;
        var target = now.Date.AddHours(targetHour).AddMinutes(targetMinute);
        if (target < now) target = target.AddDays(1);
        var diff = target - now;
        return $"{(int)diff.TotalHours:00}:{diff.Minutes:00}:{diff.Seconds:00}";
    }

    private void UpdateHealth()
    {
        _cpu = Math.Clamp(_cpu + _rng.Next(-5, 6), 15, 99);
        _mem = Math.Clamp(_mem + _rng.Next(-3, 4), 40, 95);
        _net = Math.Clamp(_net + _rng.Next(-7, 8), 5, 99);

        SetHealthBar(CpuFill, CpuValue, _cpu);
        SetHealthBar(MemFill, MemValue, _mem);
        SetHealthBar(NetFill, NetValue, _net);
    }

    private void UpdateHealthBars()
    {
        SetHealthBar(CpuFill, CpuValue, _cpu);
        SetHealthBar(MemFill, MemValue, _mem);
        SetHealthBar(NetFill, NetValue, _net);
    }

    private static void SetHealthBar(Border fill, TextBlock label, int value)
    {
        var width = (fill.Parent as FrameworkElement)?.ActualWidth ?? 0;
        fill.Width = Math.Max(0, width * value / 100.0);
        fill.Background = new SolidColorBrush(value > 80
            ? Color.FromArgb(255, 255, 0, 255)
            : value > 50
                ? Color.FromArgb(255, 57, 255, 20)
                : Color.FromArgb(255, 0, 255, 255));
        label.Text = $"{value}%";
    }

    // ══════════════════════════════════════════════════════════
    //  搜索
    // ══════════════════════════════════════════════════════════

    private void InitializeSearchPlatforms()
    {
        _searchPlatform = 0;
        UpdateSearchPlatformStyles();
    }

    private void SearchPlatform_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && int.TryParse(tag, out var index))
        {
            _searchPlatform = index;
            UpdateSearchPlatformStyles();
        }
    }

    private void UpdateSearchPlatformStyles()
    {
        var buttons = new[] { SearchPlat0, SearchPlat1, SearchPlat2, SearchPlat3 };
        for (var i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            var active = i == _searchPlatform;
            button.BorderBrush = new SolidColorBrush(active
                ? Color.FromArgb(255, 255, 0, 255)
                : Color.FromArgb(77, 0, 255, 255));
            button.Foreground = new SolidColorBrush(active
                ? Color.FromArgb(255, 255, 0, 255)
                : Color.FromArgb(255, 0, 255, 255));
            button.Background = new SolidColorBrush(active
                ? Color.FromArgb(26, 255, 0, 255)
                : Colors.Transparent);
        }

        SearchInput.PlaceholderText = $"在{SearchTargets.All[_searchPlatform].Name}搜索...";
    }

    private void SearchGo_Click(object sender, RoutedEventArgs e) => ExecuteSearch();

    private void SearchInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            ExecuteSearch();
            e.Handled = true;
        }
    }

    private void ExecuteSearch()
    {
        var query = SearchInput.Text.Trim();
        if (query.Length == 0) return;
        OpenUrl(SearchTargets.All[_searchPlatform].Url(query));
    }

    private static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // 浏览器不可用时忽略
        }
    }

    // ══════════════════════════════════════════════════════════
    //  待办
    // ══════════════════════════════════════════════════════════

    private void AddTodo_Click(object sender, RoutedEventArgs e) => AddTodoFromInput();

    private void TodoInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            AddTodoFromInput();
            e.Handled = true;
        }
    }

    private void AddTodoFromInput()
    {
        var text = TodoInput.Text.Trim();
        if (text.Length == 0) return;

        _todos.Insert(0, new TodoItem { Text = text });
        TodoInput.Text = "";
        SaveTodosAndRefresh();
    }

    private void SaveTodosAndRefresh()
    {
        AppStorage.SaveTodos(_todos);
        RebuildTodoList();
    }

    private void RebuildTodoList()
    {
        TodoStack.Children.Clear();
        TodoActiveText.Text = $"{_todos.Count(t => !t.Completed)} ACTIVE";

        for (var i = 0; i < _todos.Count; i++)
        {
            TodoStack.Children.Add(BuildTodoRow(_todos[i], i));
        }
    }

    private Border BuildTodoRow(TodoItem todo, int index)
    {
        var accent = todo.Completed
            ? Color.FromArgb(255, 57, 255, 20)
            : Color.FromArgb(255, 0, 255, 255);

        var row = new Grid
        {
            ColumnSpacing = 6,
            Padding = new Thickness(6, 4, 4, 4),
        };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var indexButton = new Button
        {
            Content = todo.Completed ? "OK" : $"{index + 1:00}",
            Style = GetStyle("CyberButton"),
            FontSize = 8,
            Padding = new Thickness(2),
            MinWidth = 26,
            MinHeight = 20,
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 57, 255, 20)),
            Foreground = new SolidColorBrush(Color.FromArgb(255, 57, 255, 20)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        indexButton.Click += (_, _) =>
        {
            todo.Completed = !todo.Completed;
            SaveTodosAndRefresh();
        };
        row.Children.Add(indexButton);

        if (_editingTodoId == todo.Id)
        {
            var editor = new TextBox
            {
                Text = todo.Text,
                Style = GetStyle("CyberTextBox"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            editor.KeyDown += (_, args) =>
            {
                if (args.Key == VirtualKey.Enter)
                {
                    CommitTodoEdit(todo, editor.Text);
                    args.Handled = true;
                }
                else if (args.Key == VirtualKey.Escape)
                {
                    _editingTodoId = null;
                    RebuildTodoList();
                    args.Handled = true;
                }
            };
            editor.Loaded += (_, _) =>
            {
                editor.Focus(FocusState.Programmatic);
                editor.SelectAll();
            };
            Grid.SetColumn(editor, 1);
            row.Children.Add(editor);
        }
        else
        {
            var text = new TextBlock
            {
                Text = todo.Text,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(todo.Completed
                    ? Color.FromArgb(102, 215, 255, 255)
                    : Color.FromArgb(255, 215, 255, 255)),
            };
            if (todo.Completed)
            {
                text.TextDecorations = TextDecorations.Strikethrough;
            }

            text.DoubleTapped += (_, _) =>
            {
                _editingTodoId = todo.Id;
                RebuildTodoList();
            };
            Grid.SetColumn(text, 1);
            row.Children.Add(text);
        }

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (_editingTodoId == todo.Id)
        {
            var save = MakeSmallButton("SAVE");
            save.Click += (_, _) =>
            {
                if (row.Children[1] is TextBox tb) CommitTodoEdit(todo, tb.Text);
            };
            actions.Children.Add(save);
        }
        else
        {
            var edit = MakeSmallButton("EDIT");
            edit.Click += (_, _) =>
            {
                _editingTodoId = todo.Id;
                RebuildTodoList();
            };
            actions.Children.Add(edit);
        }

        var drop = MakeSmallButton("DROP");
        drop.Click += (_, _) =>
        {
            _todos.Remove(todo);
            if (_editingTodoId == todo.Id) _editingTodoId = null;
            SaveTodosAndRefresh();
        };
        actions.Children.Add(drop);

        Grid.SetColumn(actions, 2);
        row.Children.Add(actions);

        return new Border
        {
            BorderThickness = new Thickness(2, 0, 0, 0),
            BorderBrush = new SolidColorBrush(accent),
            Background = new SolidColorBrush(todo.Completed
                ? Color.FromArgb(8, 57, 255, 20)
                : Color.FromArgb(13, 0, 255, 255)),
            Margin = new Thickness(0, 0, 0, 2),
            Opacity = todo.Completed ? 0.55 : 1,
            Child = row,
        };
    }

    private Button MakeSmallButton(string label)
    {
        return new Button
        {
            Content = label,
            Style = GetStyle("CyberButton"),
            FontSize = 8,
            Padding = new Thickness(6, 2, 6, 2),
            MinHeight = 0,
        };
    }

    private void CommitTodoEdit(TodoItem todo, string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0) return;

        todo.Text = trimmed;
        _editingTodoId = null;
        SaveTodosAndRefresh();
    }

    // ══════════════════════════════════════════════════════════
    //  天气
    // ══════════════════════════════════════════════════════════

    private async Task LoadWeatherAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));

        WeatherStatusText.Text = "...";
        var weather = await WeatherService.FetchAsync(_http, _geo, timeout.Token);
        if (_closed) return;

        ApplyWeather(weather);
    }

    private void ApplyWeather(WeatherInfo weather)
    {
        WeatherStatusText.Text = weather.Loaded ? "LIVE" : weather.Error ? "ERR" : "...";
        WeatherStatusText.Foreground = new SolidColorBrush(weather.Loaded
            ? Color.FromArgb(255, 57, 255, 20)
            : Color.FromArgb(255, 255, 0, 255));

        WeatherTempText.Text = weather.Loaded
            ? $"{weather.Temperature}°"
            : "--";
        WeatherTempText.Foreground = new SolidColorBrush(weather.Error
            ? Color.FromArgb(255, 255, 0, 255)
            : Color.FromArgb(255, 57, 255, 20));

        WeatherCityText.Text =
            $"{_geo.City} / {_geo.Lat.ToString("0.00", CultureInfo.InvariantCulture)}N " +
            $"{_geo.Lon.ToString("0.00", CultureInfo.InvariantCulture)}E";

        WeatherConditionText.Text = weather.Condition;
        WeatherConditionText.Foreground = new SolidColorBrush(weather.Error
            ? Color.FromArgb(255, 255, 0, 255)
            : weather.WeatherCode >= 61
                ? Color.FromArgb(255, 0, 255, 255)
                : weather.WeatherCode >= 45
                    ? Color.FromArgb(255, 255, 0, 255)
                    : Color.FromArgb(255, 57, 255, 20));

        WeatherDetailText.Text = weather.Detail;

        WeatherApiText.Text = weather.Loaded
            ? $"LAST SYNC: {DateTime.Now:HH:mm:ss} // SOURCE: OPEN-METEO // NEXT SYNC 10MIN"
            : weather.Error
                ? "RETRYING... // CHECK NETWORK"
                : "CONNECTING TO API...";
    }

    private async void DetectGeo_Click(object sender, RoutedEventArgs e)
    {
        GeoButton.IsEnabled = false;
        GeoButton.Content = "定位中...";

        try
        {
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                WeatherStatusText.Text = "DENIED";
                return;
            }

            var locator = new Geolocator { DesiredAccuracyInMeters = 1000 };
            using var geoTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var position = await locator.GetGeopositionAsync().AsTask(geoTimeout.Token);
            var coord = position.Coordinate.Point.Position;

            var lat = Math.Round(coord.Latitude, 2);
            var lon = Math.Round(coord.Longitude, 2);
            var city = await WeatherService.ReverseGeocodeAsync(_http, lat, lon, _cts.Token)
                       ?? $"{lat.ToString("0.00", CultureInfo.InvariantCulture)}N {lon.ToString("0.00", CultureInfo.InvariantCulture)}E";

            _geo = new GeoInfo(lat, lon, city.ToUpperInvariant());
            AppStorage.SaveGeo(_geo);
            await LoadWeatherAsync();
        }
        catch
        {
            WeatherStatusText.Text = "N/A";
        }
        finally
        {
            GeoButton.IsEnabled = true;
            GeoButton.Content = "定位";
        }
    }

    // ══════════════════════════════════════════════════════════
    //  热搜情报流
    // ══════════════════════════════════════════════════════════

    private void BuildPlatformChips()
    {
        PlatformChipPanel.Children.Clear();
        _platformChips.Clear();

        for (var i = 0; i < Platforms.All.Length; i++)
        {
            var index = i;
            var platform = Platforms.All[i];
            var chip = new Button
            {
                Content = platform.Label,
                Style = GetStyle("CyberButton"),
                FontSize = 8,
                Padding = new Thickness(8, 3, 8, 3),
                MinHeight = 0,
                Tag = index,
            };
            chip.Click += async (_, _) =>
            {
                _hotSourceIndex = index;
                await LoadHotAsync(index);
            };
            PlatformChipPanel.Children.Add(chip);
            _platformChips.Add(chip);
        }
    }

    private async Task LoadHotAsync(int sourceIndex)
    {
        FeedStatusText.Text = "SYNCING...";
        FeedStatusText.Foreground = new SolidColorBrush(Color.FromArgb(255, 57, 255, 20));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        HotFetchResult result;
        try
        {
            result = await HotSearchService.FetchAsync(_http, sourceIndex, _rng, timeout.Token);
        }
        catch
        {
            return;
        }

        if (_closed) return;

        _activePlatform = result.Source;
        _hotItems = result.Items.ToList();
        UpdateFeedUi(result);
    }

    private void UpdateFeedUi(HotFetchResult result)
    {
        var platform = Platforms.All.First(p => p.Name == result.Source);
        var platformColor = HexColor(platform.ColorHex);

        SourceNameText.Text = platform.Label;
        SourceNameText.Foreground = new SolidColorBrush(platformColor);
        SourceDot.Fill = new SolidColorBrush(platformColor);

        FeedStatusText.Text = result.Live ? "LIVE" : "FALLBACK";
        var statusColor = result.Live
            ? Color.FromArgb(255, 57, 255, 20)
            : Color.FromArgb(255, 255, 240, 106);
        FeedStatusText.Foreground = new SolidColorBrush(statusColor);
        RadarDot.Fill = new SolidColorBrush(statusColor);

        UpdatePlatformChipStyles(platform);

        if (_hotItems.Count > 0)
        {
            _heroItem = _hotItems[0];
            HeroPanel.Visibility = Visibility.Visible;
            HeroSourceText.Text = $"PRIORITY SIGNAL // {platform.Name}";
            HeroSourceText.Foreground = new SolidColorBrush(Color.FromArgb(160, platformColor.R, platformColor.G, platformColor.B));
            HeroSignalText.Text = $"{_heroItem.Signal}%";
            HeroSignalText.Foreground = new SolidColorBrush(SignalColor(_heroItem.Signal));
            HeroTitleText.Text = _heroItem.Title;
        }
        else
        {
            _heroItem = null;
            HeroPanel.Visibility = Visibility.Collapsed;
        }

        RebuildFeedList();

        TickerText.Text =
            $"BROADCAST // SOURCE: {platform.Label} // {result.Message} // NEXT SWITCH 10S // CLICK TO OPEN ON {platform.Name} //";
        TickerTransform.X = Math.Max(0, TickerHost.ActualWidth);
    }

    private void UpdatePlatformChipStyles(PlatformInfo active)
    {
        for (var i = 0; i < _platformChips.Count; i++)
        {
            var platform = Platforms.All[i];
            var isActive = platform.Name == active.Name;
            var color = HexColor(platform.ColorHex);

            _platformChips[i].BorderBrush = new SolidColorBrush(isActive
                ? color
                : Color.FromArgb(26, 255, 255, 255));
            _platformChips[i].Foreground = new SolidColorBrush(isActive
                ? color
                : Color.FromArgb(89, 215, 255, 255));
            _platformChips[i].Background = new SolidColorBrush(isActive
                ? Color.FromArgb(18, color.R, color.G, color.B)
                : Colors.Transparent);
        }
    }

    private void RebuildFeedList()
    {
        FeedList.Children.Clear();
        foreach (var item in _hotItems)
        {
            FeedList.Children.Add(BuildFeedRow(item));
        }
    }

    private Border BuildFeedRow(HotItem item)
    {
        var isTop = item.Rank == 1;
        var platformColor = HexColor(Platforms.All.First(p => p.Name == _activePlatform).ColorHex);

        var row = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromArgb(13, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(Color.FromArgb(64, 0, 0, 0)),
            Margin = new Thickness(0, 0, 0, 2),
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var rank = new TextBlock
        {
            Text = $"{item.Rank:00}",
            FontFamily = new FontFamily("Consolas"),
            FontSize = 15,
            FontWeight = Microsoft.UI.Text.FontWeights.Black,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(isTop ? platformColor : Color.FromArgb(128, 0, 255, 255)),
        };
        var rankBorder = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromArgb(26, 0, 255, 255)),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Background = new SolidColorBrush(Color.FromArgb(6, 0, 255, 255)),
            Child = rank,
        };
        grid.Children.Add(rankBorder);

        var content = new StackPanel
        {
            Padding = new Thickness(8, 5, 8, 5),
            Spacing = 3,
        };

        var meta = new Grid { ColumnSpacing = 8 };
        meta.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        meta.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        meta.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tag = new TextBlock
        {
            Text = $"[{item.Tag}]",
            FontFamily = new FontFamily("Consolas"),
            FontSize = 9,
            CharacterSpacing = 100,
            Foreground = new SolidColorBrush(TagColor(item.Tag)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        meta.Children.Add(tag);

        var track = new Grid
        {
            Width = 90,
            Height = 2,
            Background = new SolidColorBrush(Color.FromArgb(13, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        track.Children.Add(new Border
        {
            Width = 90.0 * item.Signal / 100.0,
            Height = 2,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(SignalColor(item.Signal)),
        });
        Grid.SetColumn(track, 1);
        meta.Children.Add(track);

        var signalText = new TextBlock
        {
            Text = $"{item.Signal}%",
            FontFamily = new FontFamily("Consolas"),
            FontSize = 8,
            Foreground = new SolidColorBrush(Color.FromArgb(89, 215, 255, 255)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(signalText, 2);
        meta.Children.Add(signalText);

        content.Children.Add(meta);

        content.Children.Add(new TextBlock
        {
            Text = item.Title,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 215, 255, 255)),
        });

        Grid.SetColumn(content, 1);
        grid.Children.Add(content);

        row.Child = grid;

        row.PointerEntered += (_, _) =>
        {
            row.BorderBrush = new SolidColorBrush(Color.FromArgb(89, 0, 255, 255));
            row.Background = new SolidColorBrush(Color.FromArgb(20, 0, 255, 255));
        };
        row.PointerExited += (_, _) =>
        {
            row.BorderBrush = new SolidColorBrush(Color.FromArgb(13, 255, 255, 255));
            row.Background = new SolidColorBrush(Color.FromArgb(64, 0, 0, 0));
        };
        row.Tapped += (_, _) => OpenUrl(item.Url);

        return row;
    }

    private void HeroPanel_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (_heroItem is not null) OpenUrl(_heroItem.Url);
    }

    private static Color SignalColor(int signal) => signal >= 90
        ? Color.FromArgb(255, 57, 255, 20)
        : signal >= 75
            ? Color.FromArgb(255, 0, 255, 255)
            : Color.FromArgb(255, 255, 0, 255);

    private static Color TagColor(string tag) => tag switch
    {
        "TECH" => Color.FromArgb(255, 0, 255, 255),
        "CITY" => Color.FromArgb(255, 57, 255, 20),
        "MEME" => Color.FromArgb(255, 255, 240, 106),
        _ => Color.FromArgb(255, 255, 0, 255),
    };

    // ══════════════════════════════════════════════════════════
    //  跑马灯 / 抖动 / 弹窗
    // ══════════════════════════════════════════════════════════

    private void TickerHost_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        TickerCanvas.Clip = new RectangleGeometry
        {
            Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height),
        };
    }

    private void TickMarquee()
    {
        if (TickerText.ActualWidth <= 0) return;

        var x = TickerTransform.X - 1.5;
        if (x < -TickerText.ActualWidth)
        {
            x = Math.Max(0, TickerHost.ActualWidth);
        }

        TickerTransform.X = x;
    }

    private void TickGlitch()
    {
        if (_rng.NextDouble() < 0.16)
        {
            GlitchBack1Transform.X = -2 - _rng.Next(0, 4);
            GlitchBack1Transform.Y = _rng.Next(-2, 3);
            GlitchBack2Transform.X = 2 + _rng.Next(0, 4);
            GlitchBack2Transform.Y = _rng.Next(-2, 3);
            GlitchFront.Opacity = 0.86 + _rng.NextDouble() * 0.14;
            GlitchBack1.Opacity = 0.5 + _rng.NextDouble() * 0.3;
            GlitchBack2.Opacity = 0.35 + _rng.NextDouble() * 0.3;
        }
        else
        {
            GlitchBack1Transform.X = -1;
            GlitchBack1Transform.Y = 1;
            GlitchBack2Transform.X = 1;
            GlitchBack2Transform.Y = -1;
            GlitchFront.Opacity = 1;
            GlitchBack1.Opacity = 0.16;
            GlitchBack2.Opacity = 0.10;
        }
    }

    private void ShowAlert()
    {
        AlertText.Text = AlertMessages[_rng.Next(AlertMessages.Length)];
        AlertPopup.Visibility = Visibility.Visible;

        var storyboard = new Storyboard();
        var fade = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(220),
        };
        Storyboard.SetTarget(fade, AlertPopup);
        Storyboard.SetTargetProperty(fade, "Opacity");
        storyboard.Children.Add(fade);

        var move = new DoubleAnimation
        {
            From = 20,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(220),
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(move, AlertTransform);
        Storyboard.SetTargetProperty(move, "X");
        storyboard.Children.Add(move);

        storyboard.Begin();
    }

    private void HideAlert()
    {
        var storyboard = new Storyboard();
        var fade = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(300),
        };
        Storyboard.SetTarget(fade, AlertPopup);
        Storyboard.SetTargetProperty(fade, "Opacity");
        storyboard.Children.Add(fade);

        var move = new DoubleAnimation
        {
            From = 0,
            To = 20,
            Duration = TimeSpan.FromMilliseconds(300),
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(move, AlertTransform);
        Storyboard.SetTargetProperty(move, "X");
        storyboard.Children.Add(move);

        storyboard.Completed += (_, _) => AlertPopup.Visibility = Visibility.Collapsed;
        storyboard.Begin();
    }

    // ══════════════════════════════════════════════════════════
    //  底部格言
    // ══════════════════════════════════════════════════════════

    private async Task RunFooterLoopAsync(CancellationToken ct)
    {
        _quoteIndex = _rng.Next(SystemQuotes.Length);

        while (!ct.IsCancellationRequested)
        {
            var quote = SystemQuotes[_quoteIndex];
            FooterText.Text = "";

            for (var i = 1; i <= quote.Length; i++)
            {
                FooterText.Text = quote[..i];
                try
                {
                    await Task.Delay(38, ct);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            var hold = Math.Max(1500, 9500 - quote.Length * 38);
            try
            {
                await Task.Delay(hold, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _quoteIndex = (_quoteIndex + 1) % SystemQuotes.Length;
        }
    }

    // ══════════════════════════════════════════════════════════
    //  Win2D：背景（网格 / 矩阵雨 / 辉光 / 扫描线）
    // ══════════════════════════════════════════════════════════

    private void Backdrop_Draw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        var ds = args.DrawingSession;
        var w = (float)sender.ActualWidth;
        var h = (float)sender.ActualHeight;
        if (w < 2 || h < 2) return;

        var t = (float)(Environment.TickCount64 % 1_000_000_000) / 1000f;

        DrawCityGlow(ds, w, h);
        DrawGrid(ds, w, h, t);
        DrawMatrixRain(ds, w, h);
        DrawScanline(ds, w, h, t);
    }

    private static void DrawCityGlow(CanvasDrawingSession ds, float w, float h)
    {
        var stops = new[]
        {
            new CanvasGradientStop { Position = 0f, Color = Colors.Transparent },
            new CanvasGradientStop { Position = 0.55f, Color = Color.FromArgb(18, 0, 255, 255) },
            new CanvasGradientStop { Position = 0.62f, Color = Color.FromArgb(30, 0, 255, 255) },
            new CanvasGradientStop { Position = 1f, Color = Color.FromArgb(10, 57, 255, 20) },
        };
        using var brush = new CanvasLinearGradientBrush(ds, stops)
        {
            StartPoint = new Vector2(0, h * 0.45f),
            EndPoint = new Vector2(0, h),
        };
        ds.FillRectangle(0, h * 0.45f, w, h * 0.55f, brush);
    }

    private static void DrawGrid(CanvasDrawingSession ds, float w, float h, float t)
    {
        var color = Color.FromArgb(10, 0, 255, 255);
        for (var x = 0f; x < w; x += 50f)
        {
            ds.DrawLine(x, 0, x, h, color, 1f);
        }

        var offset = (t * 12.5f) % 50f;
        for (var y = -50f + offset; y < h; y += 50f)
        {
            ds.DrawLine(0, y, w, y, color, 1f);
        }
    }

    private void DrawMatrixRain(CanvasDrawingSession ds, float w, float h)
    {
        _matrixFormat ??= new CanvasTextFormat
        {
            FontFamily = "Consolas",
            FontSize = 13f,
            HorizontalAlignment = CanvasHorizontalAlignment.Left,
        };

        var columns = Math.Max(1, (int)(w / 20f));
        if (_drops.Length != columns)
        {
            _matrixColumns = columns;
            _drops = new float[columns];
            for (var i = 0; i < columns; i++)
            {
                _drops[i] = -(float)_rng.NextDouble() * h * 0.5f;
            }
        }

        for (var i = 0; i < _matrixColumns; i++)
        {
            var head = _drops[i];
            for (var k = 0; k < 12; k++)
            {
                var y = head - k * 16f;
                if (y < -20f || y > h + 20f) continue;

                var ch = _matrixChars[_rng.Next(_matrixChars.Length)].ToString();
                var r = _rng.NextDouble();
                var color = r < 0.04
                    ? Color.FromArgb(90, 0, 255, 255)
                    : r < 0.08
                        ? Color.FromArgb(51, 255, 0, 255)
                        : k == 0
                            ? Color.FromArgb(40, 57, 255, 20)
                            : Color.FromArgb((byte)Math.Max(6, 30 - k * 2), 57, 255, 20);

                ds.DrawText(ch, i * 20f, y, color, _matrixFormat);
            }

            _drops[i] += 5f + (float)_rng.NextDouble() * 6f;
            if (_drops[i] > h + 12 * 16 && _rng.NextDouble() > 0.97)
            {
                _drops[i] = -(float)_rng.NextDouble() * h * 0.4f;
            }
        }
    }

    private static void DrawScanline(CanvasDrawingSession ds, float w, float h, float t)
    {
        var band = Math.Max(60f, h * 0.1f);
        var y = (t * 150f) % (h + band * 2) - band;

        var stops = new[]
        {
            new CanvasGradientStop { Position = 0f, Color = Colors.Transparent },
            new CanvasGradientStop { Position = 0.5f, Color = Color.FromArgb(9, 0, 255, 255) },
            new CanvasGradientStop { Position = 1f, Color = Colors.Transparent },
        };
        using var brush = new CanvasLinearGradientBrush(ds, stops)
        {
            StartPoint = new Vector2(0, y),
            EndPoint = new Vector2(0, y + band),
        };
        ds.FillRectangle(0, y, w, band, brush);
    }

    // ══════════════════════════════════════════════════════════
    //  Win2D：数据波形
    // ══════════════════════════════════════════════════════════

    private void Waveform_Draw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        var ds = args.DrawingSession;
        var w = (float)sender.ActualWidth;
        var h = (float)sender.ActualHeight;
        if (w < 2 || h < 2) return;

        var cy = h / 2f;
        DrawWave(ds, w, cy, _wavePhase, Color.FromArgb(128, 0, 255, 255), 1.5f, 0.04f, 0.02f, 8f, 5f);
        DrawWave(ds, w, cy, _wavePhase * 1.3f, Color.FromArgb(77, 255, 0, 255), 1f, 0.03f, 0.05f, 6f, 4f);
        _wavePhase += 0.08;
    }

    private void DrawWave(
        CanvasDrawingSession ds,
        float width,
        float centerY,
        double phase,
        Color color,
        float stroke,
        float freq1,
        float freq2,
        float amp1,
        float amp2)
    {
        using var builder = new CanvasPathBuilder(ds);
        var started = false;

        for (var x = 0f; x <= width; x += 2f)
        {
            var y = centerY
                    + (float)Math.Sin(x * freq1 + phase) * amp1
                    + (float)Math.Sin(x * freq2 + phase * 0.7) * amp2
                    + (float)(_rng.NextDouble() - 0.5) * 2f;

            if (!started)
            {
                builder.BeginFigure(x, y);
                started = true;
            }
            else
            {
                builder.AddLine(x, y);
            }
        }

        if (!started) return;
        builder.EndFigure(CanvasFigureLoop.Open);

        using var geometry = CanvasGeometry.CreatePath(builder);
        ds.DrawGeometry(geometry, color, stroke);
    }

    // ══════════════════════════════════════════════════════════
    //  工具
    // ══════════════════════════════════════════════════════════

    private static Style GetStyle(string key) => (Style)Application.Current.Resources[key];

    private static Color HexColor(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            return Color.FromArgb(
                255,
                Convert.ToByte(hex[..2], 16),
                Convert.ToByte(hex.Substring(2, 2), 16),
                Convert.ToByte(hex.Substring(4, 2), 16));
        }

        return Color.FromArgb(255, 0, 255, 255);
    }
}
