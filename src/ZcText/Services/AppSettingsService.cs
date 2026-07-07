using System.Text.Json;

namespace ZcText.Services;

/// <summary>
/// 应用设置服务（基于 JSON 文件，兼容非打包应用）
/// </summary>
public sealed class AppSettingsService
{
    private readonly string _settingsPath;
    private Dictionary<string, object> _settings;

    public AppSettingsService()
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ZcText");
        Directory.CreateDirectory(appDataDir);
        _settingsPath = Path.Combine(appDataDir, "settings.json");
        _settings = LoadSettings();
    }

    private Dictionary<string, object> LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                return JsonSerializer.Deserialize<Dictionary<string, object>>(json)
                    ?? new Dictionary<string, object>();
            }
        }
        catch
        {
            // 加载失败时使用空设置
        }
        return new Dictionary<string, object>();
    }

    private void SaveToFile()
    {
        try
        {
            var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch
        {
            // 保存失败时忽略
        }
    }

    /// <summary>
    /// 获取设置值
    /// </summary>
    public T? GetSetting<T>(string key, T? defaultValue = default)
    {
        if (_settings.TryGetValue(key, out var value))
        {
            try
            {
                if (value is JsonElement jsonElement)
                {
                    return JsonSerializer.Deserialize<T>(jsonElement.GetRawText());
                }
                return (T?)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
        return defaultValue;
    }

    /// <summary>
    /// 保存设置值
    /// </summary>
    public void SaveSetting<T>(string key, T value)
    {
        _settings[key] = value!;
        SaveToFile();
    }

    /// <summary>
    /// 删除设置
    /// </summary>
    public void DeleteSetting(string key)
    {
        _settings.Remove(key);
        SaveToFile();
    }

    // 常用设置键名
    public static class Keys
    {
        public const string Theme = "Theme";
        public const string FontSize = "FontSize";
        public const string FontFamily = "FontFamily";
        public const string WordWrap = "WordWrap";
        public const string ShowLineNumbers = "ShowLineNumbers";
        public const string LastOpenedFiles = "LastOpenedFiles";
        public const string WindowWidth = "WindowWidth";
        public const string WindowHeight = "WindowHeight";
        public const string WindowMaximized = "WindowMaximized";
    }
}
