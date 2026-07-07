using Microsoft.UI.Xaml.Controls;
using ZcText.ViewModels;

namespace ZcText.Views;

public sealed partial class StatusBarView : UserControl
{
    private readonly MainViewModel _viewModel;

    public StatusBarView()
    {
        InitializeComponent();
        _viewModel = App.GetService<MainViewModel>();
        DataContext = _viewModel;
    }
}
