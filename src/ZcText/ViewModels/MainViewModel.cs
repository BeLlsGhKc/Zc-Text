using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using ZcText.Models;
using ZcText.Services;

namespace ZcText.ViewModels;

/// <summary>
/// 主视图模型
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly FileService _fileService;
    private readonly TitleParser _titleParser;
    private readonly MinimapModelBuilder _minimapBuilder;
    private readonly AppSettingsService _settingsService;
    private readonly RecentFilesService _recentFilesService;

    [ObservableProperty]
    private DocumentTabViewModel? _currentTab;

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private int _lineNumber = 1;

    [ObservableProperty]
    private int _columnNumber = 1;

    [ObservableProperty]
    private string _encoding = "UTF-8";

    [ObservableProperty]
    private string _fileType = "纯文本";

    [ObservableProperty]
    private double _scrollPosition;

    [ObservableProperty]
    private double _viewportHeight;

    [ObservableProperty]
    private bool _isSettingsOpen;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _replaceText = "";

    [ObservableProperty]
    private bool _isSearchOpen;

    [ObservableProperty]
    private bool _caseSensitive;

    [ObservableProperty]
    private bool _wrapAround = true;

    [ObservableProperty]
    private bool _isDrawingBoardOpen;

    [ObservableProperty]
    private double _drawingBoardWidth;

    public ObservableCollection<DocumentTabViewModel> Tabs { get; } = [];

    /// <summary>
    /// 最近打开的文件列表（供 UI 绑定）
    /// </summary>
    public IReadOnlyList<RecentFileEntry> RecentFiles => _recentFilesService.GetRecentFiles();

    public MainViewModel(
        FileService fileService,
        TitleParser titleParser,
        MinimapModelBuilder minimapBuilder,
        AppSettingsService settingsService,
        RecentFilesService recentFilesService)
    {
        _fileService = fileService;
        _titleParser = titleParser;
        _minimapBuilder = minimapBuilder;
        _settingsService = settingsService;
        _recentFilesService = recentFilesService;

        // 监听最近文件变更
        _recentFilesService.RecentFilesChanged += (_, _) =>
            OnPropertyChanged(nameof(RecentFiles));

        // 默认打开一个新标签页
        AddNewTab();
    }

    /// <summary>
    /// 添加新标签页
    /// </summary>
    [RelayCommand]
    public void AddNewTab()
    {
        var tab = new DocumentTabViewModel(new DocumentTab(), _titleParser, _minimapBuilder);
        Tabs.Add(tab);
        CurrentTab = tab;
    }

    /// <summary>
    /// 关闭标签页
    /// </summary>
    [RelayCommand]
    public void CloseTab(DocumentTabViewModel? tab)
    {
        if (tab == null) return;

        // 如果有未保存的修改，提示用户
        // TODO: 实现保存提示对话框

        Tabs.Remove(tab);

        if (CurrentTab == tab)
        {
            CurrentTab = Tabs.LastOrDefault();
        }

        if (Tabs.Count == 0)
        {
            AddNewTab();
        }
    }

    /// <summary>
    /// 关闭当前标签页
    /// </summary>
    [RelayCommand]
    public void CloseCurrentTab()
    {
        CloseTab(CurrentTab);
    }

    /// <summary>
    /// 打开文件
    /// </summary>
    [RelayCommand]
    public async Task OpenFileAsync()
    {
        var window = App.MainWindow;
        var result = await _fileService.OpenFileAsync(window);

        if (result == null) return;

        OpenFileFromResult(result);
    }

    /// <summary>
    /// 从拖放数据打开文件
    /// </summary>
    public async Task OpenFromDropAsync(object? droppedData)
    {
        var result = await _fileService.OpenFromDropAsync(droppedData);
        if (result == null)
        {
            StatusText = "不支持的文件类型";
            return;
        }

        OpenFileFromResult(result);
    }

    /// <summary>
    /// 从拖放数据打开多个文件
    /// </summary>
    public async Task OpenMultipleFromDropAsync(object? droppedData)
    {
        var results = await _fileService.OpenMultipleFromDropAsync(droppedData);

        if (results.Count == 0)
        {
            StatusText = "没有可打开的文件";
            return;
        }

        foreach (var result in results)
        {
            OpenFileFromResult(result, switchToTab: false);
        }

        // 切换到最后一个打开的标签页
        CurrentTab = Tabs.LastOrDefault();
        StatusText = $"已打开 {results.Count} 个文件";
    }

    /// <summary>
    /// 从文件打开结果创建标签页
    /// </summary>
    private void OpenFileFromResult(FileOpenResult result, bool switchToTab = true)
    {
        var tab = new DocumentTabViewModel(new DocumentTab(), _titleParser, _minimapBuilder);

        // 设置文档属性
        tab.Document.FilePath = result.FilePath;
        tab.Document.Encoding = result.Encoding;
        tab.Document.FileSize = result.FileSize;
        tab.Document.LineEnding = Utils.TextEncodingDetector.DetectLineEnding(result.Content);

        tab.UpdateContent(result.Content);
        tab.Document.IsModified = false;

        Tabs.Add(tab);

        if (switchToTab)
            CurrentTab = tab;

        // 记录到最近文件
        _recentFilesService.AddFile(result.FilePath, result.Encoding);

        Encoding = result.Encoding;
        StatusText = $"已打开: {Path.GetFileName(result.FilePath)}";
    }

    /// <summary>
    /// 打开最近文件
    /// </summary>
    [RelayCommand]
    public async Task OpenRecentFileAsync(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        if (!File.Exists(filePath))
        {
            StatusText = "文件不存在";
            _recentFilesService.RemoveFile(filePath);
            return;
        }

        var result = await _fileService.ReadFileWithEncodingAsync(filePath);
        if (result == null)
        {
            StatusText = "无法打开文件";
            return;
        }

        OpenFileFromResult(result);
    }

    /// <summary>
    /// 保存文件
    /// </summary>
    [RelayCommand]
    public async Task SaveFileAsync()
    {
        if (CurrentTab == null) return;

        var window = App.MainWindow;

        if (string.IsNullOrEmpty(CurrentTab.Document.FilePath))
        {
            // 需要另存为
            await SaveFileAsAsync();
            return;
        }

        var success = await _fileService.SaveFileAsync(
            CurrentTab.Document.FilePath,
            CurrentTab.Document.Text);

        if (success)
        {
            CurrentTab.Document.IsModified = false;
            StatusText = "文件已保存";
        }
        else
        {
            StatusText = "保存失败";
        }
    }

    /// <summary>
    /// 另存为
    /// </summary>
    [RelayCommand]
    public async Task SaveFileAsAsync()
    {
        if (CurrentTab == null) return;

        var window = App.MainWindow;
        var filePath = await _fileService.SaveFileAsAsync(window, CurrentTab.Document.Text);

        if (filePath == null) return;

        CurrentTab.Document.FilePath = filePath;
        CurrentTab.Document.IsModified = false;

        // 记录到最近文件
        _recentFilesService.AddFile(filePath, CurrentTab.Document.Encoding);

        OnPropertyChanged(nameof(CurrentTab));
        StatusText = "文件已保存";
    }

    /// <summary>
    /// 更新文档内容
    /// </summary>
    public void UpdateDocument(string text)
    {
        if (CurrentTab == null) return;

        CurrentTab.UpdateContent(text);
    }

    /// <summary>
    /// 更新滚动位置
    /// </summary>
    public void UpdateScrollPosition(double verticalOffset, double viewportHeight)
    {
        ScrollPosition = verticalOffset;
        ViewportHeight = viewportHeight;

        CurrentTab?.UpdateScrollPosition(verticalOffset, viewportHeight);
    }

    /// <summary>
    /// 更新光标位置
    /// </summary>
    public void UpdateCursorPosition(int line, int column)
    {
        LineNumber = line;
        ColumnNumber = column;
    }

    /// <summary>
    /// 切换设置面板
    /// </summary>
    [RelayCommand]
    public void ToggleSettings()
    {
        IsSettingsOpen = !IsSettingsOpen;
    }

    /// <summary>
    /// 切换画板
    /// </summary>
    [RelayCommand]
    public void ToggleDrawingBoard()
    {
        IsDrawingBoardOpen = !IsDrawingBoardOpen;
    }

    /// <summary>
    /// 关闭画板
    /// </summary>
    [RelayCommand]
    public void CloseDrawingBoard()
    {
        IsDrawingBoardOpen = false;
    }

    /// <summary>
    /// 关闭设置面板
    /// </summary>
    [RelayCommand]
    public void CloseSettings()
    {
        IsSettingsOpen = false;
    }

    /// <summary>
    /// 切换搜索面板
    /// </summary>
    [RelayCommand]
    public void ToggleSearch()
    {
        IsSearchOpen = !IsSearchOpen;
        if (!IsSearchOpen)
        {
            SearchText = "";
        }
    }

    /// <summary>
    /// 关闭搜索面板
    /// </summary>
    [RelayCommand]
    public void CloseSearch()
    {
        IsSearchOpen = false;
        SearchText = "";
    }

    /// <summary>
    /// 查找下一个
    /// </summary>
    [RelayCommand]
    public void FindNext()
    {
        if (CurrentTab == null || string.IsNullOrEmpty(SearchText)) return;

        var found = CurrentTab.FindText(SearchText, CaseSensitive, WrapAround, forward: true);
        if (found)
        {
            StatusText = "已找到匹配项";
        }
        else
        {
            StatusText = "未找到匹配项";
        }
    }

    /// <summary>
    /// 查找上一个
    /// </summary>
    [RelayCommand]
    public void FindPrevious()
    {
        if (CurrentTab == null || string.IsNullOrEmpty(SearchText)) return;

        var found = CurrentTab.FindText(SearchText, CaseSensitive, WrapAround, forward: false);
        if (found)
        {
            StatusText = "已找到匹配项";
        }
        else
        {
            StatusText = "未找到匹配项";
        }
    }

    /// <summary>
    /// 替换当前匹配项
    /// </summary>
    [RelayCommand]
    public void Replace()
    {
        if (CurrentTab == null || string.IsNullOrEmpty(SearchText)) return;

        CurrentTab.ReplaceSelectedText(ReplaceText);
        StatusText = "已替换";
        // 自动查找下一个
        FindNext();
    }

    /// <summary>
    /// 全部替换
    /// </summary>
    [RelayCommand]
    public void ReplaceAll()
    {
        if (CurrentTab == null || string.IsNullOrEmpty(SearchText)) return;

        var count = CurrentTab.ReplaceAllText(SearchText, ReplaceText, CaseSensitive);
        StatusText = $"已替换 {count} 处";
    }

    /// <summary>
    /// 跳转到指定行
    /// </summary>
    [RelayCommand]
    public void GoToLine(int lineNumber)
    {
        if (CurrentTab == null) return;

        CurrentTab.JumpToLine(lineNumber - 1); // 转换为 0 索引
        LineNumber = lineNumber;
        StatusText = $"已跳转到第 {lineNumber} 行";
    }

    /// <summary>
    /// 新建文件
    /// </summary>
    [RelayCommand]
    public void NewFile()
    {
        AddNewTab();
        StatusText = "新文件";
    }

    /// <summary>
    /// 关闭所有标签页
    /// </summary>
    [RelayCommand]
    public void CloseAllTabs()
    {
        Tabs.Clear();
        AddNewTab();
        StatusText = "已关闭所有标签页";
    }

    /// <summary>
    /// 关闭其他标签页
    /// </summary>
    [RelayCommand]
    public void CloseOtherTabs()
    {
        if (CurrentTab == null) return;

        var current = CurrentTab;
        Tabs.Clear();
        Tabs.Add(current);
        CurrentTab = current;
        StatusText = "已关闭其他标签页";
    }

    /// <summary>
    /// 切换到下一个标签页
    /// </summary>
    [RelayCommand]
    public void NextTab()
    {
        if (Tabs.Count <= 1 || CurrentTab == null) return;

        var index = Tabs.IndexOf(CurrentTab);
        if (index < Tabs.Count - 1)
        {
            CurrentTab = Tabs[index + 1];
        }
        else
        {
            CurrentTab = Tabs[0]; // 循环到第一个
        }
    }

    /// <summary>
    /// 切换到上一个标签页
    /// </summary>
    [RelayCommand]
    public void PreviousTab()
    {
        if (Tabs.Count <= 1 || CurrentTab == null) return;

        var index = Tabs.IndexOf(CurrentTab);
        if (index > 0)
        {
            CurrentTab = Tabs[index - 1];
        }
        else
        {
            CurrentTab = Tabs[^1]; // 循环到最后一个
        }
    }

    /// <summary>
    /// 复制当前文件路径
    /// </summary>
    [RelayCommand]
    public void CopyFilePath()
    {
        if (CurrentTab == null || string.IsNullOrEmpty(CurrentTab.Document.FilePath)) return;

        // 使用 Windows 剪贴板 API
        var dataPackage = new Windows.ApplicationModel.DataTransfer.DataPackage();
        dataPackage.SetText(CurrentTab.Document.FilePath);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(dataPackage);
        StatusText = "已复制文件路径";
    }

    /// <summary>
    /// 打开设置页面
    /// </summary>
    [RelayCommand]
    public void OpenSettings()
    {
        IsSettingsOpen = true;
    }

    /// <summary>
    /// 切换自动换行
    /// </summary>
    [RelayCommand]
    public void ToggleWordWrap()
    {
        var current = _settingsService.GetSetting(AppSettingsService.Keys.WordWrap, true);
        _settingsService.SaveSetting(AppSettingsService.Keys.WordWrap, !current);
        StatusText = current ? "已关闭自动换行" : "已开启自动换行";
    }

    /// <summary>
    /// 切换行号显示
    /// </summary>
    [RelayCommand]
    public void ToggleLineNumbers()
    {
        var current = _settingsService.GetSetting(AppSettingsService.Keys.ShowLineNumbers, true);
        _settingsService.SaveSetting(AppSettingsService.Keys.ShowLineNumbers, !current);
        StatusText = current ? "已隐藏行号" : "已显示行号";
    }

    /// <summary>
    /// 放大字体
    /// </summary>
    [RelayCommand]
    public void ZoomIn()
    {
        var currentSize = _settingsService.GetSetting(AppSettingsService.Keys.FontSize, 14.0);
        var newSize = Math.Min(currentSize + 2, 72);
        _settingsService.SaveSetting(AppSettingsService.Keys.FontSize, newSize);
        StatusText = $"字体大小: {newSize}";
    }

    /// <summary>
    /// 缩小字体
    /// </summary>
    [RelayCommand]
    public void ZoomOut()
    {
        var currentSize = _settingsService.GetSetting(AppSettingsService.Keys.FontSize, 14.0);
        var newSize = Math.Max(currentSize - 2, 8);
        _settingsService.SaveSetting(AppSettingsService.Keys.FontSize, newSize);
        StatusText = $"字体大小: {newSize}";
    }

    /// <summary>
    /// 重置字体大小
    /// </summary>
    [RelayCommand]
    public void ResetZoom()
    {
        _settingsService.SaveSetting(AppSettingsService.Keys.FontSize, 14.0);
        StatusText = "字体大小已重置为 14";
    }
}
