using Avalonia.Markup.Xaml;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.Localization;

/// <summary>Texto traducido en XAML: <c>Text="{l:T 'Biblioteca'}"</c> (ver <see cref="L"/>).</summary>
public sealed class TExtension(string text) : MarkupExtension
{
    public string Text { get; } = text;

    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Text);
}
