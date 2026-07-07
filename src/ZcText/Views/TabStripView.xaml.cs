using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ZcText.ViewModels;

namespace ZcText.Views;

public sealed partial class TabStripView : UserControl
{
    private readonly MainViewModel _viewModel;

    public TabStripView()
    {
        InitializeComponent();
        _viewModel = App.GetService<MainViewModel>();
        DataContext = _viewModel;
    }

    private void OnAddTab(TabView sender, object args)
    {
        _viewModel.AddNewTab();
    }

    private void OnTabClose(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (args.Item is DocumentTabViewModel tab)
        {
            _viewModel.CloseTab(tab);
        }
    }

    private async void OnOpenFile(object sender, RoutedEventArgs e)
    {
        await _viewModel.OpenFileAsync();
    }

    private async void OnSaveFile(object sender, RoutedEventArgs e)
    {
        await _viewModel.SaveFileAsync();
    }

    private async void OnSaveAs(object sender, RoutedEventArgs e)
    {
        await _viewModel.SaveFileAsAsync();
    }
}
