namespace ZcText.Models;

/// <summary>
/// 表示文档中的一个标题标记
/// </summary>
public sealed class TitleMarker
{
    /// <summary>
    /// 标题所在行号（从 0 开始）
    /// </summary>
    public int LineIndex { get; init; }

    /// <summary>
    /// 标题在文本中的字符索引（行首位置）
    /// </summary>
    public int CharIndex { get; init; }

    /// <summary>
    /// 标题文字内容（已去除前后空格，空标题为"未命名标题"）
    /// </summary>
    public string Title { get; init; } = "";

    /// <summary>
    /// 标题下方的预览文本（最多 3 行）
    /// </summary>
    public string Preview { get; init; } = "";

    /// <summary>
    /// 标题级别：1 = =-=，2 = =--=，3 = =---=
    /// </summary>
    public int Level { get; init; } = 1;

    /// <summary>
    /// 标题在文档中的相对位置（0.0 - 1.0）
    /// </summary>
    public double RelativePosition { get; init; }

    /// <summary>
    /// 标题标记符的长度（如 =-= 为 3，=--= 为 4）
    /// </summary>
    public int MarkerLength { get; init; }

    /// <summary>
    /// 标题行的完整原始文本（包含标记符和空格）
    /// </summary>
    public string RawLine { get; init; } = "";

    /// <summary>
    /// 标题文字在行内的起始偏移量（跳过前导空白和标记符）
    /// </summary>
    public int TitleStartOffset { get; init; }

    /// <summary>
    /// 标题文字的长度（用于高亮定位）
    /// </summary>
    public int TitleLength { get; init; }

    /// <summary>
    /// 是否为空标题（原始标题文字为空或仅含空白）
    /// </summary>
    public bool IsUntitled { get; init; }
}
