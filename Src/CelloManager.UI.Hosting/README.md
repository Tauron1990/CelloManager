# Cello Manager Web App

## Publish the standalone client

Publish the Blazor WebAssembly client to produce static files that can be served by any static web host:

```powershell
dotnet publish .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj -c Release
```

The published site is in
`Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\bin\Release\net11.0\publish\wwwroot`. It contains the
WebAssembly runtime, app shell, web manifest, icons, and published service worker; it does not contain the API server.

## Host the client with its API

To publish the server and its bundled WebAssembly client together, run:

```powershell
dotnet publish .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -c Release
```

The hosting app serves the user interface and its API/SSE endpoints from the same origin. On the first visit of a browser it
runs the user interface itself over a WebSocket connection to `/_blazor`, so a reverse proxy must allow WebSockets. For a reverse-proxy subpath,
configure `PathBase` (for example, `--PathBase=/cello`) so the host emits the matching base URL and keeps deep links
working. If hosting the client separately, route its `/api` and `/health` requests to the backend on the same origin, or
configure an equivalent same-origin reverse proxy.

## Run a release ZIP

Every release on GitHub contains two ZIPs with the self-contained host, one for `win-x64` and one for `linux-x64`; no .NET
installation is needed. Extract the one for your system and start it:

- Windows: double-click `CelloManager starten.cmd`. The program is `CelloManager.UI.Hosting.exe`.
- Linux: run `sh cellomanager-starten.sh`, or set up the systemd user service from the template `cellomanager.service`. The
  program is `CelloManager.UI.Hosting` and needs the system library `libicu`.

Both scripts start the server on port 5000 for the whole intranet without administrator rights and pass their arguments to
the host; for tests, always pass `--DatabaseDirectory`, otherwise it opens the real databases. The German user guide,
including the start at logon, the service and the firewall rule, is the `README.md` in the repository root, shipped as
`LIESMICH.txt`.

### Folder structure

```text
CelloManager starten.cmd    Linux: cellomanager-starten.sh and cellomanager.service
LIESMICH.txt
appsettings.json            optional, own settings for all versions
Log\                        log files and update.txt with the messages of failed updates
Versionen\aktiv.txt         active version and state of the last update
Versionen\<number>\         one self-contained host per version
```

`scripts\New-Release.ps1` creates this structure; `dotnet publish` alone only creates the content of a version folder.

Settings are applied in this order, the later ones win: bundled `appsettings.json` of the version, `appsettings.json`
beside the start script, environment variables, arguments. Updates never change the file beside the start script.

To start the program in `Versionen\<number>` directly, for example for tests, pass `--DatabaseDirectory`. It
finds its web files, settings and log folder by its own location. Without the start script it cannot update itself, and it
refuses to start while an update is pending.

- Without `--urls` the host only listens on `localhost`. For access from other machines on the intranet, start it with,
  for example, `--urls=http://0.0.0.0:5000`.
