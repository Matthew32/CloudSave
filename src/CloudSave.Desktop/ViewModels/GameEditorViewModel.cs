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
    private readonly CoverService? _covers;
    private readonly long? _id;
    // Portada de la sugerencia elegida (y para qué nombre), para guardarla al aceptar
    private GameSuggestion? _chosen;

    /// <summary>Se dispara para cerrar la ventana; true si hubo cambios.</summary>
    public event Action<bool>? CloseRequested;

    public GameEditorViewModel(GameService games, IDialogService dialogs, GameCardViewModel? existing = null,
        CoverService? covers = null, DriveGame? fromDrive = null)
    {
        _games = games;
        _dialogs = dialogs;
        _covers = covers;
        SearchGames = SearchGamesAsync;
        if (existing != null)
        {
            _id = existing.Id;
            _originalName = existing.Name;
            _name = existing.Name;
            _path = existing.Path ?? "";
            _pathSave = existing.PathSave ?? "";
        }
        else if (fromDrive != null)
        {
            // Juego añadido en otro PC: el nombre tiene que ser el de su carpeta en Drive
            _fromDrive = fromDrive;
            _name = fromDrive.Name;
            _pathSave = fromDrive.SuggestedSavePath ?? "";
        }
    }

    private readonly DriveGame? _fromDrive;
    public bool IsFromDrive => _fromDrive != null;
    public bool CanEditName => !IsFromDrive;

    public string PathSaveHint => _fromDrive switch
    {
        { SuggestedSavePath: not null } =>
            "Es la carpeta que usa tu otro PC. Compruébala: el juego puede guardar en otro sitio en este equipo.",
        not null => "Elige dónde guarda este juego las partidas en este PC.",
        _ => "Puedes usar ~ para tu carpeta personal. Es la carpeta que se sincroniza.",
    };

    public bool IsNew => _id == null;
    public string Title => IsNew ? "Añadir juego · CloudSave" : "Editar juego · CloudSave";
    public string Heading => _fromDrive != null ? $"Añadir «{_fromDrive.Name}» a este PC"
        : IsNew ? "Añadir juego" : $"Editar «{_originalName}»";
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

    // ---------------------------------------------------------------- Sugerencias de IGDB

    public bool CanSuggest => _covers?.IsConfigured == true;
    public string NameHint => IsFromDrive
        ? "Es el nombre de su carpeta en Google Drive: así este PC usa las partidas que ya subiste."
        : CanSuggest
            ? "Escribe y elige el juego en la lista: así se usa su nombre exacto y su portada."
            : "Se usa para buscar la portada y nombrar la carpeta en Drive.";

    /// <summary>Lo llama el cuadro de nombre mientras se escribe.</summary>
    public Func<string?, CancellationToken, Task<IEnumerable<object>>> SearchGames { get; }

    private async Task<IEnumerable<object>> SearchGamesAsync(string? text, CancellationToken ct)
    {
        if (_covers == null || IsFromDrive || string.IsNullOrWhiteSpace(text)) return [];
        var results = (await _covers.SearchAsync(text, ct)).Select(s => new GameSuggestionViewModel(s)).ToList();
        foreach (var r in results)
            _ = r.LoadThumbAsync(ct);
        return results;
    }

    [ObservableProperty]
    private object? _selectedSuggestion;

    partial void OnSelectedSuggestionChanged(object? value)
    {
        if (value is not GameSuggestionViewModel s) return;
        _chosen = s.Suggestion;
        Name = s.Name;
    }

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
            await SaveChosenCoverAsync();
            CloseRequested?.Invoke(true);
        });
    }

    /// <summary>Si se eligió una sugerencia (y no se cambió el nombre después), se guarda su portada.</summary>
    private async Task SaveChosenCoverAsync()
    {
        if (_covers == null || _chosen?.ImageId == null || _chosen.Name != Name.Trim()) return;
        try
        {
            await _covers.SaveCoverAsync(_chosen.Name, _chosen.ImageId);
        }
        catch (Exception) { /* sin portada: se buscará la habitual al cargar */ }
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
