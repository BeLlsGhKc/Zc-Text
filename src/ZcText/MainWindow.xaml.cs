using Microsoft.UI.Xaml;
using ZcText.Services;
using ZcText.ViewModels;

namespace ZcText;

public sealed partial class MainWindow : Window
{
    private readonly AppSettingsService _settings;
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _settings = App.GetService<AppSettingsService>();

        // 设置窗口标题
        Title = "Zc-Text";

        // 启用 Mica 背景材质（Win11 风格）
        SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();

        // 从设置中恢复主题
        RestoreTheme();

        // 绑定 ViewModel
        _viewModel = App.GetService<MainViewModel>();

        // 订阅属性变更通知
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // 订阅画板关闭请求
        DrawingBoard.CloseRequested += OnDrawingBoardCloseRequested;

        // 监听内容区域大小变化
        if (Content is FrameworkElement rootElement)
        {
            rootElement.SizeChanged += OnRootSizeChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsDrawingBoardOpen))
        {
            UpdateDrawingBoardLayout();
        }
    }

    private void OnDrawingBoardCloseRequested()
    {
        if (_viewModel != null)
        {
            _viewModel.IsDrawingBoardOpen = false;
        }
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_viewModel?.IsDrawingBoardOpen == true)
        {
            UpdateDrawingBoardLayout();
        }
    }

    private void UpdateDrawingBoardLayout()
    {
        if (_viewModel == null) return;

        if (_viewModel.IsDrawingBoardOpen)
        {
            // 计算画板宽度：窗口宽度 / 3，最小 240px
            var rootWidth = (Content as FrameworkElement)?.ActualWidth ?? 0;
            var boardWidth = Math.Max(rootWidth / 3.0, 240);

            // 画板不超过 60% 窗口宽度
            if (boardWidth > rootWidth * 0.6)
            {
                _viewModel.IsDrawingBoardOpen = false;
                return;
            }

            _viewModel.DrawingBoardWidth = boardWidth;

            DrawingBoardColumn.Width = new GridLength(boardWidth);
            DrawingBoard.Visibility = Visibility.Visible;
        }
        else
        {
            DrawingBoardColumn.Width = new GridLength(0);
            DrawingBoard.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// 从设置中恢复主题偏好
    /// </summary>
    private void RestoreTheme()
    {
        var savedTheme = _settings.GetSetting(AppSettingsService.Keys.Theme, "Default");
        ApplyTheme(savedTheme);
    }

    /// <summary>
    /// 应用指定主题：Default（跟随系统）、Light、Dark
    /// </summary>
    public void ApplyTheme(string? theme)
    {
        if (Content is FrameworkElement root)
        {
            root.RequestedTheme = theme switch
            {
                "Light" => ElementTheme.Light,
                "Dark" => ElementTheme.Dark,
                _ => ElementTheme.Default
            };
        }
    }

    /// <summary>
    /// 切换主题并保存设置
    /// </summary>
    public void SwitchTheme(string theme)
    {
        _settings.SaveSetting(AppSettingsService.Keys.Theme, theme);
        ApplyTheme(theme);
    }
}
