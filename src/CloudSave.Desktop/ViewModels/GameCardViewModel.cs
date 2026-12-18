using Avalonia.Media.Imaging;
using CloudSave.Core.Models;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;
using CommunityToolkit.Mvvm.ComponentModel;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.ViewModels;

public enum CardState { NotUploaded, Synced, Conflict, Error }

/// <summary>Un juego en la biblioteca y en la lista.</summary>
public partial class GameCardViewModel : ObservableObject
{
    public GameCardViewModel(Videogame game, MainWindowViewModel? owner = null, GameSyncStatus? status = null)
    {
        Game = game;
        Owner = owner;
        _status = status;
    }

    public Videogame Game { get; }

    /// <summary>Para que el menú contextual (fuera del árbol visual) llegue a los comandos.</summary>
    public MainWindowViewModel? Owner { get; }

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

    /// <summary>Se está sincronizando ahora este juego (desde la interfaz).</summary>
    [ObservableProperty]
    private bool _isSyncing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(State), nameof(BadgeText), nameof(StatusLine), nameof(StatusDetail),
        nameof(IsSynced), nameof(IsConflict), nameof(IsError), nameof(IsNotUploaded))]
    private GameSyncStatus? _status;

    public CardState State => Status?.Kind switch
    {
        SyncStatusKind.Conflict => CardState.Conflict,
        SyncStatusKind.Error => CardState.Error,
        SyncStatusKind.Ok => CardState.Synced,
        _ => UploadDate != null ? CardState.Synced : CardState.NotUploaded,
    };

    public bool IsSynced => State == CardState.Synced;
    public bool IsConflict => State == CardState.Conflict;
    public bool IsError => State == CardState.Error;
    public bool IsNotUploaded => State == CardState.NotUploaded;

    public string BadgeText => State switch
    {
        CardState.Synced => L.T("Sincronizado"),
        CardState.Conflict => L.T("Conflicto"),
        CardState.Error => L.T("Error"),
        _ => L.T("Sin subir"),
    };

    /// <summary>Línea corta bajo el nombre.</summary>
    public string StatusLine => State switch
    {
        CardState.Conflict => L.T("Elige qué versión conservar"),
        CardState.Error => L.T("No se pudo sincronizar"),
        CardState.Synced when LastSync is { } t => L.T($"Sincronizado {Relative(t)}"),
        CardState.Synced => L.T("Sincronizado"),
        _ => L.T("Aún no se ha subido"),
    };

    /// <summary>Texto del tooltip, con el mensaje completo.</summary>
    public string StatusDetail
    {
        get
        {
            var lines = new List<string>();
            if (Status != null)
            {
                var who = Status.Source == "worker" ? L.T("servicio") : L.T("aplicación");
                lines.Add($"{Status.Message} ({who}, {Status.AtUtc.ToLocalTime():g})");
            }
            if (!string.IsNullOrEmpty(PathSave)) lines.Add(L.T($"Partidas: {PathSave}"));
            return string.Join("\n", lines);
        }
    }

    private DateTime? LastSync => Status?.Kind == SyncStatusKind.Ok ? Status.AtUtc.ToLocalTime() : UploadDate;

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

    public static string Relative(DateTime local)
    {
        var diff = DateTime.Now - local;
        if (diff < TimeSpan.FromMinutes(1)) return L.T("ahora mismo");
        if (diff < TimeSpan.FromHours(1)) return L.T($"hace {(int)diff.TotalMinutes} min");
        if (diff < TimeSpan.FromDays(1)) return L.T($"hace {(int)diff.TotalHours} h");
        if (diff < TimeSpan.FromDays(7)) return L.T($"hace {(int)diff.TotalDays} d");
        return local.ToString("d");
    }
}
