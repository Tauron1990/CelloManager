#!/bin/sh
# Runs one case against the start script for Linux with small shell scripts in place of the server.
# Usage: sh linux-start-script-tests.sh <start script> <case>; exit code 0 passed, 77 not possible here, else failed.
set -u

source=$(readlink -f -- "$1")
case=$2
name='CelloManager.UI.Hosting'
root=$(mktemp -d "${TMPDIR:-/tmp}/cello-skript XXXXXX")
app="$root/Cello Manager & Büro"
output="$root/output.txt"
calls="$root/calls.txt"
script=
helper=
other=
export calls
unset CELLOMANAGER_DIENST CELLOMANAGER_STARTSKRIPT LD_LIBRARY_PATH

finish() {
    result=$?
    trap - EXIT
    for process in $script $helper $other; do kill -KILL "$process" 2>/dev/null; done
    # The programs end themselves after a few seconds if the script did not end them.
    rm -rf "$root"
    exit "$result"
}
trap finish EXIT

fail() {
    echo "FAILED: $1"
    echo '--- output of the script'
    cat "$output"
    echo '--- calls of the program'
    cat "$calls"
    exit 1
}

skip() {
    echo "SKIPPED: $1"
    exit 77
}

# Without the permission to execute, like after extracting a ZIP that was created on Windows.
add_version() {
    mkdir -p "$app/Versionen/$1"
    { echo '#!/bin/sh'; echo "version=$1"; cat; } >"$app/Versionen/$1/$name"
    chmod 644 "$app/Versionen/$1/$name"
}

activate() { printf '%s\r\n{"Active":"%s"}\r\n' "$1" "$1" >"$app/Versionen/aktiv.txt"; }

# A program that needs a moment to store its data when it is asked to end.
add_server() {
    add_version "$1" <<EOF
trap 'sleep 0.7; echo stored >>"\$calls"; exit $2' TERM
echo "started \$version" >>"\$calls"
n=0
while [ \$n -lt 100 ]; do n=\$((n + 1)); sleep 0.1; done
echo "not ended" >>"\$calls"
EOF
}

# From another folder, with an input that never ends.
run() {
    mkfifo "$root/input"
    sleep 30 >"$root/input" &
    helper=$!
    (cd / && exec timeout 20 sh "$app/cellomanager-starten.sh" "$@") <"$root/input" >"$output" 2>&1
    code=$?
    kill "$helper" 2>/dev/null
    rm "$root/input"
}

start() {
    sh "$app/cellomanager-starten.sh" "$@" >"$output" 2>&1 &
    script=$!
    wait_for started
}

wait_for() {
    n=0
    until grep -q "$1" "$calls"; do
        n=$((n + 1))
        [ $n -lt 100 ] || fail "'$1' did not happen."
        sleep 0.1
    done
}

stop() {
    kill -"$1" "$script"
    wait "$script"
    code=$?
    script=
}

expect_code() { [ "$code" -eq "$1" ] || fail "Exit code $code instead of $1."; }
expect_output() { grep -qF -- "$1" "$output" || fail "The output lacks '$1'."; }
expect_calls() { [ "$(cat "$calls")" = "$1" ] || fail "Other calls than expected: $1"; }

running_program() {
    # Any real program with this name; the shell is one that exists everywhere.
    mkdir "$root/other"
    cp "$(readlink -f /bin/sh)" "$root/other/$name"
    "$root/other/$name" -c 'sleep 20; :' &
    other=$!
    sleep 0.3
}

mkdir -p "$app/Versionen"
: >"$output"
: >"$calls"
[ -f "$source" ] || fail "The start script does not exist: $1"
cp "$source" "$app/cellomanager-starten.sh"
chmod 644 "$app/cellomanager-starten.sh"

cat /proc/[0-9]*/comm 2>/dev/null | grep -qx 'CelloManager.UI' && skip 'Another CelloManager is running on this system.'

case $case in
starts-active-version)
    add_version 1.0.0 <<'EOF'
echo "wrong version" >>"$calls"
EOF
    add_version 1.10.0 <<'EOF'
echo "$version $CELLOMANAGER_STARTSKRIPT $(pwd)" >>"$calls"
for argument in "$@"; do echo "$argument" >>"$calls"; done
echo 'log of the console'
EOF
    activate 1.10.0
    run '--DatabaseDirectory=/tmp/Daten mit  Leerzeichen' '--x=*'
    expect_code 0
    expect_calls "1.10.0 1 $app
--urls=http://0.0.0.0:5000
--DatabaseDirectory=/tmp/Daten mit  Leerzeichen
--x=*"
    expect_output 'http://localhost:5000'
    computer=$(uname -n)
    expect_output "http://${computer%%.*}:5000"
    grep -q 'log of the console' "$output" && fail 'The log hides the address.'
    ;;
starts-through-a-link)
    add_version 1.0.0 <<'EOF'
