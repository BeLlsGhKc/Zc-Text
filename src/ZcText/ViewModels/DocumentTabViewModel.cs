using CommunityToolkit.Mvvm.ComponentModel;
using ZcText.Models;
using ZcText.Services;

namespace ZcText.ViewModels;

/// <summary>
/// 文档标签页视图模型
/// </summary>
public partial class DocumentTabViewModel : ObservableObject
{
    private readonly TitleParser _titleParser;
    private readonly MinimapModelBuilder _minimapBuilder;

    [ObservableProperty]
    private string _title = "未命名";

    [ObservableProperty]
    private string _content = "";

    [ObservableProperty]
    private bool _isModified;

    [ObservableProperty]
    private MinimapViewModel? _minimap;

    [ObservableProperty]
    private int _cursorLine = 1;

    [ObservableProperty]
    private int _cursorColumn = 1;

    [ObservableProperty]
    private int _selectionStart;

    [ObservableProperty]
    private int _selectionLength;

    [ObservableProperty]
    private string _selectedText = "";

    public DocumentTab Document { get; }

    /// <summary>
    /// 跳转到指定行的事件，由 View 层处理
    /// </summary>
    public event EventHandler<JumpToLineEventArgs>? JumpToLineRequested;

    /// <summary>
    /// 文本查找/替换完成事件
    /// </summary>
    public event EventHandler<TextSearchEventArgs>? TextSearchCompleted;

    public DocumentTabViewModel(
        DocumentTab document,
        TitleParser titleParser,
        MinimapModelBuilder minimapBuilder)
    {
        Document = document;
        _titleParser = titleParser;
        _minimapBuilder = minimapBuilder;

        Title = document.DisplayName;
        Content = document.Text;
        IsModified = document.IsModified;

        // 初始化缩略图
        Minimap = new MinimapViewModel(minimapBuilder);
    }

    /// <summary>
    /// 更新文档内容
    /// </summary>
    public void UpdateContent(string text)
    {
        Content = text;
        Document.Text = text;
        Document.IsModified = true;
        IsModified = true;
        Document.LastModified = DateTime.Now;

        // 更新缩略图
        Minimap?.UpdateContent(text);
    }

    /// <summary>
    /// 更新滚动位置
    /// </summary>
    public void UpdateScrollPosition(double verticalOffset, double viewportHeight)
    {
        Minimap?.UpdateViewport(verticalOffset, viewportHeight);
    }

    /// <summary>
    /// 更新光标位置
    /// </summary>
    public void UpdateCursorPosition(int line, int column)
    {
        CursorLine = line;
        CursorColumn = column;
    }

    /// <summary>
    /// 更新选中文本
    /// </summary>
    public void UpdateSelection(int start, int length, string text)
    {
        SelectionStart = start;
        SelectionLength = length;
        SelectedText = text;
    }

    /// <summary>
    /// 跳转到指定行（行号从 0 开始）
    /// </summary>
    public void JumpToLine(int lineIndex)
    {
        if (lineIndex < 0) return;

        var lines = Content.Split('\n');
        if (lineIndex >= lines.Length) return;

        // 计算目标行的字符偏移量
        var charOffset = 0;
        for (int i = 0; i < lineIndex; i++)
        {
            charOffset += lines[i].Length + 1; // +1 为换行符
        }

        // 触发跳转事件，让 View 层处理实际的滚动和光标定位
        JumpToLineRequested?.Invoke(this, new JumpToLineEventArgs
        {
            LineIndex = lineIndex,
            CharOffset = charOffset,
            ColumnIndex = 0
        });

        // 更新光标位置
        CursorLine = lineIndex + 1;
        CursorColumn = 1;
    }

