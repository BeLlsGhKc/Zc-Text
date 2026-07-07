using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ZcText.Models;
using ZcText.Services;

namespace ZcText.ViewModels;

/// <summary>
/// 缩略滚动条视图模型
/// </summary>
public partial class MinimapViewModel : ObservableObject
{
    private readonly MinimapModelBuilder _minimapBuilder;

    [ObservableProperty]
    private double _viewportTop;

    [ObservableProperty]
    private double _viewportHeight;

    [ObservableProperty]
    private double _totalHeight;

    [ObservableProperty]
    private TitleMarker? _hoveredTitle;

    [ObservableProperty]
    private double _hoveredTitleY;

    [ObservableProperty]
    private bool _isScrollAnimating;

    [ObservableProperty]
    private double _animationProgress;

    [ObservableProperty]
    private double _scrollTargetPosition;

    [ObservableProperty]
    private bool _isHovering;

    [ObservableProperty]
    private double _mouseY;

    [ObservableProperty]
    private bool _isVisible = true;

    [ObservableProperty]
    private double _opacity = 1.0;

    public ObservableCollection<MinimapLine> Lines { get; } = [];

    public ObservableCollection<TitleMarker> TitleMarkers { get; } = [];

    public MinimapViewModel(MinimapModelBuilder minimapBuilder)
    {
        _minimapBuilder = minimapBuilder;
    }

    /// <summary>
    /// 更新内容
    /// </summary>
    public void UpdateContent(string text)
    {
        var snapshot = _minimapBuilder.BuildSnapshot(text);

        Lines.Clear();
        foreach (var line in snapshot.MinimapLines)
        {
            Lines.Add(line);
        }

        TitleMarkers.Clear();
        foreach (var marker in snapshot.TitleMarkers)
        {
            TitleMarkers.Add(marker);
        }

        // 根据行数估算总高度（每行 2 像素）
        TotalHeight = Lines.Count * 2.0;

        // 重新计算位置
        _minimapBuilder.CalculatePositions(Lines.ToList(), TotalHeight);

        OnPropertyChanged(nameof(Lines));
        OnPropertyChanged(nameof(TitleMarkers));
    }

    /// <summary>
    /// 更新视口位置
    /// </summary>
    public void UpdateViewport(double verticalOffset, double viewportHeight)
    {
        ViewportTop = verticalOffset;
        ViewportHeight = viewportHeight;
    }

    /// <summary>
    /// 设置总高度
    /// </summary>
    public void SetTotalHeight(double height)
    {
        TotalHeight = height;
        _minimapBuilder.CalculatePositions(Lines.ToList(), height);
    }

    /// <summary>
    /// 鼠标悬停在标题上
    /// </summary>
    public void OnTitleHover(TitleMarker? marker, double y)
    {
        HoveredTitle = marker;
        HoveredTitleY = y;
        IsHovering = marker != null;
        MouseY = y;
    }

    /// <summary>
    /// 开始滚动动画
    /// </summary>
    /// <param name="targetPosition">目标滚动位置</param>
    public void StartScrollAnimation(double targetPosition)
    {
        ScrollTargetPosition = targetPosition;
        IsScrollAnimating = true;
        AnimationProgress = 0;
    }

    /// <summary>
    /// 更新动画进度
    /// </summary>
    /// <param name="progress">动画进度 (0.0 - 1.0)</param>
    public void UpdateAnimationProgress(double progress)
    {
        AnimationProgress = Math.Clamp(progress, 0, 1);

        if (AnimationProgress >= 1.0)
        {
            CompleteScrollAnimation();
        }
    }

    /// <summary>
    /// 完成滚动动画
    /// </summary>
    public void CompleteScrollAnimation()
    {
        IsScrollAnimating = false;
        AnimationProgress = 1.0;

        // 更新视口位置到目标位置
        ViewportTop = ScrollTargetPosition;
    }

    /// <summary>
    /// 取消滚动动画
    /// </summary>
    public void CancelScrollAnimation()
    {
        IsScrollAnimating = false;
        AnimationProgress = 0;
    }

    /// <summary>
    /// 获取指定行在缩略图中的 Y 坐标
    /// </summary>
    /// <param name="lineIndex">行索引</param>
    /// <returns>Y 坐标，如果行不存在返回 -1</returns>
    public double GetLineYPosition(int lineIndex)
    {
        var line = Lines.FirstOrDefault(l => l.LineIndex == lineIndex);
        return line?.Y ?? -1;
    }

    /// <summary>
    /// 根据 Y 坐标获取对应的行索引
    /// </summary>
    /// <param name="y">Y 坐标</param>
    /// <returns>行索引，如果位置无效返回 -1</returns>
    public int GetLineIndexAtY(double y)
    {
        if (Lines.Count == 0 || TotalHeight <= 0) return -1;

        var lineHeight = TotalHeight / Lines.Count;
        var index = (int)(y / lineHeight);

        if (index < 0 || index >= Lines.Count) return -1;

        return Lines[index].LineIndex;
    }

    /// <summary>
    /// 获取指定行的详细信息
    /// </summary>
    /// <param name="lineIndex">行索引</param>
    /// <returns>缩略图行信息</returns>
    public MinimapLine? GetLineInfo(int lineIndex)
    {
        return Lines.FirstOrDefault(l => l.LineIndex == lineIndex);
    }

    /// <summary>
    /// 获取所有标题标记的位置信息
    /// </summary>
    /// <returns>标题位置字典</returns>
    public Dictionary<int, double> GetTitlePositions()
    {
        return Lines
            .Where(l => l.Type == MinimapLineType.Title)
            .ToDictionary(l => l.LineIndex, l => l.Y);
    }
}
