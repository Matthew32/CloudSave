using CloudSave.Core.Services;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Juego que está en Google Drive (de otro PC) pero no en este.</summary>
public sealed class DriveGameViewModel(DriveGame game, MainWindowViewModel owner)
{
    public DriveGame Game { get; } = game;
    public MainWindowViewModel Owner { get; } = owner;
    public string Name => Game.Name;

    public string Detail => Game.LastUploadUtc is { } t
        ? Game.Machine is { } m
            ? L.T($"Partidas subidas {GameCardViewModel.Relative(t.ToLocalTime())} desde {m}. Pulsa para añadirlo a este PC y descargarlas.")
            : L.T($"Partidas subidas {GameCardViewModel.Relative(t.ToLocalTime())}. Pulsa para añadirlo a este PC y descargarlas.")
        : L.T("Todavía no tiene partidas subidas. Pulsa para añadirlo a este PC.");
}