    /// <summary>
    /// 跳转到指定字符位置
    /// </summary>
    public void JumpToPosition(int charOffset)
    {
        if (charOffset < 0 || charOffset > Content.Length) return;

        // 计算行号和列号
        var line = 1;
        var column = 1;
        for (int i = 0; i < charOffset && i < Content.Length; i++)
        {
            if (Content[i] == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }

        // 触发跳转事件
        JumpToLineRequested?.Invoke(this, new JumpToLineEventArgs
        {
            LineIndex = line - 1,
            CharOffset = charOffset,
            ColumnIndex = column - 1
        });

        CursorLine = line;
        CursorColumn = column;
    }

    /// <summary>
    /// 查找文本
    /// </summary>
    /// <param name="searchText">搜索文本</param>
    /// <param name="caseSensitive">是否区分大小写</param>
    /// <param name="wrapAround">是否循环查找</param>
    /// <param name="forward">是否向前查找</param>
    /// <returns>是否找到</returns>
    public bool FindText(string searchText, bool caseSensitive, bool wrapAround, bool forward = true)
    {
        if (string.IsNullOrEmpty(searchText) || string.IsNullOrEmpty(Content))
            return false;

        var comparison = caseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        int startIndex;
        if (forward)
        {
            // 从当前光标位置向后查找
            startIndex = SelectionStart + SelectionLength;
            if (startIndex >= Content.Length)
            {
                if (wrapAround)
                    startIndex = 0;
                else
                    return false;
            }
        }
        else
        {
            // 从当前光标位置向前查找
            startIndex = SelectionStart - 1;
            if (startIndex < 0)
            {
                if (wrapAround)
                    startIndex = Content.Length - 1;
                else
                    return false;
            }
        }

        int index;
        if (forward)
        {
            index = Content.IndexOf(searchText, startIndex, comparison);
            // 如果没找到且允许循环，从头开始找
            if (index == -1 && wrapAround && startIndex > 0)
            {
                index = Content.IndexOf(searchText, 0, comparison);
            }
        }
        else
        {
            index = Content.LastIndexOf(searchText, startIndex, comparison);
            // 如果没找到且允许循环，从尾开始找
            if (index == -1 && wrapAround && startIndex < Content.Length - 1)
            {
                index = Content.LastIndexOf(searchText, Content.Length - 1, comparison);
            }
        }

        if (index >= 0)
        {
            // 通知 View 层选中找到的文本
            TextSearchCompleted?.Invoke(this, new TextSearchEventArgs
            {
                FoundIndex = index,
                FoundLength = searchText.Length,
                FoundText = Content.Substring(index, searchText.Length)
            });

            return true;
        }

        return false;
    }

    /// <summary>
    /// 替换选中的文本
    /// </summary>
    public void ReplaceSelectedText(string replacement)
    {
        if (SelectionLength <= 0) return;

        var newContent = Content.Remove(SelectionStart, SelectionLength)
                                .Insert(SelectionStart, replacement);
        UpdateContent(newContent);

        // 更新选区
        SelectionLength = replacement.Length;
    }

    /// <summary>
    /// 替换所有匹配的文本
    /// </summary>
    /// <param name="searchText">搜索文本</param>
    /// <param name="replacement">替换文本</param>
    /// <param name="caseSensitive">是否区分大小写</param>
    /// <returns>替换的次数</returns>
    public int ReplaceAllText(string searchText, string replacement, bool caseSensitive)
    {
        if (string.IsNullOrEmpty(searchText) || string.IsNullOrEmpty(Content))
            return 0;

        var comparison = caseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var count = 0;
        var index = 0;
        var newContent = Content;

        while ((index = newContent.IndexOf(searchText, index, comparison)) >= 0)
        {
            newContent = newContent.Remove(index, searchText.Length)
                                   .Insert(index, replacement);
            index += replacement.Length;
            count++;
        }

        if (count > 0)
        {
            UpdateContent(newContent);
        }

        return count;
    }

    /// <summary>
    /// 统计文本出现次数
    /// </summary>
    public int CountOccurrences(string searchText, bool caseSensitive)
    {
        if (string.IsNullOrEmpty(searchText) || string.IsNullOrEmpty(Content))
            return 0;

        var comparison = caseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var count = 0;
        var index = 0;

        while ((index = Content.IndexOf(searchText, index, comparison)) >= 0)
        {
            count++;
            index += searchText.Length;
        }

        return count;
    }
}

/// <summary>
/// 跳转到行事件参数
/// </summary>
public class JumpToLineEventArgs : EventArgs
{
    /// <summary>
    /// 目标行索引（从 0 开始）
    /// </summary>
    public int LineIndex { get; init; }

    /// <summary>
    /// 目标字符偏移量
    /// </summary>
    public int CharOffset { get; init; }

    /// <summary>
    /// 目标列索引（从 0 开始）
    /// </summary>
    public int ColumnIndex { get; init; }
}

/// <summary>
/// 文本查找事件参数
/// </summary>
public class TextSearchEventArgs : EventArgs
{
    /// <summary>
    /// 找到的文本起始位置
    /// </summary>
    public int FoundIndex { get; init; }

    /// <summary>
    /// 找到的文本长度
    /// </summary>
    public int FoundLength { get; init; }

    /// <summary>
    /// 找到的文本内容
    /// </summary>
    public string FoundText { get; init; } = "";
}
