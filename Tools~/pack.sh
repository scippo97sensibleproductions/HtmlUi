#!/bin/sh
# Builds com.htmlui-<version>.tgz for "Install package from tarball" in the Package Manager:
# no git URL, no SHA-256 repo, no change to the user's global git config.
# Layout is the npm one Unity documents for tarballs: a top-level package/ folder.
# Usage: sh Tools~/pack.sh [output-dir]   (default: dist/)
set -eu

root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
out=${1:-dist}
case $out in
  /*) ;;
  *) out="$PWD/$out" ;;
esac

version=$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$root/package.json" | head -n 1)
[ -n "$version" ] || { echo "pack: cannot read version from package.json" >&2; exit 1; }

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage/package" "$out"

# Whitelist: what a UPM package install needs. Dev-only trees (Tools~, Tests~,
# Documentation~, .github, benchmark output) never enter the tarball.
for f in package.json package.json.meta README.md README.md.meta \
         CHANGELOG.md CHANGELOG.md.meta LICENSE.md LICENSE.md.meta NOTICE.md NOTICE.md.meta; do
  [ -f "$root/$f" ] && cp "$root/$f" "$stage/package/$f"
done
cp -R "$root/Runtime" "$stage/package/Runtime"

out_file="$out/com.htmlui-$version.tgz"
rm -f "$out_file"
tar -czf "$out_file" -C "$stage" package
echo "$out_file"
tar -tzf "$out_file" | sed -n '1,12p'
echo "... $(tar -tzf "$out_file" | wc -l | tr -d ' ') entries"
