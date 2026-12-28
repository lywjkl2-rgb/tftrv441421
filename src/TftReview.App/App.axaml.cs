using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TftReview.App.ViewModels;
using TftReview.App.Views;
using TftReview.Core;

namespace TftReview.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = new MainViewModel(AppPaths.Default, live: true) };
        base.OnFrameworkInitializationCompleted();
    }
}