- Data is stored as described under "Database location"; back it up before replacing an older version.
- To open the application under another host name, set `TrustedHosts`; see
  [Protection against foreign websites](#protection-against-foreign-websites).

## Automatic update

The host asks GitHub for the latest release 15 seconds after the start and then daily. After a click in the tab
`options/update` it downloads the ZIP, compares the SHA-256 checksum and unpacks the version into its own folder. Then:

1. It stores the version as pending in `aktiv.txt` and ends with exit code 10. The start script starts the active version
   again, which is still the old one.
2. The old version sees the pending update before it opens any database. It saves `spools.db` and `tasks.db`, starts the
   new version as a child process and waits at most two minutes.
3. The new version answers requests with 503 until its web server listens and it has made itself the active version. From
   then on nothing is ever restored automatically. The old process stays as the parent and passes on the exit code, so two
   processes are visible until the next start of the script.
4. If the new version does not get ready, the old one restores the databases, records the failure and starts again.

Backups are in `Sicherungen` inside the database directory, one folder per update; the last three stay. After a successful
start only the running and the previous version stay in `Versionen`.

### Disable the update

Set `Update:Enabled` to `false` if versions are exchanged in another way, for example with a container image:

- `appsettings.json` beside the start script: `{ "Update": { "Enabled": false } }`
- environment variable: `Update__Enabled=false`
- argument of the start script: `--Update:Enabled=false`

The host then never contacts GitHub and rejects the installation. The tab `options/update` stays and shows the reason; its
button `Jetzt prüfen` has no effect. An update that is already pending is still completed at the next start. A value that is
neither `true` nor `false` prevents the start.

The backup before an update is part of the built-in update. Whoever exchanges versions in another way must back up the
databases first, because a new version may migrate them.

### Contract between versions

Older and newer versions read these, so they must stay compatible:

- `Versionen\aktiv.txt`: the first line is the version that the start script starts, the second line the state as JSON
  (`Active`, `Previous`, `Pending`, `LastUpdate`). The first line wins. Line ends are CR LF, without a byte order mark.
- Exit code 10: the start script starts the active version again. 0 ends it silently, everything else shows an error.
- `CELLOMANAGER_STARTSKRIPT`: set by the start script to its own number.
- `CELLOMANAGER_ERSTSTART`: set by the old version to the number of the version that it starts for the first time.
- `CELLOMANAGER_DIENST`: set by the service template for Linux. A start while CelloManager is already running then ends with
  1 instead of 0, because the service would otherwise look as if it ran the server.
- SIGTERM on Linux: the request for an orderly end. The start script answers SIGINT, SIGTERM, SIGHUP and SIGQUIT by sending
  SIGTERM to the server and waits for its end; the old version passes the request on to the version that it started.

### Number of the start script

An update never replaces the start script. Raise its number only if a new version cannot run with an older copy of the
script. Installations with a lower number then offer the installation by hand instead of the update. Each system has its own
number, so a newer script on one system does not block the update on the other. `New-Release.ps1` publishes the numbers:

- Windows: as `<!-- Startskript: N -->` at the end of the release text.
- Linux: in the label of the ZIP on GitHub, `CelloManager-X-linux-x64.zip (Startskript N)`. Installed Windows versions
  remove only their own marker from the release text and would show a second one to their users.

## Database location

By default the host stores `spools.db` and `tasks.db` in `%APPDATA%\Tauron\CelloManager`, on Linux in
`~/.config/Tauron/CelloManager` (`XDG_CONFIG_HOME` replaces `~/.config`). Set `DatabaseDirectory` (for example,
`--DatabaseDirectory=C:\Temp\cello`) to use another directory; it is created if missing.

Every night at 3:00 in the time zone of the server the host updates the statistics of both databases and compacts a file
if more than a quarter of it is empty. This needs free space of twice the size of the file on the same drive, and SQLite
also uses the folder for temporary files. A container usually runs in UTC; set the environment variable TZ to change
that.

## Import directories

Path-based imports (`/api/spool-manager/import` and `/api/spool-manager/legacy-import`) only open files below permitted
directories. By default this is `Documents\CelloManager\Import` of the account running the host, on Linux
usually `~/Documents/CelloManager/Import`; the directory is not created automatically. Configure `Import:AllowedDirectories` to use other directories:

```json
{
  "Import": {
    "AllowedDirectories": [
      "%USERPROFILE%\\Documents\\CelloManager\\Import",
      "D:\\CelloImports"
    ]
  }
}
```

- The configured list replaces the default, so include the default directory if it should stay permitted. Entries must
  be absolute; environment variables are expanded.
- An absolute path must be located below one of the directories. A relative path is looked up in each directory in the
  listed order and the first match is used; subdirectories must be part of the path.
- Inventory imports require `.json`, legacy imports `.db`. Paths that contain symbolic links or junctions below a
  permitted directory are rejected.
- Missing and forbidden files return the same error; the reason is only written to the log.
- A JSON import is an object with the lists `Spools` and `Prices`, of which one may be missing, or a plain list of spools
  as written by older versions. It must contain at least one record; field names ignore case.
- Spools need `Name`, `Category`, `Amount` and `NeedAmount`; amounts are whole numbers from -1 (not set) to 32766. Prices
  need `Name` (the category), `Price` and `Lenght`; -1 means not set. One invalid record rejects the whole import.
- An import changes existing records and adds missing ones; it never deletes.
- A failed import returns status 422 with `name` and `message` as JSON; a successful import returns 200.
- `/api/spool-manager/export` answers a failed export in the same way. It contains spools and prices; versions that
  only know the plain list cannot import it.
- The editor's `Import / Export` tab uses these endpoints. `/api/import-file-manager/content?path=` lists the permitted
  directories, or the subfolders, `.json` and `.db` files of one folder. The full paths of the permitted directories are
  therefore visible to every user of the application. Missing and forbidden folders both return `null`.

## Protection against foreign websites

The host rejects requests that other websites send through the user's browser. This works over plain HTTP and without
authentication:

- Writing requests from another origin are answered with 403. Another port or scheme counts as another origin.
- Requests are only answered for IP addresses, `localhost`, the machine name and `<machine name>.local`; other host
  names get 400. This prevents DNS rebinding.
- Other websites cannot embed the application in a frame.

If the application is opened under another name, for example a router-assigned DNS name or the public name of a reverse
proxy, add that name without scheme and port:

```json
{
  "TrustedHosts": [ "cello.example.com", "my-pc.fritz.box" ]
}
```

A reverse proxy should pass the original `Host` header, including a non-default port. This protection is no access
control: everyone who can reach the port directly can still use the API with a non-browser client.

A proxy must also send `X-Forwarded-For`, `Forwarded` or `Via`. A proxy on the PC of the server would otherwise look like a
local browser, and everybody could edit feedback. TCP forwarding such as `netsh interface portproxy` cannot be recognized.
In a container feedback cannot be edited at all.

## HTTPS

HTTPS is off by default. It runs beside HTTP on its own port; there is no redirect and no HSTS. It is turned on in the tab
`options/https` on the PC of the server or with these settings:

- `Https:Enabled`: `true` or `false` (default)
- `Https:Port`: 1 to 65535, default 5001
- `Https:CertificateFile`: own PFX, P12 or PEM file; without it the host creates a root certificate and renews the
  certificate of the server by itself
- `Https:KeyFile`: key file for a PEM file without a private key
- `Https:Password`: password of the PFX file or of the key
- `Https:AllowHttp`: `false` closes HTTP for other computers, default `true`; without effect while HTTPS is off

If one of them exists, even blank, only the configuration counts and the tab is locked; the settings of the tab stay stored.
An invalid value prevents the start. Every other problem, for example an occupied port or an unusable file, is shown in the
tab and logged, and the host runs on with HTTP.

The port is opened where HTTP is reachable. The addresses are read from the first of these sources that exists:
`Kestrel:Endpoints`, `urls`, `HTTP_PORTS` and `HTTPS_PORTS`, and finally `http://localhost:5000`. Without `--urls`, HTTPS is
therefore only available on `localhost` as well.

The folder `Https` in the directory of the databases holds `root.pem`, `server.pem` (both with their private keys) and
`settings.json` (with the password of an own file). On Windows only the user who runs the host, administrators and SYSTEM can
read it; on Linux it has the mode 700 and its files 600. The permissions are set again at every start. The root certificate
is limited to the names of the server (`localhost`, the machine name, `<machine name>.local`, `TrustedHosts`) and private
addresses. A missing or damaged root certificate is never replaced silently.

Windows needs a stored key for the TLS handshake. The host keeps it in the key store of the user as `CelloManager.Https.*`,
at most two per directory of the databases; it cannot be exported and is deleted at an orderly end. Intermediate
certificates of an own file are added to the intermediate store of the user on Windows. They do not become trusted by that.

When HTTP is closed, other computers only receive a page with the new address, the root certificate and `/health` over HTTP;
open connections end at once. The unencrypted connection to the host counts, not `X-Forwarded-Proto`. A reverse proxy
therefore counts as another computer, also on the PC of the server, and has to connect to the HTTPS port.

## Install and offline behavior

By default the application is used on an intranet over plain HTTP, without an HTTPS certificate. Browsers only allow service
workers and PWA installation in a secure context (HTTPS or `localhost`), so neither is available to other machines then;
there the application runs as a regular website and needs a connection to the host. With [HTTPS](#https) both are also
available to other machines that trust the certificate. If a user only passes the warning of the browser, everything works
except the service worker and the installation.

On `localhost` or over trusted HTTPS, install the app using the browser's install option after the site is loaded. The published service
worker precaches static app assets and can restore the app shell for offline navigation; it bypasses API and health
requests. Data operations and live events still require the backend to be reachable.

No other feature may depend on a secure context, because plain HTTP stays the default.

