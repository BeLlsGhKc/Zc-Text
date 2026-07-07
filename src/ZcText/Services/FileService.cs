using System.Text;
using Windows.Storage;
using Windows.Storage.Pickers;
using Microsoft.UI.Xaml;
using WinRT.Interop;
using ZcText.Utils;

namespace ZcText.Services;

/// <summary>
/// 文件操作服务
/// </summary>
public sealed class FileService
{
    /// <summary>
    /// 支持的文本文件扩展名集合
    /// </summary>
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".log", ".cs", ".json", ".xml", ".yaml", ".yml",
        ".ini", ".cfg", ".py", ".js", ".ts", ".html", ".css", ".cpp",
        ".h", ".hpp", ".c", ".java", ".go", ".rs", ".rb", ".php",
        ".sh", ".bat", ".ps1", ".csv", ".sql", ".toml", ".env"
    };

    /// <summary>
    /// 打开文件对话框
    /// </summary>
    public async Task<FileOpenResult?> OpenFileAsync(Window window)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

        // 添加常用文本文件类型
        picker.FileTypeFilter.Add(".txt");
        picker.FileTypeFilter.Add(".md");
        picker.FileTypeFilter.Add(".log");
        picker.FileTypeFilter.Add(".cs");
        picker.FileTypeFilter.Add(".json");
        picker.FileTypeFilter.Add(".xml");
        picker.FileTypeFilter.Add(".yaml");
        picker.FileTypeFilter.Add(".yml");
        picker.FileTypeFilter.Add(".ini");
        picker.FileTypeFilter.Add(".cfg");
        picker.FileTypeFilter.Add(".py");
        picker.FileTypeFilter.Add(".js");
        picker.FileTypeFilter.Add(".ts");
        picker.FileTypeFilter.Add(".html");
        picker.FileTypeFilter.Add(".css");

        var file = await picker.PickSingleFileAsync();
        if (file == null) return null;

        return await ReadFileWithEncodingAsync(file.Path);
    }

    /// <summary>
    /// 读取文件内容
    /// </summary>
    public async Task<string> ReadFileAsync(StorageFile file)
    {
        return await FileIO.ReadTextAsync(file);
    }

    /// <summary>
    /// 通过文件路径读取文件内容并检测编码
    /// </summary>
    public async Task<FileOpenResult?> ReadFileWithEncodingAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            // 读取原始字节
            var bytes = await File.ReadAllBytesAsync(filePath);

            // 检测编码
            var encoding = TextEncodingDetector.Detect(bytes);
            var encodingName = TextEncodingDetector.GetEncodingName(encoding);

            // 使用检测到的编码解码文本
            var content = encoding.GetString(bytes);

            return new FileOpenResult
            {
                Content = content,
                FilePath = filePath,
                Encoding = encodingName,
                FileSize = bytes.Length
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从拖放操作打开文件
    /// 支持接收 IReadOnlyList&lt;IStorageItem&gt; 类型的拖放数据
    /// </summary>
    public async Task<FileOpenResult?> OpenFromDropAsync(object? droppedData)
    {
        if (droppedData is not IReadOnlyList<IStorageItem> items)
            return null;

        // 只取第一个文件
        var item = items.FirstOrDefault();
        if (item is not StorageFile file)
            return null;

        // 检查文件扩展名是否支持
        if (!IsSupportedFile(file.Path))
            return null;

        return await ReadFileWithEncodingAsync(file.Path);
    }

    /// <summary>
    /// 批量打开拖放的多个文件
    /// </summary>
    public async Task<List<FileOpenResult>> OpenMultipleFromDropAsync(object? droppedData)
    {
        var results = new List<FileOpenResult>();

        if (droppedData is not IReadOnlyList<IStorageItem> items)
            return results;

        foreach (var item in items)
        {
            if (item is not StorageFile file)
                continue;

            if (!IsSupportedFile(file.Path))
                continue;

            var result = await ReadFileWithEncodingAsync(file.Path);
            if (result != null)
                results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// 检查文件是否为支持的文本文件类型
    /// </summary>
    public static bool IsSupportedFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return SupportedExtensions.Contains(ext);
    }

    /// <summary>
    /// 保存文件
    /// </summary>
    public async Task<bool> SaveFileAsync(string filePath, string content, Encoding? encoding = null)
    {
        try
        {
            encoding ??= Encoding.UTF8;

            var bytes = encoding.GetBytes(content);
            await File.WriteAllBytesAsync(filePath, bytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 另存为对话框
    /// </summary>
    public async Task<string?> SaveFileAsAsync(Window window, string content)
    {
        var picker = new FileSavePicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

        picker.FileTypeChoices.Add("文本文件", [".txt"]);
        picker.FileTypeChoices.Add("Markdown 文件", [".md"]);
        picker.FileTypeChoices.Add("日志文件", [".log"]);
        picker.FileTypeChoices.Add("所有文件", [".*"]);

        picker.SuggestedFileName = "未命名";

        var file = await picker.PickSaveFileAsync();
        if (file == null) return null;

        await FileIO.WriteTextAsync(file, content);
        return file.Path;
    }

    /// <summary>
    /// 检测文件编码（返回编码名称字符串）
    /// </summary>
    public string DetectEncoding(string filePath)
    {
        var bytes = File.ReadAllBytes(filePath);
        var encoding = TextEncodingDetector.Detect(bytes);
        return TextEncodingDetector.GetEncodingName(encoding);
    }
}

/// <summary>
/// 文件打开结果
/// </summary>
public sealed class FileOpenResult
{
    /// <summary>
    /// 文件文本内容
    /// </summary>
    public string Content { get; init; } = "";

    /// <summary>
    /// 文件路径
    /// </summary>
    public string FilePath { get; init; } = "";

    /// <summary>
    /// 检测到的编码名称
    /// </summary>
    public string Encoding { get; init; } = "UTF-8";

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long FileSize { get; init; }
}
