using System.Text.Json;
using System.Text.RegularExpressions;
using CyberLifeTerminal.Models;

namespace CyberLifeTerminal.Services;

/// <summary>
/// 热搜抓取。与原版不同，桌面端直接请求 vvhan 接口，
/// 不再依赖 Vite 开发代理；请求失败或数据不可用时回退到本地样本，
/// 并在界面上明确标记来源（LIVE / FALLBACK）。
/// </summary>
public static class HotSearchService
{
    private static readonly Regex HtmlTagRegex = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex TechRegex = new(
        "[Aa][Ii]|手机|芯片|科技|互联网|算法|机器人|量子|5[Gg]|6[Gg]|华为|苹果|iPhone|特斯拉|SpaceX|大模型|GPU|编程|代码|软件|硬件|发布",
        RegexOptions.Compiled);
    private static readonly Regex CityRegex = new(
        "地铁|公交|交通|天气|房价|租房|便利店|外卖|快递|高铁|机场|堵车|延误|涨价|降价|超市|医院|学校",
        RegexOptions.Compiled);
    private static readonly Regex MemeRegex = new(
        "猫|狗|搞笑|沙雕|离谱|笑死|打工人|摸鱼|摆烂|躺平|内卷|破防|emo|显眼包",
        RegexOptions.Compiled);

    private static readonly Dictionary<string, string[]> Fallback = new()
    {
        ["WEIBO"] =
        [
            "某顶流深夜发文引猜测 → 工作室三小时后紧急辟谣",
            "内娱红毯造型大赏 → 网友辣评区已沦陷",
            "打工人请假理由大赛 → 冠军：我家猫要考科目二",
            "全国多地暴雨预警 → 通勤族上演水上漂",
            "国产大模型新突破 → 参数量碾压GPT-4o",
            "年轻人开始流行Citywalk → 日均步数两万起",
            "当代大学生期末状态 → 图书馆通宵区一座难求",
            "外卖配送费悄悄涨价 → 网友称已实现轻食自由反向版",
            "折叠屏手机价格跳水 → 二手市场出现踩踏式抛售",
            "相亲市场出现新赛道 → AI代聊服务月入过万",
        ],
        ["BILIBILI"] =
        [
            "【硬核】用555定时器搓了一台能玩原神的电脑",
            "当老师发现全班都在用AI写作业 → 教室秒变法庭",
            "大学生军训才艺展示 → 教官看完沉默了整整三分钟",
            "实测：把ChatGPT塞进智能马桶 → 它居然开始写诗",
            "UP主探访凌晨四点的批发市场 → 比任何纪录片都真实",
            "花300块组装了一台能流畅运行Win11的主机 → 翻车实录",
            "当室友发现你在偷偷学习 → 宿舍政治生态瞬间崩塌",
            "日本便利店 vs 中国便利店终极对比 → 结果出乎意料",
            "跟拍外卖骑手一整天 → 最后那句话看哭了",
            "用AI复原了100年前的老北京 → 网友：比横店真",
        ],
        ["DOUYIN"] =
        [
            "全网都在跳的魔性舞蹈 → 原来出处是一个卖鱼大叔",
            "00后整顿职场新操作 → 开会时掏出枕头当场午睡",
            "路边摊炒饭大叔日入过万 → 网友：现在转行还来得及吗",
            "小学生作文《我的爸爸是程序员》 → 老师给了满分加鸡腿",
            "情侣吵架翻车现场 → 男方一个举动评论区集体倒戈",
            "当代年轻人的冰箱 → 打开全是奶茶和昨天的外卖",
            "高铁上遇到的奇葩邻座 → 全程高能根本停不下来",
            "用AI把老板的照片变成二次元 → 他居然当了头像",
            "相亲对象带了八个朋友 → 男方看到账单后表情管理失败",
            "社恐人的外卖备注 → 写了200字小作文就为了不打电话",
        ],
        ["XHS"] =
        [
            "裸辞后gap year第一站 → 大理的数字游民社区太香了",
            "上海武康路探店实录 → 这家咖啡馆的拿铁会变色",
            "i人 vs e人周末对比 → 评论区吵了三千楼",
            "租房改造前后对比 → 房东看完想涨房租",
            "成都太古里街拍合集 → 路人的穿搭比明星还绝",
            "985毕业去摆摊 → 日营业额让我重新理解知识的力量",
            "打工人的工位进化史 → 从极简主义到赛博仓库",
            "长沙夜生活攻略 → 这条街凌晨三点还在排队",
            "用iPad当生产力工具一年 → 它最终变成了泡面盖",
            "月薪三千的精致生活指南 → 评论区全是借钱的",
        ],
    };

