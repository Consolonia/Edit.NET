#!/bin/sh
# Build Edit.NET and install it into a Linux prefix.
#
# Usage: packaging/linux/install.sh PREFIX [dotnet publish arguments...]
#
#   PREFIX         where to install, for example /usr/local, or /app in a Flatpak
#   BUILD_VERSION  last part of the version number. If unset, it is taken from
#                  the release tag (vX.Y.Z.N) of the checked-out commit, else 0.
#   DESTDIR        optional staging directory, prepended to PREFIX
#
# Extra arguments go to "dotnet publish", for example --source for offline builds.
# dotnet runs from the repository root, so relative paths in them start there.
# The app is framework-dependent: it needs the .NET runtime to run.
set -eu

if [ $# -lt 1 ]; then
    echo "Usage: $0 PREFIX [dotnet publish arguments...]" >&2
    exit 2
fi

prefix=$1
shift
case $prefix in
    /*) ;;
    *) echo "PREFIX must be an absolute path, for example /usr/local or ~/.local (got: $prefix)" >&2
       exit 2 ;;
esac
root=$(cd "$(dirname "$0")/../.." && pwd)
dest=${DESTDIR:-}$prefix
case $dest in
    /*) ;;
    *) dest=$PWD/$dest ;;  # a relative DESTDIR starts from the caller's directory
esac
app_id=io.github.consolonia.Edit.NET
lib=$dest/lib/edit-net

if [ -z "${BUILD_VERSION:-}" ]; then
    tag=$(git -C "$root" tag --points-at HEAD 2>/dev/null | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$' | head -n 1 || true)
    BUILD_VERSION=${tag##*.}
fi
BUILD_VERSION=${BUILD_VERSION:-0}
consolonia_version=$(sed -n 's:.*<ConsoloniaVersion>\(.*\)</ConsoloniaVersion>.*:\1:p' "$root/Directory.Build.props" | head -n 1)
version=$consolonia_version.$BUILD_VERSION

# Run dotnet from the repository root: it takes the SDK from the global.json in
# its working directory or above, not from the project's directory.
(
    cd "$root"
    dotnet publish src/Edit.NET/Edit.NET.csproj \
        --configuration Release \
        --no-self-contained \
        -p:PortableBuild=true \
        -p:BUILD_VERSION="$BUILD_VERSION" \
        --output "$lib" \
        "$@"
)

# Keep only the native libraries for Linux (glibc and musl, x64 and arm64)
if [ -d "$lib/runtimes" ]; then
    find "$lib/runtimes" -mindepth 1 -maxdepth 1 \
        ! -name linux-x64 ! -name linux-arm64 \
        ! -name linux-musl-x64 ! -name linux-musl-arm64 \
        -exec rm -rf {} +
fi

install -d "$dest/bin"
ln -sf ../lib/edit-net/Edit.NET "$dest/bin/edit.net"

install -Dm644 "$root/Icon.png" "$dest/share/icons/hicolor/256x256/apps/$app_id.png"
install -Dm644 "$root/packaging/linux/$app_id.desktop" "$dest/share/applications/$app_id.desktop"

# List this version in the metainfo, dated by its commit. Builds without a
# release tag or BUILD_VERSION are marked as development releases.
type=
[ "$BUILD_VERSION" != 0 ] || type=' type="development"'
date=$(git -C "$root" log -1 --format=%cs 2>/dev/null || date -u +%Y-%m-%d)
target=$dest/share/metainfo/$app_id.metainfo.xml
install -d "$dest/share/metainfo"
sed "s|<releases>|<releases>\n    <release version=\"$version\" date=\"$date\"$type/>|" \
    "$root/packaging/linux/$app_id.metainfo.xml" > "$target"
chmod 644 "$target"
