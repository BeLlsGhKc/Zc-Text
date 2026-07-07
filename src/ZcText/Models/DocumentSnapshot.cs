namespace ZcText.Models;

/// <summary>
/// 文档快照，用于后台处理
/// </summary>
public sealed class DocumentSnapshot
{
    /// <summary>
    /// 快照时间
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.Now;

    /// <summary>
    /// 文本内容
    /// </summary>
    public string Text { get; init; } = "";

    /// <summary>
    /// 总行数
    /// </summary>
    public int TotalLines { get; init; }

    /// <summary>
    /// 标题标记列表
    /// </summary>
    public List<TitleMarker> TitleMarkers { get; init; } = [];

    /// <summary>
    /// 行信息列表（用于缩略图）
    /// </summary>
    public List<MinimapLine> MinimapLines { get; init; } = [];
}
