using ZcText.Models;

namespace ZcText.Services;

/// <summary>
/// 构建缩略滚动条的数据模型
/// </summary>
public sealed class MinimapModelBuilder
{
    private readonly TitleParser _titleParser;

    public MinimapModelBuilder(TitleParser titleParser)
    {
        _titleParser = titleParser;
    }

    /// <summary>
    /// 从文本构建缩略图数据
    /// </summary>
    public DocumentSnapshot BuildSnapshot(string text)
    {
        var lines = text.Split('\n');
        var titleMarkers = _titleParser.Parse(text);
        var minimapLines = new List<MinimapLine>();

        // 标题行索引集合
        var titleLineIndices = new HashSet<int>(titleMarkers.Select(t => t.LineIndex));

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var isTitle = titleLineIndices.Contains(i);
            var isEmpty = string.IsNullOrWhiteSpace(line);

            minimapLines.Add(new MinimapLine
            {
                LineIndex = i,
                Type = isTitle ? MinimapLineType.Title :
                       isEmpty ? MinimapLineType.Empty :
                       MinimapLineType.Normal,
                Height = isTitle ? 4 : 2,
                WidthRatio = isTitle ? 1.0 :
                             isEmpty ? 0.1 :
                             Math.Min(1.0, line.Length / 80.0),
                TitleMarker = isTitle ? titleMarkers.FirstOrDefault(t => t.LineIndex == i) : null
            });
        }

        return new DocumentSnapshot
        {
            Text = text,
            TotalLines = lines.Length,
            TitleMarkers = titleMarkers,
            MinimapLines = minimapLines
        };
    }

    /// <summary>
    /// 计算缩略图中每行的 Y 坐标
    /// </summary>
    public void CalculatePositions(List<MinimapLine> lines, double totalHeight)
    {
        if (lines.Count == 0) return;

        var lineHeight = totalHeight / lines.Count;

        for (int i = 0; i < lines.Count; i++)
        {
            lines[i].Y = i * lineHeight;
            lines[i].Height = lineHeight;
        }
    }
}
