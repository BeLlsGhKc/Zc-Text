namespace ZcText.Models;

/// <summary>
/// 缩略滚动条中的一行
/// </summary>
public sealed class MinimapLine
{
    /// <summary>
    /// 行号
    /// </summary>
    public int LineIndex { get; init; }

    /// <summary>
    /// 行类型
    /// </summary>
    public MinimapLineType Type { get; init; }

    /// <summary>
    /// 在缩略图中的 Y 坐标
    /// </summary>
    public double Y { get; set; }

    /// <summary>
    /// 行高度
    /// </summary>
    public double Height { get; set; } = 2;

    /// <summary>
    /// 行宽度比例（0.0 - 1.0）
    /// </summary>
    public double WidthRatio { get; set; } = 0.5;

    /// <summary>
    /// 关联的标题标记（仅标题行有值）
    /// </summary>
    public TitleMarker? TitleMarker { get; init; }
}

/// <summary>
/// 缩略行类型
/// </summary>
public enum MinimapLineType
{
    /// <summary>
    /// 普通文本行
    /// </summary>
    Normal,

    /// <summary>
    /// 标题行
    /// </summary>
    Title,

    /// <summary>
    /// 空行
    /// </summary>
    Empty,

    /// <summary>
    /// 当前可见区域
    /// </summary>
    Viewport
}
