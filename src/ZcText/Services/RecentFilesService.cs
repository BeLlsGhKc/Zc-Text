using System.Text.Json;

namespace ZcText.Services;

/// <summary>
/// 最近打开文件记录服务（基于 JSON 文件，兼容非打包应用）
/// </summary>
public sealed class RecentFilesService
{
    private const int DefaultMaxCount = 20;
    private readonly string _storagePath;
    private readonly int _maxCount;
    private List<RecentFileEntry> _recentFiles = [];

    public event EventHandler? RecentFilesChanged;

    public RecentFilesService(AppSettingsService settingsService, int maxCount = DefaultMaxCount)
    {
        _maxCount = maxCount;
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ZcText");
        Directory.CreateDirectory(appDataDir);
        _storagePath = Path.Combine(appDataDir, "recent_files.json");
        Load();
    }

    public IReadOnlyList<RecentFileEntry> GetRecentFiles() => _recentFiles.AsReadOnly();

    public void AddFile(string filePath, string? encoding = null)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return;

        _recentFiles.RemoveAll(f =>
            string.Equals(f.FilePath, filePath, StringComparison.OrdinalIgnoreCase));

        _recentFiles.Insert(0, new RecentFileEntry
        {
            FilePath = filePath,
            FileName = Path.GetFileName(filePath),
            DirectoryPath = Path.GetDirectoryName(filePath) ?? "",
            OpenedTime = DateTime.Now,
            Encoding = encoding ?? "UTF-8"
        });

        while (_recentFiles.Count > _maxCount)
            _recentFiles.RemoveAt(_recentFiles.Count - 1);

        Save();
        RecentFilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool RemoveFile(string filePath)
    {
        var removed = _recentFiles.RemoveAll(f =>
            string.Equals(f.FilePath, filePath, StringComparison.OrdinalIgnoreCase));

        if (removed > 0)
        {
            Save();
            RecentFilesChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        return false;
    }

    public void ClearAll()
    {
        _recentFiles.Clear();
        Save();
        RecentFilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool ContainsFile(string filePath)
    {
        return _recentFiles.Any(f =>
            string.Equals(f.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
    }

    public List<string> GetRecentFilePaths() => _recentFiles.Select(f => f.FilePath).ToList();

    public List<RecentFileEntry> GetRecentFilesInDirectory(string directoryPath)
    {
        return _recentFiles
            .Where(f => string.Equals(f.DirectoryPath, directoryPath, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public void TouchFile(string filePath)
    {
        var entry = _recentFiles.FirstOrDefault(f =>
            string.Equals(f.FilePath, filePath, StringComparison.OrdinalIgnoreCase));

        if (entry != null)
        {
            entry.OpenedTime = DateTime.Now;
            _recentFiles.Remove(entry);
            _recentFiles.Insert(0, entry);
            Save();
            RecentFilesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public int CleanupInvalidEntries()
    {
        var removedCount = _recentFiles.RemoveAll(f => !File.Exists(f.FilePath));
        if (removedCount > 0)
        {
            Save();
            RecentFilesChanged?.Invoke(this, EventArgs.Empty);
        }
        return removedCount;
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_storagePath))
            {
                var json = File.ReadAllText(_storagePath);
                _recentFiles = JsonSerializer.Deserialize<List<RecentFileEntry>>(json) ?? [];
            }
        }
        catch
        {
            _recentFiles = [];
        }
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_recentFiles, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_storagePath, json);
        }
        catch { }
    }
}

/// <summary>
/// 最近打开文件记录条目
/// </summary>
public sealed class RecentFileEntry
{
    public string FilePath { get; init; } = "";
    public string FileName { get; init; } = "";
    public string DirectoryPath { get; init; } = "";
    public DateTime OpenedTime { get; set; }
    public string Encoding { get; init; } = "UTF-8";
    public bool Exists => File.Exists(FilePath);

    public string FormattedTime
    {
        get
        {
            var span = DateTime.Now - OpenedTime;
            if (span.TotalMinutes < 1) return "刚刚";
            if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} 分钟前";
            if (span.TotalDays < 1) return $"{(int)span.TotalHours} 小时前";
            if (span.TotalDays < 7) return $"{(int)span.TotalDays} 天前";
            return OpenedTime.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
