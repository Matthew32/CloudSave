# CloudSave

**Tus partidas guardadas, en todos tus PCs.** CloudSave guarda copias de las partidas de tus juegos en
**tu propio Google Drive** y las mantiene iguales en todos tus ordenadores, con **Windows y Linux**.
Juegas en un equipo, cierras el juego y, al abrirlo en otro, tienes la partida donde la dejaste.

🌐 Web: <https://musbeldeveloper.github.io/CloudSave/> ·
🔒 [Política de privacidad](https://musbeldeveloper.github.io/CloudSave/privacidad.html)

## Descargar

En [Releases](https://github.com/MusbelDeveloper/CloudSave/releases/latest):

| Sistema | Archivo | Cómo se usa |
|---|---|---|
| Windows 10/11 (64 bits) | `CloudSave-<versión>-Setup.exe` | Instálalo; no pide permisos de administrador. Si Windows muestra SmartScreen: «Más información» → «Ejecutar de todas formas». |
| Linux (x86-64) | `CloudSave-<versión>-x86_64.AppImage` | Dale permiso de ejecución (`chmod +x CloudSave-*.AppImage`) y ábrelo. |

No hace falta instalar .NET: va incluido.

## Cómo funciona

1. **Conecta Google Drive** y elige tu cuenta en el navegador. CloudSave solo puede ver los archivos
   que crea él mismo, en la carpeta `CloudSave` de tu Drive.
2. **Añade tus juegos.** Al escribir el nombre, CloudSave te sugiere juegos de IGDB con su portada.
   Indica la carpeta donde el juego guarda las partidas (puedes usar `~` para tu carpeta personal).
3. **Sincroniza.** CloudSave sube una copia comprimida de esa carpeta y, en tus otros equipos,
   descarga la más reciente:
   - Si solo cambió un lado, se sube o se descarga sin preguntar.
   - Si hay cambios en los dos lados (conflicto), te pregunta cuál conservar.
   - Antes de sobrescribir tus partidas al descargar, guarda una copia local.
   - En Drive se conservan las 5 últimas copias de cada juego.
4. **En segundo plano (opcional).** En Ajustes → «Sincronizar en segundo plano», CloudSave sigue
   sincronizando con la ventana cerrada y arranca solo al iniciar sesión. Sube las partidas un minuto
   después de que dejen de cambiar (al cerrar el juego) y revisa todos los juegos cada 15 minutos.
   - Linux: servicio de usuario de systemd (`journalctl --user -u cloudsave -f` para ver su actividad).
   - Windows: se inicia con tu sesión; su registro está en `%LOCALAPPDATA%\CloudSave\worker.log`.

## Dónde guarda sus datos

| | Linux | Windows |
|---|---|---|
| Configuración y sesión de Google | `~/.config/CloudSave` | `%APPDATA%\CloudSave` |
| Lista de juegos y copias locales | `~/.local/share/CloudSave` | `%LOCALAPPDATA%\CloudSave` |
| Portadas (caché) | `~/.cache/CloudSave` | `%LOCALAPPDATA%\CloudSave\cache` |

El token de Google solo lo puede leer tu usuario. Para retirar el acceso: Ajustes → «Cerrar sesión»,
o desde <https://myaccount.google.com/permissions>.

## Usar tus propias claves

Las versiones publicadas ya traen las claves de Google y de IGDB (identifican a la aplicación, no a ti).
Si prefieres usar tu propio proyecto de Google Cloud, en **Ajustes → «Usar mis propias claves…»** hay
una guía paso a paso. Se guardan solo en tu equipo, en `~/.config/CloudSave/appsettings.json`.

## Compilar desde el código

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

### Estructura

| Carpeta | Qué hay |
|---|---|
| `src/CloudSave.Core` | Base de datos (EF Core + SQLite), Google Drive, IGDB y la lógica de sincronización |
| `src/CloudSave.Worker` | Servicio en segundo plano (`CloudSave --worker`) |
| `src/CloudSave.Desktop` | Interfaz (Avalonia) y punto de entrada del programa |
| `tests/CloudSave.Core.Tests` | Pruebas (xUnit) |
| `packaging/` | AppImage (`linux/build-appimage.sh`) e instalador de Windows (`windows/cloudsave.iss`, Inno Setup) |
| `docs/` | Web y política de privacidad (GitHub Pages) |

## Publicar una versión

El flujo [`.github/workflows/release.yml`](.github/workflows/release.yml) construye la AppImage y el
instalador de Windows:

```sh
git tag v1.0.0
git push origin v1.0.0
```

Al subir la etiqueta, GitHub pasa las pruebas, construye los dos paquetes con la versión de la etiqueta y
crea la Release. Desde la pestaña Actions también se puede lanzar a mano («Run workflow») para
construirlos sin publicar nada. Las claves se toman del secreto del repositorio `CLOUDSAVE_APPSETTINGS`
(el contenido completo de `appsettings.json`).

Para construir la AppImage en tu equipo: `packaging/linux/build-appimage.sh [versión]` (deja el
resultado en `dist/`).
