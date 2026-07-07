using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using ZcText.Services;
using ZcText.ViewModels;

namespace ZcText;

public partial class App : Application
{
    private static Window? _window;
    private static IServiceProvider? _serviceProvider;

    public static IServiceProvider ServiceProvider =>
        _serviceProvider ?? throw new InvalidOperationException("服务提供者未初始化");

    public static Window MainWindow =>
        _window ?? throw new InvalidOperationException("主窗口未初始化");

    public App()
    {
        try
        {
            InitializeComponent();
            ConfigureServices();
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "zctext_init_error.log"), ex.ToString());
            throw;
        }
    }

    private void ConfigureServices()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        var services = new ServiceCollection();

        services.AddSingleton<FileService>();
        services.AddSingleton<TitleParser>();
        services.AddSingleton<MinimapModelBuilder>();
        services.AddSingleton<AppSettingsService>();
        services.AddSingleton<RecentFilesService>();

        services.AddTransient<MainViewModel>();
        services.AddTransient<DocumentTabViewModel>();
        services.AddTransient<MinimapViewModel>();
        services.AddSingleton<DrawingBoardViewModel>();

        _serviceProvider = services.BuildServiceProvider();
    }

    public static T GetService<T>() where T : class
    {
        return ServiceProvider.GetRequiredService<T>();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _window = new MainWindow();
            _window.Activate();
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "zctext_launch_error.log"), ex.ToString());
            throw;
        }
    }
}
