using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZcText.Services;

namespace ZcText.ViewModels;

/// <summary>
/// 设置页面视图模型
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettingsService _settingsService;

    [ObservableProperty]
    private string _theme = "Default";

    [ObservableProperty]
    private double _fontSize = 14;

    [ObservableProperty]
    private string _fontFamily = "Consolas";

    [ObservableProperty]
    private bool _wordWrap = true;

    [ObservableProperty]
    private bool _showLineNumbers = true;

    [ObservableProperty]
    private bool _showMinimap = true;

    [ObservableProperty]
    private bool _autoSave;

    [ObservableProperty]
    private int _autoSaveInterval = 5; // 分钟

    [ObservableProperty]
    private bool _tabToSpaces;

    [ObservableProperty]
    private int _tabSize = 4;

    [ObservableProperty]
    private bool _highlightCurrentLine = true;

    [ObservableProperty]
    private bool _bracketMatching = true;

    [ObservableProperty]
    private bool _autoIndent = true;

    [ObservableProperty]
    private bool _trimTrailingWhitespace;

    [ObservableProperty]
    private bool _insertFinalNewline;

    [ObservableProperty]
    private string _lineEnding = "CRLF";

    [ObservableProperty]
    private string _defaultEncoding = "UTF-8";

    [ObservableProperty]
    private bool _isDirty;

    /// <summary>
    /// 可用主题列表
    /// </summary>
    public string[] AvailableThemes { get; } = ["Default", "Light", "Dark", "HighContrast"];

    /// <summary>
    /// 可用字体列表
    /// </summary>
    public string[] AvailableFonts { get; } =
    [
        "Consolas",
        "Courier New",
        "Lucida Console",
        "Monaco",
        "Menlo",
        "Source Code Pro",
        "Fira Code",
        "JetBrains Mono"
    ];

    /// <summary>
    /// 可用行尾符列表
    /// </summary>
    public string[] AvailableLineEndings { get; } = ["CRLF", "LF", "CR"];

    /// <summary>
    /// 可用编码列表
    /// </summary>
    public string[] AvailableEncodings { get; } =
    [
        "UTF-8",
        "UTF-8 with BOM",
        "UTF-16 LE",
        "UTF-16 BE",
        "ASCII",
        "GB2312",
        "GBK",
        "GB18030"
    ];

    /// <summary>
    /// 可用 Tab 大小列表
    /// </summary>
    public int[] AvailableTabSizes { get; } = [2, 4, 8];

    public SettingsViewModel(AppSettingsService settingsService)
    {
        _settingsService = settingsService;
        LoadSettings();
    }

    /// <summary>
    /// 从存储加载设置
    /// </summary>
    public void LoadSettings()
    {
        Theme = _settingsService.GetSetting(AppSettingsService.Keys.Theme, "Default");
        FontSize = _settingsService.GetSetting(AppSettingsService.Keys.FontSize, 14.0);
        FontFamily = _settingsService.GetSetting(AppSettingsService.Keys.FontFamily, "Consolas");
        WordWrap = _settingsService.GetSetting(AppSettingsService.Keys.WordWrap, true);
        ShowLineNumbers = _settingsService.GetSetting(AppSettingsService.Keys.ShowLineNumbers, true);

        // 加载扩展设置
        ShowMinimap = _settingsService.GetSetting("ShowMinimap", true);
        AutoSave = _settingsService.GetSetting("AutoSave", false);
        AutoSaveInterval = _settingsService.GetSetting("AutoSaveInterval", 5);
        TabToSpaces = _settingsService.GetSetting("TabToSpaces", false);
        TabSize = _settingsService.GetSetting("TabSize", 4);
        HighlightCurrentLine = _settingsService.GetSetting("HighlightCurrentLine", true);
        BracketMatching = _settingsService.GetSetting("BracketMatching", true);
        AutoIndent = _settingsService.GetSetting("AutoIndent", true);
        TrimTrailingWhitespace = _settingsService.GetSetting("TrimTrailingWhitespace", false);
        InsertFinalNewline = _settingsService.GetSetting("InsertFinalNewline", false);
        LineEnding = _settingsService.GetSetting("LineEnding", "CRLF");
        DefaultEncoding = _settingsService.GetSetting("DefaultEncoding", "UTF-8");

        IsDirty = false;
    }

    /// <summary>
    /// 保存所有设置
    /// </summary>
    [RelayCommand]
    public void SaveSettings()
    {
        _settingsService.SaveSetting(AppSettingsService.Keys.Theme, Theme);
        _settingsService.SaveSetting(AppSettingsService.Keys.FontSize, FontSize);
        _settingsService.SaveSetting(AppSettingsService.Keys.FontFamily, FontFamily);
        _settingsService.SaveSetting(AppSettingsService.Keys.WordWrap, WordWrap);
        _settingsService.SaveSetting(AppSettingsService.Keys.ShowLineNumbers, ShowLineNumbers);

        // 保存扩展设置
        _settingsService.SaveSetting("ShowMinimap", ShowMinimap);
        _settingsService.SaveSetting("AutoSave", AutoSave);
        _settingsService.SaveSetting("AutoSaveInterval", AutoSaveInterval);
        _settingsService.SaveSetting("TabToSpaces", TabToSpaces);
        _settingsService.SaveSetting("TabSize", TabSize);
        _settingsService.SaveSetting("HighlightCurrentLine", HighlightCurrentLine);
        _settingsService.SaveSetting("BracketMatching", BracketMatching);
        _settingsService.SaveSetting("AutoIndent", AutoIndent);
        _settingsService.SaveSetting("TrimTrailingWhitespace", TrimTrailingWhitespace);
        _settingsService.SaveSetting("InsertFinalNewline", InsertFinalNewline);
        _settingsService.SaveSetting("LineEnding", LineEnding);
        _settingsService.SaveSetting("DefaultEncoding", DefaultEncoding);

        IsDirty = false;
    }

    /// <summary>
    /// 重置为默认设置
    /// </summary>
    [RelayCommand]
    public void ResetToDefaults()
    {
        Theme = "Default";
        FontSize = 14;
        FontFamily = "Consolas";
        WordWrap = true;
        ShowLineNumbers = true;
        ShowMinimap = true;
        AutoSave = false;
        AutoSaveInterval = 5;
        TabToSpaces = false;
        TabSize = 4;
        HighlightCurrentLine = true;
        BracketMatching = true;
        AutoIndent = true;
        TrimTrailingWhitespace = false;
        InsertFinalNewline = false;
        LineEnding = "CRLF";
        DefaultEncoding = "UTF-8";

        IsDirty = true;
    }

    /// <summary>
    /// 撤销更改
    /// </summary>
    [RelayCommand]
    public void RevertChanges()
    {
        LoadSettings();
    }

    // 属性变化时标记为脏
    partial void OnThemeChanged(string value) => IsDirty = true;
    partial void OnFontSizeChanged(double value) => IsDirty = true;
    partial void OnFontFamilyChanged(string value) => IsDirty = true;
    partial void OnWordWrapChanged(bool value) => IsDirty = true;
    partial void OnShowLineNumbersChanged(bool value) => IsDirty = true;
    partial void OnShowMinimapChanged(bool value) => IsDirty = true;
    partial void OnAutoSaveChanged(bool value) => IsDirty = true;
    partial void OnAutoSaveIntervalChanged(int value) => IsDirty = true;
    partial void OnTabToSpacesChanged(bool value) => IsDirty = true;
    partial void OnTabSizeChanged(int value) => IsDirty = true;
    partial void OnHighlightCurrentLineChanged(bool value) => IsDirty = true;
    partial void OnBracketMatchingChanged(bool value) => IsDirty = true;
    partial void OnAutoIndentChanged(bool value) => IsDirty = true;
    partial void OnTrimTrailingWhitespaceChanged(bool value) => IsDirty = true;
    partial void OnInsertFinalNewlineChanged(bool value) => IsDirty = true;
    partial void OnLineEndingChanged(string value) => IsDirty = true;
    partial void OnDefaultEncodingChanged(string value) => IsDirty = true;
}
