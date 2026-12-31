#!/bin/sh
# Starts the program of the Linux ZIP through its start script, updates it and ends it, always with disposable folders.
# Usage: sh scripts/Test-LinuxRelease.sh <zip> <version>
# Writes <zip>.checked with the checksum after everything has passed; New-Release.ps1 publishes nothing without it.
set -u

zip=$(readlink -f -- "$1")
version=$2
new_version=99.0.0
name='CelloManager.UI.Hosting'
root=$(mktemp -d "${TMPDIR:-/tmp}/cello release XXXXXX")
app="$root/Cello Manager & Test"
data="$root/Daten mit Leerzeichen"
output="$root/output.txt"
port=$((20000 + $$ % 20000))
address="http://127.0.0.1:$port"
script=
rm -f "$zip.checked"

# The program also stores keys in the home folder.
HOME="$root/home"
export HOME
unset XDG_CONFIG_HOME CELLOMANAGER_DIENST

finish() {
    result=$?
    trap - EXIT
    [ -z "$script" ] || kill -TERM "$script" 2>/dev/null
    for process in $(servers); do
        kill -KILL "$process" 2>/dev/null
    done
    rm -rf "$root"
    exit "$result"
}

fail() {
    echo "FAILED: $1" >&2
    cat "$output" "$app/Log/update.txt" "$app/Versionen/aktiv.txt" >&2 2>/dev/null
    exit 1
}

# Processes of this test installation, optionally only those of one version.
servers() {
    for process in /proc/[0-9]*; do
        path=$(readlink "$process/exe" 2>/dev/null) || continue
        case $path in "$app/Versionen/${1:-}"*) echo "${process#/proc/}" ;; esac
    done
}

wait_until() {
    description=$1
    shift
    attempt=0
    until "$@"; do
        attempt=$((attempt + 1))
        [ "$attempt" -lt 600 ] || fail "Timeout: $description"
        sleep 0.1
    done
}

answers() { curl -fsS -m 5 -o /dev/null "$address$1" 2>/dev/null; }

active() { [ "$(head -n 1 "$app/Versionen/aktiv.txt" | tr -d '\r')" = "$1" ]; }

runs() { [ -n "$(servers "$1/")" ]; }

ends() { ! kill -0 "$script" 2>/dev/null; }

start() {
    sh "$app/cellomanager-starten.sh" --DatabaseDirectory="$data" --urls="$address" >"$output" 2>&1 &
    script=$!
}

# Only the start script gets the signal, like from the service.
stop() {
    kill -"$1" "$script"
    wait "$script"
    code=$?
    script=
    [ "$code" -eq 0 ] || fail "The start script ended with $code after SIG$1."
    [ -z "$(servers)" ] || fail "A process stayed behind after SIG$1."
}

expect_failure() {
    wait_until "$1" ends
    wait "$script"
    code=$?
    script=
    [ "$code" -eq 1 ] || fail "$1: exit code $code instead of 1."
    grep -qF "$2" "$output" || fail "$1: the message lacks '$2'."
}

add_new_version() {
    cp -R "$app/Versionen/$version" "$app/Versionen/$new_version"
    printf '%s\r\n{"Active":"%s","Pending":{"Version":"%s","Since":"2026-12-31T10:20:3%s+00:00"}}\r\n' \
        "$version" "$version" "$new_version" "$1" >"$app/Versionen/aktiv.txt"
}

# The library is only borrowed for this test; nothing is installed.
provide_libicu() {
    PATH="$PATH:/sbin:/usr/sbin" ldconfig -p | grep -q 'libicuuc\.so\.' && return
    start
    expect_failure 'Start without libicu' libicu
    package=$(apt-cache search --names-only '^libicu[0-9]+$' | sort | tail -n 1 | cut -d ' ' -f 1)
    [ -n "$package" ] || fail 'libicu is missing and cannot be downloaded.'
    mkdir "$root/libicu"
    (cd "$root/libicu" && apt-get download "$package" >/dev/null 2>&1 && dpkg -x ./*.deb .) || fail 'libicu could not be downloaded.'
    LD_LIBRARY_PATH=$(dirname "$(find "$root/libicu" -name 'libicuuc.so.*' | head -n 1)")
    export LD_LIBRARY_PATH
}

trap finish EXIT
trap 'exit 1' INT TERM HUP
mkdir "$app" "$HOME"
: >"$output"
if command -v unzip >/dev/null; then unzip -q "$zip" -d "$app"; else python3 -I -m zipfile -e "$zip" "$app"; fi || fail 'The ZIP could not be extracted.'
[ "$(LC_ALL=C ls "$app" | tr '\n' ' ')" = 'LIESMICH.txt Versionen cellomanager-starten.sh cellomanager.service ' ] || fail "The ZIP has other files: $(ls "$app")"
[ "$(LC_ALL=C ls "$app/Versionen" | tr '\n' ' ')" = "$version aktiv.txt " ] || fail "The ZIP has other versions: $(ls "$app/Versionen")"
provide_libicu

echo 'Start, second start and end'
start
wait_until 'start' answers /health
answers / || fail 'The page is missing.'
sh "$app/cellomanager-starten.sh" --DatabaseDirectory="$data" >"$root/second.txt" 2>&1 || fail 'The second start failed.'
grep -qF 'bereits gestartet' "$root/second.txt" || fail 'The second start was not refused.'
[ -s "$data/spools.db" ] && [ -s "$data/tasks.db" ] || fail 'The databases are missing.'
stop TERM

echo 'Update that is interrupted during the first start of the new version'
add_new_version 0
start
wait_until 'first start of the new version' runs "$new_version"
stop TERM
grep -q '"Failure":"' "$app/Versionen/aktiv.txt" && fail 'The interruption counts as a failure.'

echo 'Continued update'
start
wait_until 'confirmation of the new version' active "$new_version"
wait_until 'new version' answers /health
[ -s "$data/Sicherungen/2026-12-31_10-20-30_vor_$new_version/spools.db" ] || fail 'The backup is missing.'
stop HUP

echo 'Update that fails'
rm -rf "$app/Versionen/$new_version"
add_new_version 1
rm "$app/Versionen/$new_version/CelloManager.Core.dll"
start
wait_until 'way back' answers /health
active "$version" || fail 'The previous version is not active.'
grep -q '"Pending":null' "$app/Versionen/aktiv.txt" || fail 'The failed update is still pending.'
stop TERM

echo 'No version starts'
rm "$app/Versionen/$version/CelloManager.Core.dll"
start
expect_failure 'Broken program' Sicherungen

sha256sum "$zip" | cut -d ' ' -f 1 >"$zip.checked"
echo 'The Linux ZIP has passed all checks.'
