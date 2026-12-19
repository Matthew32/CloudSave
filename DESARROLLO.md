# CloudSave para desarrolladores

Cómo compilar CloudSave, cómo está organizado el código y cómo se publica una versión. Para usar la
aplicación, mira el [README](README.md).

## Compilar

Necesitas el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0).

```sh
dotnet build CloudSave.Net8.sln
dotnet test tests/CloudSave.Core.Tests
dotnet run --project src/CloudSave.Desktop                    # interfaz
dotnet run --project src/CloudSave.Desktop -- --worker --once # una sincronización sin interfaz
```

Para que la compilación lleve claves, copia `appsettings.example.json` como `appsettings.json` en la
raíz del repositorio y rellénalo. Ese archivo está en `.gitignore`: **nunca lo subas a git.**
Al compilar, las claves se cifran y se incluyen dentro del propio programa, en lugar de copiar el
archivo junto al ejecutable. Así no se ven a simple vista ni las encuentran los buscadores
automáticos de claves, aunque alguien que investigue el programa podría sacarlas. Si alguien abusa
de la de IGDB, cámbiala en Twitch y actualiza el secreto `CLOUDSAVE_APPSETTINGS`.

## Estructura

| Carpeta | Qué hay |
|---|---|
| `src/CloudSave.Core` | Base de datos (EF Core + SQLite), Google Drive, IGDB y la lógica de sincronización |
| `src/CloudSave.Core/SaveLocations` | Carpeta de partidas propuesta con el [manifiesto de Ludusavi](https://github.com/mtkennerly/ludusavi-manifest) (MIT; datos de PCGamingWiki): se descarga y se guarda un resumen en la caché |
| `src/CloudSave.Worker` | Servicio en segundo plano (`CloudSave --worker`) |
| `src/CloudSave.Desktop` | Interfaz (Avalonia) y punto de entrada del programa |
| `tests/CloudSave.Core.Tests` | Pruebas (xUnit) |
| `packaging/` | AppImage (`linux/build-appimage.sh`), instalador de Windows (`windows/cloudsave.iss`, Inno Setup) y app de macOS (`macos/build-app.sh`) |
| `docs/` | Web y política de privacidad (GitHub Pages) |

## Idiomas

La interfaz está en español, inglés y japonés. El texto en español del código es la clave, y
[`en.json`](src/CloudSave.Core/Localization/en.json) y [`ja.json`](src/CloudSave.Core/Localization/ja.json)
(en `src/CloudSave.Core/Localization/`) tienen su traducción:

- En C#: `L.T("Biblioteca")` o, con valores, `L.T($"Sincronizando {juego}…")`. La clave de esta
  última es `Sincronizando {0}…` (los huecos se numeran en orden).
- En XAML: `Text="{l:T 'Biblioteca'}"`, con `xmlns:l="using:CloudSave.Desktop.Localization"`.
- Escribe frases completas: no juntes trozos traducidos con `+`, porque el orden de las palabras cambia
  entre idiomas.
- `$"…"` tiene que ir directamente dentro de `L.T(...)`. Si pasa antes por una variable o un `?:`, se
  convierte en texto normal y la clave lleva los valores dentro.

Al añadir o cambiar un texto, añade su traducción a `en.json` y a `ja.json`. La prueba
`Every_text_in_the_code_has_a_translation_with_the_same_placeholders` falla, para cada idioma, si falta
alguna, si sobra, si está vacía o si no tiene los mismos `{0}`, `{1}`…

El idioma se elige al arrancar (`L.Use` en `Program.cs`), con el de Ajustes o, si no hay, el del
sistema: español o japonés si el sistema está en uno de ellos, si no inglés. Los registros del servicio en segundo
plano se quedan en español.

## Publicar una versión

El flujo [`.github/workflows/release.yml`](.github/workflows/release.yml) construye la AppImage, el
instalador de Windows y la app de macOS (Apple Silicon e Intel, firmada solo «ad hoc»):

```sh
git tag v1.0.0
git push origin v1.0.0
```

Al subir la etiqueta, GitHub pasa las pruebas, construye los paquetes con la versión de la etiqueta y
crea la Release. Desde la pestaña Actions también se puede lanzar a mano («Run workflow») para
construirlos sin publicar nada. Las claves se toman del secreto del repositorio `CLOUDSAVE_APPSETTINGS`
(el contenido completo de `appsettings.json`).

Para construir la AppImage en tu equipo: `packaging/linux/build-appimage.sh [versión]`; la app de macOS,
en un Mac: `packaging/macos/build-app.sh [versión] [arm64|x64]`. Dejan el resultado en `dist/`.
