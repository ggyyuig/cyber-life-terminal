namespace CyberLifeTerminal.Models;

/// <summary>待办事项。</summary>
public class TodoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = "";
    public bool Completed { get; set; }
    public long CreatedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

/// <summary>热搜条目。</summary>
public class HotItem
{
    public string Id { get; init; } = "";
    public string Tag { get; init; } = "SOCIAL";
    public string Title { get; init; } = "";
    public int Signal { get; init; }
    public string Url { get; init; } = "";
    public int Rank { get; set; }
}

public sealed record HotFetchResult(
    IReadOnlyList<HotItem> Items,
    string Source,
    bool Live,
    string Message);

/// <summary>定位信息，默认武汉。</summary>
public sealed record GeoInfo(double Lat, double Lon, string City)
{
    public static GeoInfo Default { get; } = new(30.59, 114.30, "WUHAN");
}

public sealed record WeatherInfo(
    bool Loaded,
    bool Error,
    string City,
    int Temperature,
    int Humidity,
    int WindSpeed,
    int WeatherCode,
    int Aqi,
    string Condition,
    string Detail);

/// <summary>热搜平台配置。</summary>
public sealed record PlatformInfo(
    string Name,
    string Slug,
    string Label,
    string ColorHex,
    string SearchBase)
{
    public string ApiUrl => $"https://api.vvhan.com/api/hotlist/{Slug}";
}

public static class Platforms
{
    public static readonly PlatformInfo[] All =
    [
        new("WEIBO", "wbHot", "微博热搜", "#FF00FF", "https://s.weibo.com/weibo?q="),
        new("BILIBILI", "bili", "哔哩哔哩热门", "#00FFFF", "https://search.bilibili.com/all?keyword="),
        new("DOUYIN", "douyinHot", "抖音热榜", "#39FF14", "https://www.douyin.com/search/"),
        new("XHS", "xhsHot", "小红书发现", "#FF4444", "https://www.xiaohongshu.com/search_result?keyword="),
    ];
}

/// <summary>全平台搜索目标。</summary>
public sealed record SearchPlatform(string Name, Func<string, string> Url);

public static class SearchTargets
{
    public static readonly SearchPlatform[] All =
    [
        new("微博", q => "https://s.weibo.com/weibo?q=" + Uri.EscapeDataString(q)),
        new("哔哩哔哩", q => "https://search.bilibili.com/all?keyword=" + Uri.EscapeDataString(q)),
        new("抖音", q => "https://www.douyin.com/search/" + Uri.EscapeDataString(q)),
        new("小红书", q => "https://www.xiaohongshu.com/search_result?keyword=" + Uri.EscapeDataString(q)),
    ];
}
