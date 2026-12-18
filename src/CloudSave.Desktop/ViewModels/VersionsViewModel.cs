using CloudSave.Core.Sync;
using CommunityToolkit.Mvvm.Input;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Una copia de las partidas guardada en la nube.</summary>
public sealed class VersionItem(RemoteBackup backup, bool isLatest)
{
    public RemoteBackup Backup { get; } = backup;
    public bool IsLatest { get; } = isLatest;

    public string WhenText
    {
        get
        {
            if (Backup.CreatedUtc == DateTime.MinValue) return L.T("Fecha desconocida");
            var local = Backup.CreatedUtc.ToLocalTime();
            return $"{char.ToUpper(GameCardViewModel.Relative(local)[0])}{GameCardViewModel.Relative(local)[1..]} · {local:g}";
        }
    }

    public string DetailText => (string.IsNullOrEmpty(Backup.Machine) ? L.T("Subida desde un PC desconocido") : L.T($"Subida desde {Backup.Machine}"))
                                + (IsLatest ? L.T(" · es la que usa la sincronización") : "");
}

/// <summary>Ventana «Versiones anteriores» de un juego: elige la copia que se restaurará.</summary>
public sealed partial class VersionsViewModel
{
    public VersionsViewModel(string gameName, IReadOnlyList<RemoteBackup> versions)
    {
        GameName = gameName;
        Versions = versions.Select((b, i) => new VersionItem(b, i == 0)).ToList();
    }

    public string GameName { get; }
    public string Heading => L.T($"Versiones de «{GameName}»");
    public IReadOnlyList<VersionItem> Versions { get; }

    /// <summary>Se dispara para cerrar la ventana con la copia elegida (o null).</summary>
    public event Action<VersionItem?>? CloseRequested;

    [RelayCommand]
    private void Restore(VersionItem? item) => CloseRequested?.Invoke(item);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(null);
}
