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
install -Dm644 "$REPO/LICENSE" "$APPDIR/usr/share/licenses/cloudsave/LICENSE"

# Herramientas con versión fija y comprobadas por SHA-256 (no la «continuous», que
# cambia sin aviso). appimagetool, además, descargaría el runtime de internet: se le da este.
APPIMAGETOOL_VERSION=1.9.1
APPIMAGETOOL_SHA256=ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0
RUNTIME_VERSION=20251108
RUNTIME_SHA256=2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d

fetch() { # url destino sha256
    if [[ -f "$2" ]] && echo "$3  $2" | sha256sum -c --status; then return; fi
    echo "→ Descargando $(basename "$2")…"
    mkdir -p "$(dirname "$2")"
    curl -fsSL -o "$2.part" "$1"
    if ! echo "$3  $2.part" | sha256sum -c --status; then
        rm -f "$2.part"
        echo "ERROR: la suma SHA-256 de $(basename "$2") no coincide. No se usa." >&2
        exit 1
    fi
    mv "$2.part" "$2"
}

APPIMAGETOOL="$TOOLS/appimagetool-$APPIMAGETOOL_VERSION-x86_64.AppImage"
RUNTIME="$TOOLS/runtime-$RUNTIME_VERSION-x86_64"
fetch "https://github.com/AppImage/appimagetool/releases/download/$APPIMAGETOOL_VERSION/appimagetool-x86_64.AppImage" \
    "$APPIMAGETOOL" "$APPIMAGETOOL_SHA256"
fetch "https://github.com/AppImage/type2-runtime/releases/download/$RUNTIME_VERSION/runtime-x86_64" \
    "$RUNTIME" "$RUNTIME_SHA256"
chmod +x "$APPIMAGETOOL"

# Legible y ejecutable por cualquier usuario, sea cual sea el umask de quien la construye
chmod -R a+rX,go-w "$APPDIR"

mkdir -p "$DIST"
# Sin FUSE (contenedores, CI) appimagetool se extrae y se ejecuta igual
APPIMAGE_EXTRACT_AND_RUN=1 ARCH=x86_64 "$APPIMAGETOOL" --no-appstream --runtime-file "$RUNTIME" "$APPDIR" "$OUT"
echo "✓ $OUT"
