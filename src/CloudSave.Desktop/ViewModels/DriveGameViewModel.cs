using CloudSave.Core.Services;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Juego que está en Google Drive (de otro PC) pero no en este.</summary>
public sealed class DriveGameViewModel(DriveGame game, MainWindowViewModel owner)
{
    public DriveGame Game { get; } = game;
    public MainWindowViewModel Owner { get; } = owner;
    public string Name => Game.Name;

    public string Detail => Game.LastUploadUtc is { } t
        ? $"Partidas subidas {GameCardViewModel.Relative(t.ToLocalTime())}" + (Game.Machine is { } m ? $" desde {m}" : "") +
          ". Pulsa para añadirlo a este PC y descargarlas."
        : "Todavía no tiene partidas subidas. Pulsa para añadirlo a este PC.";
}