    public static async Task<HotFetchResult> FetchAsync(
        HttpClient http,
        int sourceIndex,
        Random rng,
        CancellationToken ct)
    {
        var platform = Platforms.All[((sourceIndex % Platforms.All.Length) + Platforms.All.Length) % Platforms.All.Length];

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, platform.ApiUrl);
            request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) NETWATCH/1.0");
            request.Headers.TryAddWithoutValidation("Accept", "application/json");

            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);

            var raw = ExtractItems(json);
            if (raw.Count >= 3)
            {
                var items = raw.Take(10).Select((item, i) => new HotItem
                {
                    Id = $"{platform.Name.ToLowerInvariant()}-{i}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    Tag = ClassifyTag(item.Title),
                    Title = item.Title,
                    Signal = Math.Clamp(99 - i * 4 + rng.Next(-3, 4), 55, 99),
                    Url = string.IsNullOrWhiteSpace(item.Url) || !item.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? platform.SearchBase + Uri.EscapeDataString(item.Title)
                        : item.Url,
                    Rank = i + 1,
                }).ToList();

                return new HotFetchResult(items, platform.Name, true, "LIVE");
            }
        }
        catch
        {
            // 网络失败 → 本地样本
        }

        var pool = Fallback[platform.Name];
        var shuffled = pool.OrderBy(_ => rng.Next()).Take(10).ToList();
        var fallbackItems = shuffled.Select((title, i) => new HotItem
        {
            Id = $"{platform.Name.ToLowerInvariant()}-fallback-{i}",
            Tag = ClassifyTag(title),
            Title = title,
            Signal = Math.Clamp(96 - i * 4 + rng.Next(-4, 5), 55, 99),
            Url = platform.SearchBase + Uri.EscapeDataString(title),
            Rank = i + 1,
        }).ToList();

        return new HotFetchResult(fallbackItems, platform.Name, false, "FALLBACK");
    }

    private static List<(string Title, string Url)> ExtractItems(string json)
    {
        var result = new List<(string, string)>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var array = FindArray(doc.RootElement);
            if (array is null) return result;

            foreach (var element in array.Value.EnumerateArray())
            {
                if (element.ValueKind == JsonValueKind.String)
                {
                    var text = Clean(element.GetString());
                    if (!string.IsNullOrWhiteSpace(text)) result.Add((text, ""));
                    continue;
                }

                if (element.ValueKind != JsonValueKind.Object) continue;

                var title = FirstString(element, "title", "name", "word", "hotword", "query");
                if (string.IsNullOrWhiteSpace(title)) continue;

                var url = FirstString(element, "url", "link", "mobileUrl", "href", "mobil_url") ?? "";
                result.Add((Clean(title)!, url));
            }
        }
        catch
        {
            // 非 JSON 或结构变化，视为无数据
        }

        return result;
    }

    private static JsonElement? FindArray(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array) return root;
        if (root.ValueKind != JsonValueKind.Object) return null;

        foreach (var name in new[] { "data", "list", "result", "items" })
        {
            if (root.TryGetProperty(name, out var child))
            {
                var found = FindArray(child);
                if (found is not null) return found;
            }
        }

        return null;
    }

    private static string? FirstString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                var text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
        }

        return null;
    }

    private static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return HtmlTagRegex.Replace(text, "").Trim();
    }

    private static string ClassifyTag(string title)
    {
        if (TechRegex.IsMatch(title)) return "TECH";
        if (CityRegex.IsMatch(title)) return "CITY";
        if (MemeRegex.IsMatch(title)) return "MEME";
        return "SOCIAL";
    }
}
