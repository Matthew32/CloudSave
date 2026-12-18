using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using CloudSave.Desktop.ViewModels;
using CloudSave.Desktop.Views;

namespace CloudSave.Desktop.Services;

/// <summary>Diálogos que los ViewModels pueden pedir sin conocer las ventanas.</summary>
public interface IDialogService
{
    Task<bool> ShowEditorAsync(GameEditorViewModel editor);
    Task<bool> ConfirmAsync(string title, string message);
    Task ShowMessageAsync(string title, string message);
    Task<string?> PickFolderAsync(string title, string? startPath = null);
}

public sealed class DialogService(Window owner) : IDialogService
{
    public async Task<bool> ShowEditorAsync(GameEditorViewModel editor)
    {
        var window = new GameEditorWindow { DataContext = editor };
        editor.CloseRequested += saved => window.Close(saved);
        return await window.ShowDialog<bool>(owner);
    }

    public Task<bool> ConfirmAsync(string title, string message) => ShowSimpleAsync(title, message, withCancel: true);

    public Task ShowMessageAsync(string title, string message) => ShowSimpleAsync(title, message, withCancel: false);

    public async Task<string?> PickFolderAsync(string title, string? startPath = null)
    {
        // Busca la ventana activa para que el selector salga encima del editor
        var top = TopLevel.GetTopLevel(ActiveWindow()) ?? owner;

        IStorageFolder? start = null;
        if (!string.IsNullOrWhiteSpace(startPath) && Directory.Exists(startPath))
            start = await top.StorageProvider.TryGetFolderFromPathAsync(startPath);

        var result = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        return result.Count > 0 ? result[0].TryGetLocalPath() : null;
    }

    private Window ActiveWindow() =>
        owner.OwnedWindows.LastOrDefault(w => w.IsActive) ?? owner.OwnedWindows.LastOrDefault() ?? owner;

    private async Task<bool> ShowSimpleAsync(string title, string message, bool withCancel)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var ok = new Button { Content = withCancel ? "Sí" : "Aceptar", IsDefault = true, MinWidth = 80 };
        ok.Click += (_, _) => dialog.Close(true);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };
        if (withCancel)
        {
            var cancel = new Button { Content = "No", IsCancel = true, MinWidth = 80 };
            cancel.Click += (_, _) => dialog.Close(false);
            buttons.Children.Add(cancel);
        }
        buttons.Children.Add(ok);

        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                buttons,
            },
        };

        return await dialog.ShowDialog<bool>(ActiveWindow());
    }
}
