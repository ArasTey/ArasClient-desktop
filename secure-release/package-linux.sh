#!/usr/bin/env bash
# Package the reviewed native desktop, never the stock upstream release job.
set -euo pipefail
umask 077
app="$(realpath "${1:?published native desktop directory}")"
xray="$(realpath "${2:?official Xray linux-amd64 ZIP}")"
sing="$(realpath "${3:?official sing-box linux-amd64 tar.gz}")"
output="$(realpath -m "${4:?absolute output .tar.gz}")"
name=ArasClient-PattN-Secure-Linux-x64
[[ "$output" == *.tar.gz && ! -e "$output" ]] || { echo "Require a new tar.gz path" >&2; exit 2; }
[[ "$(uname -s)" == Linux && "$(uname -m)" == x86_64 ]]
[[ -x "$app/ArasClient" && -s "$app/ArasClient.dll" && -s "$app/ServiceLib.dll" && -s "$app/libcoreclr.so" ]]
for p in guiConfigs guiLogs guiBackups guiTemps guiCache bin; do
  [[ ! -e "$app/$p" ]] || { echo "Non-pristine publish directory contains $p" >&2; exit 2; }
done
printf '%s  %s\n' \
  b651f7e1d9966ee2c1b1ee1bf8b52c72771824d3065dce96bbc8bcc19ed95f82 "$xray" \
  735c69efe07748af75f29ab5cb6c75b233980cc8591cb8439b037e2d1d1d00ef "$sing" | sha256sum -c
work="$(mktemp -d /dev/shm/aras-pattn-release.XXXXXXXX)"
partial="$output.partial"
trap 'rm -rf -- "$work"; rm -f -- "$partial"' EXIT
mkdir -p "$work/$name/"{bin/xray,bin/sing_box,licenses}
cp -a "$app/." "$work/$name/"
unzip -p "$xray" xray > "$work/$name/bin/xray/xray"
unzip -p "$xray" LICENSE > "$work/$name/licenses/Xray-LICENSE.txt"
for db in geoip.dat geosite.dat; do
  unzip -p "$xray" "$db" > "$work/$name/bin/$db"
done
root=sing-box-1.14.10-linux-amd64
tar -xOf "$sing" "$root/sing-box" > "$work/$name/bin/sing_box/sing-box"
tar -xOf "$sing" "$root/libcronet.so" > "$work/$name/bin/sing_box/libcronet.so"
tar -xOf "$sing" "$root/LICENSE" > "$work/$name/licenses/sing-box-LICENSE.txt"
printf '%s  %s\n' \
  e87bce586acdb9136aa5b1f1d9c8db9f1ea1d145b6d86368c7f6f662f9f6a66d "$work/$name/bin/xray/xray" \
  ad30edb02d7341fdadc7ec9d84e4a31206a001c6a6f99347bac3c3d1a18de39a "$work/$name/bin/sing_box/sing-box" | sha256sum -c
chmod 755 "$work/$name/bin/"{xray/xray,sing_box/sing-box}
src="$(cd -- "$(dirname -- "$0")/.." && pwd)"
cp "$src/LICENSE" "$work/$name/licenses/Application-GPL-3.0.txt"
cp "$src/v2rayN/v2rayN.Desktop/Assets/Material3Fonts/OFL.txt" "$work/$name/licenses/Roboto-Flex-OFL.txt"
cp "$src/secure-release/Linux-x64-Core-SHA256SUMS.txt" "$work/$name/licenses/"
cp "$src/secure-release/licenses/"{Inter-OFL,Vazirmatn-OFL}.txt "$work/$name/licenses/"
if [[ -n "${DOTNET_ROOT:-}" ]]; then
  for license in LICENSE.txt ThirdPartyNotices.txt; do
    if [[ -f "$DOTNET_ROOT/$license" ]]; then cp "$DOTNET_ROOT/$license" "$work/$name/licenses/Microsoft-dotnet-$license";fi
  done
fi
cat > "$work/$name/README.txt" <<'TXT'
ArasClient with the secure PattN-based backend
Linux x86-64 portable engineering build. Run ArasClient from this directory
with the bundled libraries beside it as a regular user, never with sudo.
Keep the extracted directory writable, and unset any previously configured
V2RAYN_LOCAL_APPLICATION_DATA_V2 override when using this portable package.
The packaged store is separate from the original ArasClient and PattN. No
profiles are bundled. No overwrite, auto-upgrade or external release takes
place. Only the bundled verified core versions are approved in this build.
TXT
chmod -R a+rX "$work/$name"
LC_ALL=C tar --sort=name --mtime=@0 --owner=0 --group=0 --numeric-owner -C "$work" -cf - "$name" | gzip -1 -n > "$partial"
gzip -t "$partial"
mv -- "$partial" "$output"
(cd -- "$(dirname -- "$output")";sha256sum -- "$(basename -- "$output")" > "$(basename -- "$output").sha256")