echo "$version" >>"$calls"
EOF
    activate 1.0.0
    ln -s "$app/cellomanager-starten.sh" "$root/link"
    sh "$root/link" >"$output" 2>&1
    code=$?
    expect_code 0
    expect_calls 1.0.0
    ;;
restarts-after-an-update)
    add_version 1.0.0 <<'EOF'
echo "$version $*" >>"$calls"
printf '2.0.0\r\n' >Versionen/aktiv.txt
exit 10
EOF
    add_version 2.0.0 <<'EOF'
echo "$version $*" >>"$calls"
EOF
    activate 1.0.0
    run --a=1
    expect_code 0
    expect_calls '1.0.0 --urls=http://0.0.0.0:5000 --a=1
2.0.0 --urls=http://0.0.0.0:5000 --a=1'
    ;;
reports-a-failure-once)
    add_version 1.0.0 <<'EOF'
echo "$version" >>"$calls"
echo 'reason of the program' >&2
exit 134
EOF
    activate 1.0.0
    # The library is only searched; an empty file is enough to show that something else is the cause.
    mkdir "$root/lib"
    : >"$root/lib/libicuuc.so.78"
    LD_LIBRARY_PATH="/nowhere:$root/lib"
    export LD_LIBRARY_PATH
    run
    expect_code 1
    expect_calls 1.0.0
    expect_output 'reason of the program'
    expect_output FEHLER
    expect_output 'Port 5000'
    expect_output Sicherungen
    grep -q libicu "$output" && fail 'libicu is not the cause.'
    ;;
names-missing-libicu)
    PATH="$PATH:/sbin:/usr/sbin" ldconfig -p | grep -q 'libicuuc\.so\.' && skip 'libicu is installed on this system.'
    add_version 1.0.0 <<'EOF'
exit 134
EOF
    activate 1.0.0
    run
    expect_code 1
    expect_output FEHLER
    expect_output '"libicu"'
    expect_output LIESMICH.txt
    ;;
reports-a-missing-program)
    for content in '' '1.0.0' '../..'; do
        [ -z "$content" ] || printf '%s\r\n' "$content" >"$app/Versionen/aktiv.txt"
        run
        expect_code 1
        expect_output FEHLER
        expect_output Versionen
    done
    ;;
reports-a-foreign-folder)
    [ "$(id -u)" -eq 0 ] && command -v setpriv >/dev/null || skip 'Only root can start the script as another user.'
    add_server 1.0.0 0
    activate 1.0.0
    chmod -R a+rX "$root"
    setpriv --reuid=65534 --regid=65534 --clear-groups sh "$app/cellomanager-starten.sh" >"$output" 2>&1
    code=$?
    expect_code 1
    expect_output FEHLER
    expect_output Benutzer
    ;;
signal-TERM | signal-HUP)
    # The signal reaches only the script.
    add_server 1.0.0 0
    activate 1.0.0
    start
    stop "${case#signal-}"
    expect_code 0
    expect_calls 'started 1.0.0
stored'
    ;;
ctrl-c)
    command -v python3 >/dev/null || skip 'python3 provides the terminal.'
    add_server 1.0.0 0
    activate 1.0.0
    python3 -I -c '
import os, pty, sys, time
process, terminal = pty.fork()
if process == 0:
    os.execvp("sh", ["sh", sys.argv[1]])
while "started" not in open(sys.argv[2]).read():
    time.sleep(0.1)
os.write(terminal, b"\x03")
sys.exit(os.waitstatus_to_exitcode(os.waitpid(process, 0)[1]))' "$app/cellomanager-starten.sh" "$calls" >"$output" 2>&1
    code=$?
    expect_code 0
    expect_calls 'started 1.0.0
stored'
    ;;
does-not-restart-while-stopping)
    add_server 1.0.0 10
    activate 1.0.0
    start
    stop TERM
    expect_code 0
    expect_calls 'started 1.0.0
stored'
    ;;
failure-while-stopping)
    add_server 1.0.0 1
    activate 1.0.0
    start
    stop TERM
    expect_code 1
    expect_output FEHLER
    ;;
second-start)
    add_server 1.0.0 0
    activate 1.0.0
    running_program
    run
    expect_code 0
    expect_calls ''
    expect_output 'bereits gestartet'
    expect_output 'http://localhost:5000'
    # The service must not look as if it were running the server.
    CELLOMANAGER_DIENST=1
    export CELLOMANAGER_DIENST
    run
    expect_code 1
    expect_calls ''
    expect_output 'bereits gestartet'
    ;;
unrelated-programs)
    add_version 1.0.0 <<'EOF'
echo "$version" >>"$calls"
EOF
    activate 1.0.0
    tail -f "$app/Versionen/1.0.0/$name" >/dev/null &
    other=$!
    sleep 0.3
    run
    expect_code 0
    expect_calls 1.0.0
    ;;
*) fail "Unknown case $case" ;;
esac
echo passed
