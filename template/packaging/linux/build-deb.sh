#!/usr/bin/env bash
# Build a Debian package for DMNSN.Templates.AvaloniaApplication from a `dotnet publish` output dir.
#
# Usage:
#   build-deb.sh --publish-dir <path> --version <X.Y.Z> --out-dir <path>
#
# Produces: <out-dir>/DMNSN.Templates.AvaloniaApplication_<version>_amd64.deb
set -euo pipefail

PUBLISH_DIR=""
VERSION=""
OUT_DIR=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --publish-dir) PUBLISH_DIR="$2"; shift 2 ;;
    --version)     VERSION="$2";     shift 2 ;;
    --out-dir)     OUT_DIR="$2";     shift 2 ;;
    *) echo "Unknown arg: $1" >&2; exit 64 ;;
  esac
done

[[ -n "$PUBLISH_DIR" ]] || { echo "--publish-dir is required" >&2; exit 64; }
[[ -n "$VERSION"     ]] || { echo "--version is required"     >&2; exit 64; }
[[ -n "$OUT_DIR"     ]] || { echo "--out-dir is required"     >&2; exit 64; }
[[ -d "$PUBLISH_DIR" ]] || { echo "publish dir not found: $PUBLISH_DIR" >&2; exit 66; }

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

# dpkg package names must be lowercase (periods, digits, + and - are allowed). The template's
# `pkgid` derived symbol lowercases the project name, so this line is rewritten at scaffold time.
PKG_NAME="dmnsn.templates.avaloniaapplication"

# The project name: the folder under src/ and the name of the .deb. Rewritten to the scaffolded
# project name.
APP_NAME="DMNSN.Templates.AvaloniaApplication"

# The published ELF binary's name: <AssemblyName> in src/$APP_NAME/$APP_NAME.csproj. Seeded from
# the template's exeName parameter (default: the project name); keep the two equal.
APP_BINARY="EXE_NAME_DEFAULT"

DEB_NAME="${APP_NAME}_${VERSION}_amd64.deb"

# The version apt compares. A pre-release gets a "~" for its "-" (1.0.0-dev.1 -> 1.0.0~dev.1): dpkg
# sorts "~" before everything else, so the stable 1.0.0 counts as newer. With the "-" it would not,
# and whoever installed the pre-release would never be offered the stable version.
DEB_VERSION="$(printf '%s' "$VERSION" | sed 's/-/~/')"
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

# 1. Layout
install -d "$STAGE/DEBIAN"
install -d "$STAGE/opt/$PKG_NAME"
install -d "$STAGE/usr/bin"
install -d "$STAGE/usr/share/applications"
install -d "$STAGE/usr/share/icons/hicolor/256x256/apps"

# 2. Copy publish output into /opt/<pkg> (preserve modes)
cp -a "$PUBLISH_DIR"/. "$STAGE/opt/$PKG_NAME/"

APP_BIN="$STAGE/opt/$PKG_NAME/$APP_BINARY"
if [[ ! -f "$APP_BIN" ]]; then
  echo "ERROR: expected published binary not found at $APP_BIN" >&2
  echo "       APP_BINARY must equal <AssemblyName> in src/$APP_NAME/$APP_NAME.csproj." >&2
  exit 70
fi
chmod 0755 "$APP_BIN"

# 3. /usr/bin launcher (not a symlink: keeps argv[0] sane and lets us set cwd if needed). The
#    path is quoted: the binary's name is free text and may hold a space.
cat > "$STAGE/usr/bin/$PKG_NAME" <<LAUNCHER
#!/bin/sh
exec "/opt/$PKG_NAME/$APP_BINARY" "\$@"
LAUNCHER
chmod 0755 "$STAGE/usr/bin/$PKG_NAME"

# 4. Desktop entry + icon
sed "s/\${PKG_NAME}/$PKG_NAME/g" "$SCRIPT_DIR/app.desktop" \
  > "$STAGE/usr/share/applications/$PKG_NAME.desktop"
chmod 0644 "$STAGE/usr/share/applications/$PKG_NAME.desktop"
install -m 0644 "$REPO_ROOT/src/$APP_NAME/Assets/app-icon.png" \
  "$STAGE/usr/share/icons/hicolor/256x256/apps/$PKG_NAME.png"

# 5. DEBIAN/control with version + package name stamped in
sed -e "s/\${VERSION}/$DEB_VERSION/g" -e "s/\${PKG_NAME}/$PKG_NAME/g" \
  "$SCRIPT_DIR/control.template" > "$STAGE/DEBIAN/control"

# 6. Build
mkdir -p "$OUT_DIR"
dpkg-deb --root-owner-group --build "$STAGE" "$OUT_DIR/$DEB_NAME"

echo "Built: $OUT_DIR/$DEB_NAME"
dpkg-deb --info "$OUT_DIR/$DEB_NAME"
