using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using ZcText.Models;
using ZcText.ViewModels;

namespace ZcText.Controls;

public sealed partial class DocumentMinimap : UserControl
{
    private MinimapViewModel? _viewModel;
    private readonly Dictionary<int, Rectangle> _lineElements = [];
    private readonly Dictionary<int, Border> _titleElements = [];

    // 当前悬停的标题元素，用于恢复样式
    private Border? _hoveredTitleBorder;
    private int _hoveredTitleIndex = -1;

    // 鼠标检测区域扩展范围（像素）
    private const double TitleHitTestExpandPx = 6;
    private const double PreviewOffsetPx = 12;
    private const double PreviewScreenMarginPx = 8;

    public DocumentMinimap()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(DependencyObject sender, DataContextChangedEventArgs args)
    {
        if (args.NewValue is MinimapViewModel viewModel)
        {
            if (_viewModel != null)
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

            _viewModel = viewModel;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            DrawMinimap();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (XamlRoot != null)
        {
            PreviewPopup.XamlRoot = XamlRoot;
        }

        // 如果 DataContext 已经设置了，直接绘制
        if (_viewModel != null)
        {
            DrawMinimap();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        PreviewPopup.IsOpen = false;
    }

    private void OnMinimapSizeChanged(object sender, SizeChangedEventArgs e)
    {
        DrawMinimap();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MinimapViewModel.Lines) ||
            e.PropertyName == nameof(MinimapViewModel.ViewportTop) ||
            e.PropertyName == nameof(MinimapViewModel.ViewportHeight))
        {
            DrawMinimap();
        }
    }

    /// <summary>
    /// 绘制缩略图
    /// </summary>
    private void DrawMinimap()
    {
        if (_viewModel == null)
        {
            return;
        }

        MinimapCanvas.Children.Clear();
        _lineElements.Clear();
        _titleElements.Clear();
        _hoveredTitleBorder = null;
        _hoveredTitleIndex = -1;

        var canvasWidth = MinimapCanvas.ActualWidth;
        var canvasHeight = MinimapCanvas.ActualHeight;


        if (canvasWidth <= 0 || canvasHeight <= 0) return;

        ScaleLinesToCanvas(canvasHeight);

        // 绘制每一行
        foreach (var line in _viewModel.Lines)
        {
            var y = line.Y;
            var height = Math.Max(1, line.Height);
            var availableWidth = Math.Max(0, canvasWidth - 8);
            var width = Math.Max(2, availableWidth * line.WidthRatio);

            if (line.Type == MinimapLineType.Title)
            {
                // 标题行：深色长线，带圆角和阴影效果
                var border = new Border
                {
                    Width = canvasWidth,
                    Height = height,
                    Background = (SolidColorBrush)Application.Current.Resources["MinimapTitleLineBrush"],
                    CornerRadius = new CornerRadius(2),
                    Tag = line.LineIndex,  // 存储行索引，用于悬停检测
                };

                Canvas.SetLeft(border, 0);
                Canvas.SetTop(border, y);
                MinimapCanvas.Children.Add(border);
                _titleElements[line.LineIndex] = border;
            }
            else if (line.Type == MinimapLineType.Normal)
            {
                // 普通行：浅灰短线
                var rect = new Rectangle
                {
                    Width = width,
                    Height = height,
                    Fill = (SolidColorBrush)Application.Current.Resources["MinimapLineBrush"],
                };

                Canvas.SetLeft(rect, 4);
                Canvas.SetTop(rect, y);
                MinimapCanvas.Children.Add(rect);
                _lineElements[line.LineIndex] = rect;
            }
            // 空行不绘制，保持透明
        }

        // 更新视口指示器
        UpdateViewportIndicator();
    }

    private void ScaleLinesToCanvas(double canvasHeight)
    {
        if (_viewModel == null || _viewModel.Lines.Count == 0) return;

        var lineSlotHeight = canvasHeight / _viewModel.Lines.Count;

        for (int i = 0; i < _viewModel.Lines.Count; i++)
        {
            var line = _viewModel.Lines[i];
            line.Y = i * lineSlotHeight;
            line.Height = line.Type == MinimapLineType.Title
                ? Math.Max(3, Math.Min(6, lineSlotHeight))
                : Math.Max(1, Math.Min(2, lineSlotHeight));
        }
    }

    /// <summary>
    /// 更新视口指示器位置
    /// </summary>
    private void UpdateViewportIndicator()
    {
        if (_viewModel == null) return;

        var canvasHeight = MinimapCanvas.ActualHeight;
        if (canvasHeight <= 0) return;

        if (_viewModel.Lines.Count <= 0)
        {
            ViewportIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        var totalHeight = Math.Max(_viewModel.TotalHeight, _viewModel.ViewportHeight);
        if (totalHeight <= 0)
        {
            ViewportIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        var viewportTop = (_viewModel.ViewportTop / totalHeight) * canvasHeight;
        var viewportHeight = (_viewModel.ViewportHeight / totalHeight) * canvasHeight;

        ViewportIndicator.Visibility = Visibility.Visible;
        ViewportIndicator.Height = Math.Clamp(viewportHeight, 10, canvasHeight);
        ViewportIndicator.Margin = new Thickness(
            0,
            Math.Clamp(viewportTop, 0, Math.Max(0, canvasHeight - ViewportIndicator.Height)),
            0,
            0);
    }

    /// <summary>
    /// 鼠标移动事件 - 检测标题悬停并触发动画
    /// </summary>
    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_viewModel == null) return;

        var position = e.GetCurrentPoint(MinimapCanvas).Position;
        var y = position.Y;
        var canvasWidth = MinimapCanvas.ActualWidth;

        // 查找鼠标所在的标题（扩大检测范围）
        var hoveredLine = FindTitleAtPosition(y);

        if (hoveredLine?.TitleMarker != null)
        {
            var titleIndex = hoveredLine.LineIndex;

            // 如果悬停在新标题上，更新动画
            if (_hoveredTitleIndex != titleIndex)
            {
                // 恢复之前悬停的标题
                RestorePreviousHover();

                // 应用新标题的悬停动画
                if (_titleElements.TryGetValue(titleIndex, out var border))
                {
                    _hoveredTitleBorder = border;
                    _hoveredTitleIndex = titleIndex;
                    MinimapAnimationHelper.AnimateTitleHover(border, true, canvasWidth);
                }
            }

            _viewModel.OnTitleHover(hoveredLine.TitleMarker, y);
            ShowPreviewPopup(hoveredLine.TitleMarker, y);
        }
        else
        {
            // 鼠标不在任何标题上，恢复之前的悬停状态
            RestorePreviousHover();
            _viewModel.OnTitleHover(null, 0);
            HidePreviewPopup();
        }
    }

