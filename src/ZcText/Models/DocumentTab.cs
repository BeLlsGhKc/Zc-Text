namespace ZcText.Models;

/// <summary>
/// 表示一个打开的文档标签页
/// </summary>
public sealed class DocumentTab
{
    /// <summary>
    /// 文档唯一标识
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// 文件路径（未保存时为空）
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// 显示名称（文件名或"未命名"）
    /// </summary>
    public string DisplayName => string.IsNullOrEmpty(FilePath)
        ? $"未命名 {_unnamedIndex}"
        : Path.GetFileName(FilePath);

    /// <summary>
    /// 未命名文档的序号
    /// </summary>
    private static int _unnamedCounter;
    private readonly int _unnamedIndex = Interlocked.Increment(ref _unnamedCounter);

    /// <summary>
    /// 文档文本内容
    /// </summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// 是否有未保存的修改
    /// </summary>
    public bool IsModified { get; set; }

    /// <summary>
    /// 文件编码名称
    /// </summary>
    public string Encoding { get; set; } = "UTF-8";

    /// <summary>
    /// 换行符类型（CRLF、LF、CR）
    /// </summary>
    public string LineEnding { get; set; } = "CRLF";

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// 文件扩展名
    /// </summary>
    public string FileExtension => string.IsNullOrEmpty(FilePath)
        ? ""
        : Path.GetExtension(FilePath).ToLowerInvariant();

    /// <summary>
    /// 文件所在目录路径
    /// </summary>
    public string? DirectoryPath => string.IsNullOrEmpty(FilePath)
        ? null
        : Path.GetDirectoryName(FilePath);

    /// <summary>
    /// 是否为只读文件
    /// </summary>
    public bool IsReadOnly { get; set; }

    /// <summary>
    /// 标题标记列表
    /// </summary>
    public List<TitleMarker> TitleMarkers { get; set; } = [];

    /// <summary>
    /// 文本行数
    /// </summary>
    public int LineCount { get; set; }

    /// <summary>
    /// 字符数（不含空白）
    /// </summary>
    public int CharCountNoSpaces { get; set; }

    /// <summary>
    /// 总字符数
    /// </summary>
    public int TotalCharCount => Text?.Length ?? 0;

    /// <summary>
    /// 文档创建时间
    /// </summary>
    public DateTime CreatedTime { get; init; } = DateTime.Now;

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime LastModified { get; set; } = DateTime.Now;

    /// <summary>
    /// 最后访问时间
    /// </summary>
    public DateTime LastAccessed { get; set; } = DateTime.Now;

    /// <summary>
    /// 文档标签颜色（用于分组标记，可选）
    /// </summary>
    public string? TabColor { get; set; }

    /// <summary>
    /// 用户备注
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// 更新文本统计信息
    /// </summary>
    public void UpdateStatistics()
    {
        if (string.IsNullOrEmpty(Text))
        {
            LineCount = 0;
            CharCountNoSpaces = 0;
            return;
        }

        LineCount = CountLines(Text);
        CharCountNoSpaces = Text.Count(c => !char.IsWhiteSpace(c));
    }

    /// <summary>
    /// 计算文本行数
    /// </summary>
    private static int CountLines(string text)
    {
        int count = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                count++;
                if (i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
            }
            else if (text[i] == '\n')
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// 检查文件是否存在于磁盘
    /// </summary>
    public bool FileExistsOnDisk()
    {
        return !string.IsNullOrEmpty(FilePath) && File.Exists(FilePath);
    }

    /// <summary>
    /// 获取文件信息摘要
    /// </summary>
    public string GetSummary()
    {
        var parts = new List<string>();

        if (!string.IsNullOrEmpty(Encoding))
            parts.Add(Encoding);

        if (!string.IsNullOrEmpty(LineEnding))
            parts.Add(LineEnding);

        parts.Add($"{LineCount} 行");
        parts.Add($"{TotalCharCount} 字符");

        if (FileSize > 0)
        {
            if (FileSize < 1024)
                parts.Add($"{FileSize} B");
            else if (FileSize < 1024 * 1024)
                parts.Add($"{FileSize / 1024.0:F1} KB");
            else
                parts.Add($"{FileSize / (1024.0 * 1024.0):F1} MB");
        }

        return string.Join(" | ", parts);
    }
}
