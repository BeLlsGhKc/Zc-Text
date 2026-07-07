using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI.Input;
using ZcText.ViewModels;

namespace ZcText.Views;

public sealed partial class DrawingBoardView : UserControl
{
    private DrawingBoardViewModel? _viewModel;
    private Polyline? _currentPolyline;
    private Line? _previewLine;
    private Point _lineStartPoint;
    private bool _isDrawing;

    /// <summary>
    /// 请求关闭画板事件（由 ViewModel 触发后向外传播）
    /// </summary>
    public event Action? CloseRequested;

    public DrawingBoardViewModel? ViewModel => _viewModel;

    public DrawingBoardView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;

        // 初始化 ViewModel
        _viewModel = App.GetService<DrawingBoardViewModel>();
        DataContext = _viewModel;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (_viewModel != null)
        {
            _viewModel.ClearRequested -= OnClearRequested;
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = args.NewValue as DrawingBoardViewModel;

        if (_viewModel != null)
        {
            _viewModel.ClearRequested += OnClearRequested;
            _viewModel.CloseRequested += OnCloseRequested;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DrawingBoardViewModel.CurrentTool))
        {
            // 手动同步三个按钮的 IsChecked 状态
            PencilButton.IsChecked = _viewModel!.CurrentTool == DrawingTool.Pencil;
            LineButton.IsChecked = _viewModel.CurrentTool == DrawingTool.Line;
            EraserButton.IsChecked = _viewModel.CurrentTool == DrawingTool.Eraser;
        }
    }

    private void OnToolButtonClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel == null || sender is not ToggleButton button) return;

        // 根据点击的按钮设置当前工具
        if (button == PencilButton)
            _viewModel.CurrentTool = DrawingTool.Pencil;
        else if (button == LineButton)
            _viewModel.CurrentTool = DrawingTool.Line;
        else if (button == EraserButton)
            _viewModel.CurrentTool = DrawingTool.Eraser;
    }

    private void OnClearRequested()
    {
        DrawingCanvas.Children.Clear();
    }

    private void OnCloseRequested()
    {
        CloseRequested?.Invoke();
    }

    // ─────────────────────────────────────────────────────────────
    // 指针事件处理
    // ─────────────────────────────────────────────────────────────

    private void DrawingCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_viewModel == null) return;

        var position = e.GetCurrentPoint(DrawingCanvas).Position;
        _isDrawing = true;

        // 捕获指针，确保收到后续事件
        DrawingCanvas.CapturePointer(e.Pointer);

        switch (_viewModel.CurrentTool)
        {
            case DrawingTool.Pencil:
                StartPencilStroke(position);
                break;
            case DrawingTool.Line:
                StartLineStroke(position);
                break;
            case DrawingTool.Eraser:
                EraseAtPoint(position);
                break;
        }
    }

    private void DrawingCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDrawing || _viewModel == null) return;

        switch (_viewModel.CurrentTool)
        {
            case DrawingTool.Pencil:
                ContinuePencilStroke(e);
                break;
            case DrawingTool.Line:
                ContinueLineStroke(e);
                break;
            case DrawingTool.Eraser:
                var position = e.GetCurrentPoint(DrawingCanvas).Position;
                EraseAtPoint(position);
                break;
        }
    }

    private void DrawingCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDrawing || _viewModel == null) return;

        switch (_viewModel.CurrentTool)
        {
            case DrawingTool.Pencil:
                FinishPencilStroke();
                break;
            case DrawingTool.Line:
                FinishLineStroke(e);
                break;
            case DrawingTool.Eraser:
                // 橡皮无需结束处理
                break;
        }

        _isDrawing = false;
        DrawingCanvas.ReleasePointerCapture(e.Pointer);
    }

    private void DrawingCanvas_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _isDrawing = false;
        _currentPolyline = null;
        _previewLine = null;
    }

    // ─────────────────────────────────────────────────────────────
    // 铅笔工具
    // ─────────────────────────────────────────────────────────────

    private void StartPencilStroke(Point position)
    {
        _currentPolyline = new Polyline
        {
            Stroke = GetDrawingBrush(),
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Points = { position }
        };
        DrawingCanvas.Children.Add(_currentPolyline);
    }

    private void ContinuePencilStroke(PointerRoutedEventArgs e)
    {
        if (_currentPolyline == null) return;

        // 获取所有中间点
        var intermediatePoints = e.GetIntermediatePoints(DrawingCanvas);
        foreach (var pt in intermediatePoints)
        {
            _currentPolyline.Points.Add(pt.Position);
        }
    }

    private void FinishPencilStroke()
    {
        _currentPolyline = null;
    }

    // ─────────────────────────────────────────────────────────────
    // 直线工具
    // ─────────────────────────────────────────────────────────────

    private void StartLineStroke(Point position)
    {
        _lineStartPoint = position;
        _previewLine = new Line
        {
            Stroke = GetDrawingBrush(),
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            X1 = position.X,
            Y1 = position.Y,
            X2 = position.X,
            Y2 = position.Y
        };
        DrawingCanvas.Children.Add(_previewLine);
    }

    private void ContinueLineStroke(PointerRoutedEventArgs e)
    {
        if (_previewLine == null) return;

        var position = e.GetCurrentPoint(DrawingCanvas).Position;
        _previewLine.X2 = position.X;
        _previewLine.Y2 = position.Y;
    }

    private void FinishLineStroke(PointerRoutedEventArgs e)
    {
        if (_previewLine == null) return;

        var position = e.GetCurrentPoint(DrawingCanvas).Position;
        _previewLine.X2 = position.X;
        _previewLine.Y2 = position.Y;

        // 如果起点和终点太近（小于 3 像素），则移除
        var dx = _previewLine.X2 - _previewLine.X1;
        var dy = _previewLine.Y2 - _previewLine.Y1;
        if (Math.Sqrt(dx * dx + dy * dy) < 3)
        {
            DrawingCanvas.Children.Remove(_previewLine);
        }

        _previewLine = null;
    }

    // ─────────────────────────────────────────────────────────────
    // 橡皮工具
    // ─────────────────────────────────────────────────────────────

    private const double EraserRadius = 10.0;

    private void EraseAtPoint(Point point)
    {
        // 收集所有命中的形状（倒序遍历以便安全移除）
        var toRemove = new List<UIElement>();

        foreach (var child in DrawingCanvas.Children)
        {
            if (child is Shape shape && IsShapeHit(shape, point))
            {
                toRemove.Add(child);
            }
        }

        foreach (var element in toRemove)
        {
            DrawingCanvas.Children.Remove(element);
        }
    }

    private bool IsShapeHit(Shape shape, Point point)
    {
        switch (shape)
        {
            case Polyline polyline:
                return IsPolylineHit(polyline, point);
            case Line line:
                return IsLineHit(line, point);
            default:
                return false;
        }
    }

    private bool IsPolylineHit(Polyline polyline, Point point)
    {
        var points = polyline.Points;
        for (int i = 0; i < points.Count - 1; i++)
        {
            if (DistanceToSegment(point, points[i], points[i + 1]) < EraserRadius)
                return true;
        }
        return false;
    }

    private bool IsLineHit(Line line, Point point)
    {
        var p1 = new Point(line.X1, line.Y1);
        var p2 = new Point(line.X2, line.Y2);
        return DistanceToSegment(point, p1, p2) < EraserRadius;
    }

    /// <summary>
    /// 计算点到线段的最短距离
    /// </summary>
    private static double DistanceToSegment(Point p, Point a, Point b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lenSq = dx * dx + dy * dy;

        if (lenSq < 1e-9)
            return Distance(p, a);

        // 参数 t 表示线段上的投影位置 [0,1]
        var t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lenSq;
        t = Math.Max(0, Math.Min(1, t));

        var closest = new Point(a.X + t * dx, a.Y + t * dy);
        return Distance(p, closest);
    }

    private static double Distance(Point a, Point b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // ─────────────────────────────────────────────────────────────
    // 辅助方法
    // ─────────────────────────────────────────────────────────────

    private static Brush GetDrawingBrush()
    {
        if (Application.Current.Resources.TryGetValue("AppAccentBrush", out var resource)
            && resource is Brush brush)
        {
            return brush;
        }

        // 降级为灰色
        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, 128, 128, 128));
    }
}
