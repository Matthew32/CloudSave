using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CloudSave.Core.Configuration;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;
using CloudSave.Desktop.Services;
using CloudSave.Desktop.ViewModels;
using CloudSave.Desktop.Views;

namespace CloudSave.Desktop;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var options = CloudSaveOptions.Load();
            var drive = new GoogleDriveService(options.Google);
            var syncState = new SyncStateStore();
            var syncStatus = new SyncStatusStore();
            var games = new GameService(drive, options.Google, syncState: syncState, syncStatus: syncStatus);
            var covers = new CoverService(options.Igdb);
            var sync = new SaveSyncService(new DriveSaveRemote(drive), syncState, options.Sync)
            {
                Status = syncStatus,
                Source = "gui",
            };

            var window = new MainWindow();
            var dialogs = new DialogService(window);
            var vm = new MainWindowViewModel(games, covers, dialogs, options, sync, syncStatus, UiSettings.Load());
            window.DataContext = vm;
            window.Opened += async (_, _) => await vm.InitializeAsync();

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
