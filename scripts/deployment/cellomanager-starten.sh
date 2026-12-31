#!/bin/sh
# Starts the server for the whole intranet. Additional arguments are passed to the server;
# for tests, always pass --DatabaseDirectory, otherwise the production data is used.

# Raise this number only if a new version cannot run with an older copy of this file.
CELLOMANAGER_STARTSKRIPT=1
export CELLOMANAGER_STARTSKRIPT

name='CelloManager.UI.Hosting'
code=0
child=
stopping=
interrupted=

stop() {
    stopping=1
    interrupted=1
    [ -z "$child" ] || kill -TERM "$child" 2>/dev/null
}

# The kernel cuts the name in "comm" after 15 characters; the first argument has the complete path.
is_running() {
    for process in /proc/[0-9]*; do
        short=
        { read -r short < "$process/comm"; } 2>/dev/null
        [ "$short" = 'CelloManager.UI' ] || continue
        path=$( { tr '\000' '\n' < "$process/cmdline" | head -n 1; } 2>/dev/null)
        [ "${path##*/}" = "$name" ] && return 0
    done
    return 1
}

# Only called after the program was aborted, so an unusual place of the library never prevents a start.
is_libicu_missing() {
    PATH="$PATH:/sbin:/usr/sbin" ldconfig -p 2>/dev/null | grep -q 'libicuuc\.so\.' && return 1
    directories="$LD_LIBRARY_PATH:/lib64:/usr/lib64:/usr/local/lib:/lib:/usr/lib:/usr/lib/x86_64-linux-gnu"
    old_ifs=$IFS
    IFS=:
    for directory in $directories; do
        for file in "$directory"/libicuuc.so.*; do
            [ -e "$file" ] && { IFS=$old_ifs; return 1; }
        done
    done
    IFS=$old_ifs
    return 0
}

# Background programs ignore Ctrl+C, so the server ends only through stop.
run_server() {
    # The console log would hide the address; the same entries are in the folder "Log".
    "$program" --urls=http://0.0.0.0:5000 "$@" >/dev/null &
    child=$!
    # A signal may have arrived before the number of the process was known.
    [ -z "$stopping" ] || kill -TERM "$child" 2>/dev/null
    while :; do
        interrupted=
        wait "$child"
        result=$?
        # 127: the signal arrived after the end of the server, whose code is already known.
        [ "$result" -eq 127 ] || code=$result
        [ -n "$interrupted" ] || break
    done
    child=
}

fail() {
    {
        echo
        for line in "$@"; do printf '  %s\n' "$line"; done
        echo
    } >&2
    exit 1
}

# The script may be started through a link. The settings and the log are located in its folder, the program in Versionen/<number>.
unset CDPATH
script=$(readlink -f -- "$0")
cd "$(dirname -- "$script")" || exit 1
# The server rejects the longer name with the domain.
computer=$(uname -n)
computer=${computer%%.*}

if is_running; then
    echo
    echo '  CelloManager ist bereits gestartet.'
    echo '  Adresse an diesem PC:  http://localhost:5000'
    echo "  An anderen Rechnern:   http://$computer:5000"
    echo
    # The service must not look as if it were running the server.
    [ -z "$CELLOMANAGER_DIENST" ] || exit 1
    exit 0
fi

trap stop INT TERM HUP QUIT

echo
echo '  CelloManager wird gestartet und ist in wenigen Sekunden erreichbar.'
echo
echo '  An diesem PC:         http://localhost:5000'
echo "  An anderen Rechnern:  http://$computer:5000"
echo
if [ -z "$CELLOMANAGER_DIENST" ]; then
    echo '  Dieses Terminal bitte offen lassen, solange CelloManager gebraucht wird.'
    echo '  Zum Beenden Strg+C druecken.'
    echo
fi

while [ -z "$stopping" ]; do
    # An update changes the first line of the file. It ends with CR LF.
    version=$(head -n 1 Versionen/aktiv.txt 2>/dev/null | tr -cd '0-9.')
    program="Versionen/$version/$name"
    if [ -z "$version" ] || [ ! -f "$program" ]; then
        fail 'FEHLER: Das Programm fehlt im Ordner "Versionen".' 'Bitte das ZIP vollstaendig entpacken.'
    fi

    # The ZIP contains no permissions.
    if [ ! -x "$program" ] && ! chmod u+x "$program" 2>/dev/null; then
        fail 'FEHLER: Das Programm darf nicht ausgefuehrt werden.' \
            'Bitte CelloManager mit dem Benutzer starten, dem dieser Ordner gehoert.'
    fi

    run_server "$@"
    # 10 asks for a start of the active version, for example after an update.
    [ "$code" -eq 10 ] || break
done

[ "$code" -ne 0 ] || exit 0
if [ -n "$stopping" ]; then
    # The server ended because of the signal, not because of a failure.
    case $code in 10 | 129 | 130 | 131 | 143) exit 0 ;; esac
fi

if [ "$code" -eq 134 ] && is_libicu_missing; then
    fail 'FEHLER: Die Systembibliothek "libicu" fehlt.' \
        'Bitte libicu installieren, wie in LIESMICH.txt im Abschnitt "Linux" beschrieben.'
fi

fail 'FEHLER: CelloManager wurde unerwartet beendet.' \
    'Vielleicht verwendet ein anderes Programm den Port 5000.' \
    'Einzelheiten stehen in der neuesten Datei im Ordner "Log".' \
    'Sicherungen vor Updates liegen bei den Daten im Ordner "Sicherungen",' \
    'normalerweise unter ~/.config/Tauron/CelloManager/Sicherungen.'
