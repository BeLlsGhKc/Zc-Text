using System.Text.RegularExpressions;
using ZcText.Models;

namespace ZcText.Services;

/// <summary>
/// 标题解析服务，支持多级标题识别
/// 级别规则：
///   =-=   -> 一级标题
///   =--=  -> 二级标题
///   =---= -> 三级标题
/// </summary>
public sealed partial class TitleParser
{
    // 多级标题正则：匹配 =-=、=--=、=---= 开头的行，捕获级别和标题内容
    [GeneratedRegex(@"^=-{1,3}=\s*(.*)$")]
    private static partial Regex TitlePattern();

    // 标记符长度与级别的映射：3->1, 4->2, 5->3
    private static int MarkerLengthToLevel(int markerLength) => markerLength switch
    {
        3 => 1,  // =-=
        4 => 2,  // =--=
        5 => 3,  // =---=
        _ => 1
    };

    /// <summary>
    /// 解析文本中的所有标题
    /// </summary>
    public List<TitleMarker> Parse(string text)
    {
        if (string.IsNullOrEmpty(text))
            return [];

        var markers = new List<TitleMarker>();
        var lines = text.Split('\n');
        var charIndex = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmedLine = line.TrimStart();

            // 检测是否以 =-=、=--=、=---= 开头
            bool isTitle = trimmedLine.Length >= 3 &&
                           trimmedLine[0] == '=' && trimmedLine[1] == '-' &&
                           ((trimmedLine[2] == '=' && (trimmedLine.Length == 3 || trimmedLine[3] == ' ')) ||  // =-=
                            (trimmedLine.Length >= 4 && trimmedLine[2] == '-' && trimmedLine[3] == '=' && (trimmedLine.Length == 4 || trimmedLine[4] == ' ')) ||  // =--=
                            (trimmedLine.Length >= 5 && trimmedLine[2] == '-' && trimmedLine[3] == '-' && trimmedLine[4] == '=' && (trimmedLine.Length == 5 || trimmedLine[5] == ' ')));  // =---=

            if (isTitle)
            {
                var match = TitlePattern().Match(trimmedLine);
                if (match.Success)
                {
                    var rawTitleText = match.Groups[1].Value;
                    var trimmedTitle = rawTitleText.Trim();
                    var isUntitled = string.IsNullOrWhiteSpace(trimmedTitle);
                    var title = isUntitled ? "未命名标题" : trimmedTitle;

                    // 计算标记符长度
                    var eqIndex = trimmedLine.IndexOf('=');
                    // 从第一个 = 开始找标记符结束位置（第二个 =）
                    var markerEnd = trimmedLine.IndexOf('=', eqIndex + 1);
                    // 回退到第一个 - 的位置来计算真正的标记符
                    var markerLength = markerEnd + 1;

                    // 标题文字在行内的起始偏移量
                    var titleStartOffset = line.Length - trimmedLine.Length + markerLength + (trimmedLine.Length > markerLength ? 1 : 0);
                    // 跳过标记符后的空格
                    var contentAfterMarker = trimmedLine.Length > markerLength ? trimmedLine.Substring(markerLength) : "";
                    var leadingSpaces = contentAfterMarker.Length - contentAfterMarker.TrimStart().Length;
                    titleStartOffset += leadingSpaces;

                    // 获取预览文本（最多 3 行）
                    var preview = GetPreviewText(lines, i);

                    markers.Add(new TitleMarker
                    {
                        LineIndex = i,
                        CharIndex = charIndex,
                        Title = title,
                        Preview = preview,
                        Level = MarkerLengthToLevel(markerLength),
                        RelativePosition = (double)i / lines.Length,
                        MarkerLength = markerLength,
                        RawLine = line,
                        TitleStartOffset = titleStartOffset,
                        TitleLength = title.Length,
                        IsUntitled = isUntitled
                    });
                }
            }

            charIndex += line.Length + 1; // +1 for \n
        }

        return markers;
    }

    /// <summary>
    /// 获取标题下方的预览文本（最多 3 行，遇到下一个标题则停止）
    /// </summary>
    private static string GetPreviewText(string[] lines, int titleLineIndex)
    {
        var previewLines = new List<string>();
        const int maxPreviewLines = 3;

        for (int i = titleLineIndex + 1; i < lines.Length && previewLines.Count < maxPreviewLines; i++)
        {
            var line = lines[i].Trim();
            if (!string.IsNullOrEmpty(line))
            {
                // 如果遇到另一个标题（=-=、=--=、=---=），停止收集预览
                if (line.Length >= 3 && line[0] == '=' && line[1] == '-' &&
                    (line.Length == 3 && line[2] == '=' ||
                     line.Length >= 4 && line[2] == '-' && line[3] == '=' ||
                     line.Length >= 5 && line[2] == '-' && line[3] == '-' && line[4] == '='))
                    break;

                previewLines.Add(line);
            }
        }

        return string.Join(Environment.NewLine, previewLines);
    }
}
