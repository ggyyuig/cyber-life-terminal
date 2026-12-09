using System.Globalization;
using System.Text.Json;
using CyberLifeTerminal.Models;

namespace CyberLifeTerminal.Services;

/// <summary>Open-Meteo 天气 / AQI 与反向地理编码。</summary>
public static class WeatherService
{
    private static readonly Dictionary<int, string> WmoMap = new()
    {
        [0] = "晴空 // CLEAR SKY",
        [1] = "大部晴朗 // MAINLY CLEAR",
        [2] = "局部多云 // PARTLY CLOUDY",
        [3] = "阴天 // OVERCAST",
        [45] = "雾 // FOG",
        [48] = "霜雾 // DEPOSITING RIME FOG",
        [51] = "小毛毛雨 // LIGHT DRIZZLE",
        [53] = "中毛毛雨 // MODERATE DRIZZLE",
        [55] = "大毛毛雨 // DENSE DRIZZLE",
        [56] = "冻毛毛雨 // LIGHT FREEZING DRIZZLE",
        [57] = "重冻毛毛雨 // DENSE FREEZING DRIZZLE",
        [61] = "小雨 // SLIGHT RAIN",
        [63] = "中雨 // MODERATE RAIN",
        [65] = "大雨 // HEAVY RAIN",
        [66] = "冻小雨 // LIGHT FREEZING RAIN",
        [67] = "冻大雨 // HEAVY FREEZING RAIN",
        [71] = "小雪 // SLIGHT SNOW",
        [73] = "中雪 // MODERATE SNOW",
        [75] = "大雪 // HEAVY SNOW",
        [77] = "雪粒 // SNOW GRAINS",
        [80] = "小阵雨 // SLIGHT RAIN SHOWERS",
        [81] = "中阵雨 // MODERATE RAIN SHOWERS",
        [82] = "大阵雨 // VIOLENT RAIN SHOWERS",
        [85] = "小阵雪 // SLIGHT SNOW SHOWERS",
        [86] = "大阵雪 // HEAVY SNOW SHOWERS",
        [95] = "雷暴 // THUNDERSTORM",
        [96] = "雷暴伴小冰雹 // THUNDERSTORM WITH HAIL",
        [99] = "雷暴伴大冰雹 // THUNDERSTORM WITH HEAVY HAIL",
    };

    public static string GetConditionText(int code) =>
        WmoMap.TryGetValue(code, out var text) ? text : $"未知信号 // CODE {code}";

    public static string GetAqiLevel(int aqi) => aqi switch
    {
        <= 50 => "优 // EXCELLENT",
        <= 100 => "良 // GOOD",
        <= 150 => "轻度污染 // SENSITIVE",
        <= 200 => "中度污染 // UNHEALTHY",
        <= 300 => "重度污染 // VERY UNHEALTHY",
        _ => "严重污染 // HAZARDOUS",
    };

    public static async Task<WeatherInfo> FetchAsync(HttpClient http, GeoInfo geo, CancellationToken ct)
    {
        var lat = geo.Lat.ToString("0.00", CultureInfo.InvariantCulture);
        var lon = geo.Lon.ToString("0.00", CultureInfo.InvariantCulture);
        var weatherUrl =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&timezone=Asia%2FShanghai";
        var aqiUrl =
            $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={lat}&longitude={lon}" +
            "&current=us_aqi&timezone=Asia%2FShanghai";

        try
        {
            var weatherJson = await http.GetStringAsync(weatherUrl, ct);
            using var weatherDoc = JsonDocument.Parse(weatherJson);
            var current = weatherDoc.RootElement.GetProperty("current");

            var temp = (int)Math.Round(current.GetProperty("temperature_2m").GetDouble());
            var humidity = current.GetProperty("relative_humidity_2m").GetInt32();
            var wind = current.GetProperty("wind_speed_10m").GetDouble();
            var code = current.GetProperty("weather_code").GetInt32();

            var aqi = 0;
            try
            {
                var aqiJson = await http.GetStringAsync(aqiUrl, ct);
                using var aqiDoc = JsonDocument.Parse(aqiJson);
                if (aqiDoc.RootElement.TryGetProperty("current", out var aqiCurrent) &&
                    aqiCurrent.TryGetProperty("us_aqi", out var aqiValue))
                {
                    aqi = (int)Math.Round(aqiValue.GetDouble());
                }
            }
            catch
            {
                // AQI 单独失败不影响天气显示
            }

            var detail = $"HUM {humidity}% // WIND {Math.Round(wind)} km/h // AQI {aqi} {GetAqiLevel(aqi)}";

            return new WeatherInfo(true, false, geo.City, temp, humidity, (int)Math.Round(wind), code, aqi,
                GetConditionText(code), detail);
        }
        catch
        {
            return new WeatherInfo(false, true, geo.City, 0, 0, 0, 0, 0,
                "信号丢失 // CONNECTION FAILED", "RETRYING... // CHECK NETWORK");
        }
    }

    /// <summary>反向地理编码（BigDataCloud 免费接口），失败时返回 null。</summary>
    public static async Task<string?> ReverseGeocodeAsync(HttpClient http, double lat, double lon, CancellationToken ct)
    {
        try
        {
            var latText = lat.ToString("0.######", CultureInfo.InvariantCulture);
            var lonText = lon.ToString("0.######", CultureInfo.InvariantCulture);
            var url = $"https://api.bigdatacloud.net/data/reverse-geocode-client?latitude={latText}&longitude={lonText}&localityLanguage=zh";
            var json = await http.GetStringAsync(url, ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            foreach (var key in new[] { "city", "locality", "principalSubdivision" })
            {
                if (root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    var text = value.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text.TrimEnd('市', '區', '区');
                    }
                }
            }
        }
        catch
        {
            // 忽略，调用方使用坐标
        }

        return null;
    }
}
