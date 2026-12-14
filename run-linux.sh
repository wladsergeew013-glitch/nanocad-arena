#!/usr/bin/env bash
# Build the current working tree, including local edits. No Git operations.
set -euo pipefail
cd -- "$(dirname -- "$0")"
root=$PWD
mkdir -p artifacts
log="$root/artifacts/launch.log"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export DOTNET_CLI_HOME="$root/artifacts/dotnet-home" NUGET_PACKAGES="$root/artifacts/packages"
if [[ -x "$root/artifacts/dotnet/dotnet" ]]; then
    export DOTNET_ROOT="$root/artifacts/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi
sources=()
if [[ -d artifacts/linux-feed ]]; then
    sources=(--source "$root/artifacts/linux-feed")
fi
report_error() {
    tail -n 12 "$log" >&2
    if [[ -n ${DISPLAY:-}${WAYLAND_DISPLAY:-} ]] && command -v zenity >/dev/null; then
        zenity --error --no-markup --title="Перехват" --text="Ошибка запуска. Журнал в $log" || true
    fi
    exit 1
}
out="$root/artifacts/game/Linux"
dotnet publish InterceptLinux/InterceptLinux.csproj -c Release -o "$out" "${sources[@]}" >"$log" 2>&1 || report_error
if [[ ${1:-} == --build-only ]]; then exit 0; fi
"$out/Intercept" "$@" 2> >(tee -a "$log" >&2) || report_error
