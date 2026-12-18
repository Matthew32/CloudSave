using Avalonia.Media.Imaging;
using CloudSave.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Juego sugerido al escribir el nombre (de IGDB), con su miniatura.</summary>
public partial class GameSuggestionViewModel(GameSuggestion suggestion) : ObservableObject
{
    public GameSuggestion Suggestion { get; } = suggestion;
    public string Name => Suggestion.Name;
    public string YearText => Suggestion.Year is { } y ? y.ToString() : L.T("Sin fecha");

    [ObservableProperty]
    private Bitmap? _thumb;

    public async Task LoadThumbAsync(CancellationToken ct)
    {
        if (Suggestion.ImageId == null) return;
        var bytes = await CoverService.DownloadThumbnailAsync(Suggestion.ImageId, ct);
        if (bytes == null || ct.IsCancellationRequested) return;
        try
        {
            Thumb = await Task.Run(() => new Bitmap(new MemoryStream(bytes)), ct);
        }
        catch (Exception) { /* imagen dañada: se queda sin miniatura */ }
    }

    // AutoCompleteBox pone este texto en el cuadro al elegir la sugerencia
    public override string ToString() => Name;
}
