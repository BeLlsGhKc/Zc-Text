using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ZcText.Controls;
using ZcText.Models;
using ZcText.ViewModels;

namespace ZcText.Views;

public sealed partial class EditorView : UserControl
{
    private readonly MainViewModel _viewModel;
    private DocumentTabViewModel? _currentTab;

    public EditorView()
    {
        InitializeComponent();
        _viewModel = App.GetService<MainViewModel>();
        DataContext = _viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        EditorTextBox.TextChanged += OnTextChanged;
        EditorScrollViewer.ViewChanged += OnScrollChanged;
        EditorTextBox.SelectionChanged += OnSelectionChanged;
        Minimap.TitleClicked += OnMinimapTitleClicked;
        Minimap.ScrollToPosition += OnMinimapScrollToPosition;

        SubscribeToTab(_viewModel.CurrentTab);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentTab))
        {
            UnsubscribeFromTab(_currentTab);
            SubscribeToTab(_viewModel.CurrentTab);
            if (_viewModel.CurrentTab != null)
            {
                EditorTextBox.Text = _viewModel.CurrentTab.Content;
            }
        }
    }

    private void SubscribeToTab(DocumentTabViewModel? tab)
    {
        _currentTab = tab;
        if (tab == null) return;
        tab.JumpToLineRequested += OnJumpToLineRequested;
        EditorTextBox.Text = tab.Content;

        // 绑定缩略滚动条
        if (tab.Minimap != null)
        {
            Minimap.DataContext = tab.Minimap;
            // 初始化缩略图内容
            tab.Minimap.UpdateContent(tab.Content);
            DispatcherQueue.TryEnqueue(RefreshMinimapMetrics);
        }
    }

    private void UnsubscribeFromTab(DocumentTabViewModel? tab)
    {
        if (tab == null) return;
        tab.JumpToLineRequested -= OnJumpToLineRequested;
    }

    private void OnJumpToLineRequested(object? sender, JumpToLineEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            var lineHeight = EditorTextBox.FontSize * 1.5;
            var targetOffset = e.LineIndex * lineHeight;
            EditorScrollViewer.ChangeView(null, targetOffset, null, false);
            EditorTextBox.SelectionStart = e.CharOffset;
            EditorTextBox.SelectionLength = 0;
            EditorTextBox.Focus(FocusState.Programmatic);
        });
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        string text = EditorTextBox.Text ?? string.Empty;

        _viewModel.UpdateDocument(text);

        if (_currentTab?.Minimap != null)
        {
            _currentTab.Minimap.UpdateContent(text);
            DispatcherQueue.TryEnqueue(RefreshMinimapMetrics);
        }
    }

    private void OnScrollChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        RefreshMinimapMetrics();
        _viewModel.UpdateScrollPosition(EditorScrollViewer.VerticalOffset, EditorScrollViewer.ViewportHeight);
    }

    private void RefreshMinimapMetrics()
    {
        if (_currentTab?.Minimap == null) return;

        if (EditorScrollViewer.ExtentHeight > 0)
        {
            _currentTab.Minimap.SetTotalHeight(EditorScrollViewer.ExtentHeight);
        }

        _currentTab.Minimap.UpdateViewport(
            EditorScrollViewer.VerticalOffset,
            EditorScrollViewer.ViewportHeight);
    }

    private void OnSelectionChanged(object sender, RoutedEventArgs e)
    {
        var text = EditorTextBox.Text;
        var pos = EditorTextBox.SelectionStart;
        var line = 1;
        var col = 1;
        for (int i = 0; i < pos && i < text.Length; i++)
        {
            if (text[i] == '\n') { line++; col = 1; }
            else col++;
        }
        _viewModel.UpdateCursorPosition(line, col);
    }

    private void OnMinimapTitleClicked(object? sender, TitleMarker marker)
    {
        var lineHeight = EditorTextBox.FontSize * 1.5;
        MinimapAnimationHelper.SmoothScrollTo(EditorScrollViewer, marker.LineIndex * lineHeight);
    }

    private void OnMinimapScrollToPosition(object? sender, double targetOffset)
    {
        MinimapAnimationHelper.SmoothScrollTo(EditorScrollViewer, targetOffset);
    }
}
