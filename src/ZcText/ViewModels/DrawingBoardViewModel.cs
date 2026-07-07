using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ZcText.ViewModels;

/// <summary>
/// 绘图工具枚举
/// </summary>
public enum DrawingTool
{
    Pencil,
    Line,
    Eraser
}

/// <summary>
/// 画板视图模型
/// </summary>
public partial class DrawingBoardViewModel : ObservableObject
{
    [ObservableProperty]
    private DrawingTool _currentTool = DrawingTool.Pencil;

    /// <summary>
    /// 当前工具是否为铅笔
    /// </summary>
    public bool IsPencilTool
    {
        get => CurrentTool == DrawingTool.Pencil;
        set { if (value) CurrentTool = DrawingTool.Pencil; }
    }

    /// <summary>
    /// 当前工具是否为直线
    /// </summary>
    public bool IsLineTool
    {
        get => CurrentTool == DrawingTool.Line;
        set { if (value) CurrentTool = DrawingTool.Line; }
    }

    /// <summary>
    /// 当前工具是否为橡皮
    /// </summary>
    public bool IsEraserTool
    {
        get => CurrentTool == DrawingTool.Eraser;
        set { if (value) CurrentTool = DrawingTool.Eraser; }
    }

    /// <summary>
    /// 请求清除画板事件
    /// </summary>
    public event Action? ClearRequested;

    /// <summary>
    /// 请求关闭画板事件
    /// </summary>
    public event Action? CloseRequested;

    partial void OnCurrentToolChanged(DrawingTool value)
    {
        OnPropertyChanged(nameof(IsPencilTool));
        OnPropertyChanged(nameof(IsLineTool));
        OnPropertyChanged(nameof(IsEraserTool));
    }

    [RelayCommand]
    private void ClearCanvas() => ClearRequested?.Invoke();

    [RelayCommand]
    private void CloseBoard() => CloseRequested?.Invoke();
}
