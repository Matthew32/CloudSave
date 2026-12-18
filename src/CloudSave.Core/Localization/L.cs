using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace CloudSave.Core.Localization;

/// <summary>
/// Traducción de los textos del programa. El texto en español del código es la clave: en
/// inglés se busca en el catálogo en.json (español → inglés) y, si falta, se deja en español.
/// <code>
/// L.T("Biblioteca")
/// L.T($"Sincronizando {juego}…")   // clave: "Sincronizando {0}…"
/// </code>
/// Hasta que se llama a <see cref="Use"/> todo queda en español (así las pruebas no dependen
/// del idioma del sistema).
/// </summary>
public static class L
{
    public const string Spanish = "es";
    public const string English = "en";

    private static IReadOnlyDictionary<string, string>? _catalog;

    /// <summary>Idioma en uso: "es" o "en".</summary>
    public static string Language { get; private set; } = Spanish;

    public static bool IsEnglish => Language == English;

    /// <summary>
    /// Elige el idioma: "es", "en" o vacío para el del sistema (español si el sistema está en
    /// español; si no, inglés).
    /// </summary>
    public static void Use(string? preference, CultureInfo? system = null)
    {
        var language = preference is Spanish or English
            ? preference
            : (system ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == Spanish ? Spanish : English;
        _catalog = language == English ? LoadCatalog() : null;
        Language = language;
    }

    /// <summary>El texto en el idioma elegido.</summary>
    public static string T(string spanish) =>
        _catalog != null && _catalog.TryGetValue(spanish, out var english) ? english : spanish;

    /// <summary>Texto con valores: la clave es el texto con {0}, {1}… en lugar de los valores.</summary>
    public static string T(ref Text text) =>
        string.Format(CultureInfo.CurrentCulture, T(text.Format), text.Arguments);

    /// <summary>Todas las traducciones (para las pruebas).</summary>
    public static IReadOnlyDictionary<string, string> Catalog => LoadCatalog();

    private static IReadOnlyDictionary<string, string>? _loaded;

    private static IReadOnlyDictionary<string, string> LoadCatalog()
    {
        if (_loaded != null) return _loaded;
        using var stream = typeof(L).Assembly.GetManifestResourceStream("CloudSave.Core.Localization.en.json")
                           ?? throw new InvalidOperationException("Falta el catálogo en.json");
        return _loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? new();
    }

    /// <summary>Convierte $"…{x}…" en el formato "…{0}…" y sus valores.</summary>
    [InterpolatedStringHandler]
    public ref struct Text
    {
        private readonly StringBuilder _format;
        private readonly List<object?> _arguments;

        public Text(int literalLength, int formattedCount)
        {
            _format = new StringBuilder(literalLength + formattedCount * 4);
            _arguments = new List<object?>(formattedCount);
        }

        public void AppendLiteral(string value) => _format.Append(value.Replace("{", "{{").Replace("}", "}}"));

        public void AppendFormatted<T>(T value) => AppendFormatted(value, null);

        public void AppendFormatted<T>(T value, string? format)
        {
            _format.Append('{').Append(_arguments.Count);
            if (!string.IsNullOrEmpty(format)) _format.Append(':').Append(format);
            _format.Append('}');
            _arguments.Add(value);
        }

        internal readonly string Format => _format.ToString();
        internal readonly object?[] Arguments => _arguments.ToArray();
    }
}
