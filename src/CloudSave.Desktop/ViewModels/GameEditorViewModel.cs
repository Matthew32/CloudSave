using CloudSave.Core.Services;
using CloudSave.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Añadir o modificar un juego (antes Form2).</summary>
public partial class GameEditorViewModel : ObservableObject
{
    private readonly GameService _games;
    private readonly IDialogService _dialogs;
    private readonly long? _id;

    /// <summary>Se dispara para cerrar la ventana; true si hubo cambios.</summary>
    public event Action<bool>? CloseRequested;

    public GameEditorViewModel(GameService games, IDialogService dialogs, GameCardViewModel? existing = null)
    {
        _games = games;
        _dialogs = dialogs;
        if (existing != null)
        {
            _id = existing.Id;
            _originalName = existing.Name;
            _name = existing.Name;
            _path = existing.Path ?? "";
            _pathSave = existing.PathSave ?? "";
        }
    }

    public bool IsNew => _id == null;
    public string Title => IsNew ? "Añadir juego · CloudSave" : "Editar juego · CloudSave";
    public string Heading => IsNew ? "Añadir juego" : $"Editar «{_originalName}»";
    private readonly string _originalName = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _path = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _pathSave = "";

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(DeleteCommand))]
    private bool _isBusy;

    // La carpeta del juego es opcional: lo que se sincroniza es la de partidas
    private bool CanSave() => !IsBusy && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(PathSave);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            if (IsNew)
                await _games.AddGameAsync(Name, Path, PathSave);
            else
                await _games.UpdateGameAsync(_id!.Value, Name, Path, PathSave);
            CloseRequested?.Invoke(true);
        });
    }

    private bool CanDelete() => !IsNew && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (!await _dialogs.ConfirmAsync("Borrar juego", $"¿Borrar \"{Name}\" de CloudSave?"))
            return;
        var alsoDrive = await _dialogs.ConfirmAsync("Borrar juego",
            "¿Borrar también su carpeta (y las partidas subidas) de Google Drive?");

        await RunAsync(async () =>
        {
            await _games.DeleteGameAsync(_id!.Value, alsoDrive);
            CloseRequested?.Invoke(true);
        });
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);

    [RelayCommand]
    private async Task BrowsePathAsync()
    {
        var folder = await _dialogs.PickFolderAsync("Carpeta del juego", Path);
        if (folder != null) Path = folder;
    }

    [RelayCommand]
    private async Task BrowsePathSaveAsync()
    {
        var folder = await _dialogs.PickFolderAsync("Carpeta de partidas guardadas", PathSave);
        if (folder != null) PathSave = folder;
    }

    private async Task RunAsync(Func<Task> action)
    {
        Error = null;
        IsBusy = true;
        try
        {
            await action();
        }
        catch (CloudSaveException e)
        {
            Error = e.Message;
        }
        catch (Exception e)
        {
            Error = "Error: " + e.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
