using Avalonia.Media.Imaging;
using CloudSave.Core.Models;
using CloudSave.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Un juego en la cuadrícula de portadas y en la lista.</summary>
public partial class GameCardViewModel(Videogame game, MainWindowViewModel? owner = null) : ObservableObject
{
    public Videogame Game { get; } = game;

    /// <summary>Para que el menú contextual (fuera del árbol visual) llegue a los comandos.</summary>
    public MainWindowViewModel? Owner { get; } = owner;

    public string SyncText => UploadDate is { } d ? $"Subido {d:g}" : "Sin subir";

    public long Id => Game.Id;
    public string Name => Game.Name;
    public string? Path => Game.Path;
    public string? PathSave => Game.PathSave;
    public DateTime Created => Game.Created;
    public DateTime? Updated => Game.Updated;
    public DateTime? UploadDate => Game.UploadDate;
    public bool Upload => Game.Upload;

    [ObservableProperty]
    private Bitmap? _cover;

    [ObservableProperty]
    private bool _isLoadingCover;

    /// <summary>Iniciales que se muestran si no hay portada.</summary>
    public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(w => char.ToUpperInvariant(w[0])));

    public async Task LoadCoverAsync(CoverService covers)
    {
        IsLoadingCover = true;
        try
        {
            var path = await covers.GetCoverPathAsync(Name);
            if (path != null)
                Cover = await Task.Run(() => new Bitmap(path));
        }
        catch
        {
            // Sin portada: se muestran las iniciales. No es un error para el usuario.
        }
        finally
        {
            IsLoadingCover = false;
        }
    }
}