    private void ShowPreviewPopup(TitleMarker marker, double y)
    {
        if (XamlRoot != null)
        {
            PreviewPopup.XamlRoot = XamlRoot;
        }

        if (!PreviewPopup.IsOpen)
        {
            PreviewPopup.IsOpen = true;
        }

        PreviewFlyout.ShowPreview(marker);
        PositionPreviewPopup(y);
    }

    private void PositionPreviewPopup(double y)
    {
        var rootSize = XamlRoot?.Size ?? new Size(ActualWidth, ActualHeight);
        var anchorPoint = TransformToVisual(null).TransformPoint(new Point(ActualWidth, y));

        PreviewFlyout.Measure(new Size(280, double.PositiveInfinity));
        var flyoutSize = PreviewFlyout.DesiredSize;
        var flyoutWidth = flyoutSize.Width > 0 ? flyoutSize.Width : 280;
        var flyoutHeight = flyoutSize.Height > 0 ? flyoutSize.Height : 120;

        var left = anchorPoint.X + PreviewOffsetPx;
        var top = anchorPoint.Y - flyoutHeight - PreviewOffsetPx;

        if (top < PreviewScreenMarginPx)
        {
            top = anchorPoint.Y + PreviewOffsetPx;
        }

        if (rootSize.Width > 0 && left + flyoutWidth > rootSize.Width - PreviewScreenMarginPx)
        {
            left = Math.Max(PreviewScreenMarginPx, anchorPoint.X - flyoutWidth - PreviewOffsetPx);
        }

        if (rootSize.Height > 0 && top + flyoutHeight > rootSize.Height - PreviewScreenMarginPx)
        {
            top = Math.Max(PreviewScreenMarginPx, rootSize.Height - flyoutHeight - PreviewScreenMarginPx);
        }

        PreviewPopup.HorizontalOffset = left;
        PreviewPopup.VerticalOffset = top;
    }

    private void HidePreviewPopup()
    {
        if (!PreviewPopup.IsOpen) return;

        PreviewFlyout.HidePreview(() =>
        {
            if (PreviewFlyout.Visibility != Visibility.Visible)
            {
                PreviewPopup.IsOpen = false;
            }
        });
    }

    /// <summary>
    /// 查找指定 Y 坐标处的标题行
    /// </summary>
    private MinimapLine? FindTitleAtPosition(double y)
    {
        if (_viewModel == null) return null;

        return _viewModel.Lines
            .Where(l => l.Type == MinimapLineType.Title)
            .FirstOrDefault(l => y >= l.Y - TitleHitTestExpandPx && y <= l.Y + l.Height + TitleHitTestExpandPx);
    }

    /// <summary>
    /// 恢复之前悬停的标题样式
    /// </summary>
    private void RestorePreviousHover()
    {
        if (_hoveredTitleBorder != null && _viewModel != null)
        {
            var canvasWidth = MinimapCanvas.ActualWidth;
            MinimapAnimationHelper.AnimateTitleHover(_hoveredTitleBorder, false, canvasWidth);
            _hoveredTitleBorder = null;
            _hoveredTitleIndex = -1;
        }
    }

    /// <summary>
    /// 鼠标点击事件 - 跳转到对应位置（带动画）
    /// </summary>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_viewModel == null) return;

        var position = e.GetCurrentPoint(MinimapCanvas).Position;
        var y = position.Y;

        // 查找点击的标题
        var clickedLine = FindTitleAtPosition(y);

        if (clickedLine?.TitleMarker != null)
        {
            // 触发跳转事件
            TitleClicked?.Invoke(this, clickedLine.TitleMarker);
        }
        else
        {
            // 点击非标题区域，滚动到对应位置
            var canvasHeight = MinimapCanvas.ActualHeight;
            if (canvasHeight > 0)
            {
                var relativePosition = y / canvasHeight;
                var targetOffset = relativePosition * (_viewModel.TotalHeight > 0 ? _viewModel.TotalHeight : 1);
                ScrollToPosition?.Invoke(this, targetOffset);
            }
        }
    }

    /// <summary>
    /// 鼠标离开事件 - 清除所有悬停状态
    /// </summary>
    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        RestorePreviousHover();
        _viewModel?.OnTitleHover(null, 0);
        HidePreviewPopup();
    }

    /// <summary>
    /// 标题点击事件
    /// </summary>
    public event EventHandler<TitleMarker>? TitleClicked;

    /// <summary>
    /// 滚动到指定位置事件（用于非标题区域的点击）
    /// </summary>
    public event EventHandler<double>? ScrollToPosition;
}
