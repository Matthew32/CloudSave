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
    /// <summary>Muestra varias opciones; devuelve el índice elegido o -1 si se cierra.</summary>
    Task<int> ChooseAsync(string title, string message, params string[] options);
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

    public async Task<bool> ConfirmAsync(string title, string message) =>
        await ChooseAsync(title, message, "No", "Sí") == 1;

    public Task ShowMessageAsync(string title, string message) => ChooseAsync(title, message, "Aceptar");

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

    public async Task<int> ChooseAsync(string title, string message, params string[] options)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };
        for (var i = 0; i < options.Length; i++)
        {
            var index = i;
            var button = new Button
            {
                Content = options[i],
                MinWidth = 80,
                IsDefault = i == options.Length - 1, // la última opción es la principal
                IsCancel = i == 0 && options.Length > 1, // la primera es "cancelar" (tecla Escape)
            };
            if (button.IsDefault) button.Classes.Add("accent");
            button.Click += (_, _) => dialog.Close(index);
            buttons.Children.Add(button);
        }

        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new SelectableTextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                buttons,
            },
        };

        // Cerrar con la X o Escape devuelve -1
        return await dialog.ShowDialog<int?>(ActiveWindow()) ?? -1;
    }
}
