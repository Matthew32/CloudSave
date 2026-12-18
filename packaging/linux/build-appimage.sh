#!/usr/bin/env bash
# Construye dist/CloudSave-<versión>-x86_64.AppImage (con .NET incluido).
#
#   packaging/linux/build-appimage.sh [versión]
#
# Las claves de Google/IGDB se toman de appsettings.json en la raíz del repositorio,
# si existe (ver appsettings.example.json). Sin él, la AppImage funciona igual pero
# cada usuario tendrá que poner sus propias claves en Ajustes.
set -euo pipefail

REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VERSION="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$REPO/Directory.Build.props")}"
BUILD="$REPO/build/appimage"
APPDIR="$BUILD/AppDir"
DIST="$REPO/dist"
TOOLS="$REPO/build/tools"
OUT="$DIST/CloudSave-$VERSION-x86_64.AppImage"

DOTNET="${DOTNET:-$(command -v dotnet || true)}"
[[ -z "$DOTNET" && -x "$HOME/.dotnet/dotnet" ]] && DOTNET="$HOME/.dotnet/dotnet"
[[ -n "$DOTNET" ]] || { echo "No se encuentra 'dotnet' (SDK de .NET 8)." >&2; exit 1; }

if [[ ! -f "$REPO/appsettings.json" ]]; then
    echo "AVISO: no hay appsettings.json en la raíz: la AppImage irá sin claves." >&2
fi

echo "→ Compilando CloudSave $VERSION para Linux…"
rm -rf "$APPDIR"
"$DOTNET" publish "$REPO/src/CloudSave.Desktop/CloudSave.Desktop.csproj" \
    -c Release -r linux-x64 --self-contained \
    -p:Version="$VERSION" -p:DebugType=none \
    -o "$APPDIR/usr/lib/cloudsave" -nologo -v q

echo "→ Montando la AppImage…"
cat > "$APPDIR/AppRun" <<'APPRUN'
#!/bin/sh
HERE="$(dirname "$(readlink -f "$0")")"
exec "$HERE/usr/lib/cloudsave/CloudSave" "$@"
APPRUN
chmod +x "$APPDIR/AppRun"

install -Dm644 "$REPO/packaging/linux/cloudsave.desktop" "$APPDIR/cloudsave.desktop"
install -Dm644 "$REPO/packaging/linux/cloudsave.desktop" "$APPDIR/usr/share/applications/cloudsave.desktop"
install -Dm644 "$REPO/packaging/linux/cloudsave.png" "$APPDIR/cloudsave.png"
install -Dm644 "$REPO/packaging/linux/cloudsave.png" "$APPDIR/usr/share/icons/hicolor/256x256/apps/cloudsave.png"
ln -sf cloudsave.png "$APPDIR/.DirIcon"

APPIMAGETOOL="$TOOLS/appimagetool-x86_64.AppImage"
if [[ ! -x "$APPIMAGETOOL" ]]; then
    echo "→ Descargando appimagetool…"
    mkdir -p "$TOOLS"
    curl -fsSL -o "$APPIMAGETOOL" \
        https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage
    chmod +x "$APPIMAGETOOL"
fi

# Legible y ejecutable por cualquier usuario, sea cual sea el umask de quien la construye
chmod -R a+rX,go-w "$APPDIR"

mkdir -p "$DIST"
# Sin FUSE (contenedores, CI) appimagetool se extrae y se ejecuta igual
APPIMAGE_EXTRACT_AND_RUN=1 ARCH=x86_64 "$APPIMAGETOOL" --no-appstream "$APPDIR" "$OUT"
echo "✓ $OUT"
