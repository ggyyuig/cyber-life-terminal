using System.Text.Json;
using CyberLifeTerminal.Models;

namespace CyberLifeTerminal.Services;

/// <summary>本地持久化：待办与定位信息写入 %LOCALAPPDATA%\NETWATCH。</summary>
public static class AppStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private static string Dir
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NETWATCH");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static List<TodoItem> LoadTodos()
    {
        try
        {
            var path = Path.Combine(Dir, "todos.json");
            if (!File.Exists(path)) return [];
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<TodoItem>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void SaveTodos(IEnumerable<TodoItem> todos)
    {
        try
        {
            var path = Path.Combine(Dir, "todos.json");
            File.WriteAllText(path, JsonSerializer.Serialize(todos, JsonOptions));
        }
        catch
        {
            // 持久化失败不影响本次使用
        }
    }

    public static GeoInfo LoadGeo()
    {
        try
        {
            var path = Path.Combine(Dir, "geo.json");
            if (!File.Exists(path)) return GeoInfo.Default;
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<GeoInfo>(json, JsonOptions) ?? GeoInfo.Default;
        }
        catch
        {
            return GeoInfo.Default;
        }
    }

    public static void SaveGeo(GeoInfo geo)
    {
        try
        {
            var path = Path.Combine(Dir, "geo.json");
            File.WriteAllText(path, JsonSerializer.Serialize(geo, JsonOptions));
        }
        catch
        {
            // 忽略
        }
    }
}
