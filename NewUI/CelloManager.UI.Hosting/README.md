# Cello Manager Web App

## Publish the standalone client

Publish the Blazor WebAssembly client to produce static files that can be served by any static web host:

```powershell
dotnet publish .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj -c Release
```

The published site is in
`NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\bin\Release\net11.0\publish\wwwroot`. It contains the
WebAssembly runtime, app shell, web manifest, icons, and published service worker; it does not contain the API server.

## Host the client with its API

To publish the server and its bundled WebAssembly client together, run:

```powershell
dotnet publish .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -c Release
```

The hosting app serves the client shell and its API/SSE endpoints from the same origin. For a reverse-proxy subpath,
configure `PathBase` (for example, `--PathBase=/cello`) so the host emits the matching base URL and keeps deep links
working. If hosting the client separately, route its `/api` and `/health` requests to the backend on the same origin, or
configure an equivalent same-origin reverse proxy.

## Run a release ZIP

The release ZIP on GitHub contains the self-contained host for `win-x64`; no .NET installation is needed. Extract it and
double-click `CelloManager starten.cmd`. It starts the server on port 5000 for the whole intranet without administrator
rights and passes its arguments to the host; for tests, always pass `--DatabaseDirectory`, otherwise it opens the real
databases. The German user guide, including the start at logon and the firewall rule, is the `README.md` in the repository
root, shipped as `LIESMICH.txt`.

To start `CelloManager.UI.Hosting.exe` directly, do so from its own folder, because the content root and the log file
depend on the working directory.

- Without `--urls` the host only listens on `localhost`. For access from other machines on the intranet, start it with,
  for example, `--urls=http://0.0.0.0:5000`.
- Data is stored as described under "Database location"; back it up before replacing an older version.
- To open the application under another host name, set `TrustedHosts`; see
  [Protection against foreign websites](#protection-against-foreign-websites).

## Database location

By default the host stores `spools.db` and `tasks.db` in `%APPDATA%\Tauron\CelloManager`. Set `DatabaseDirectory` (for
example, `--DatabaseDirectory=C:\Temp\cello`) to use another directory; it is created if missing.

## Import directories

Path-based imports (`/api/spool-manager/import` and `/api/spool-manager/legacy-import`) only open files below permitted
directories. By default this is `Documents\CelloManager\Import` of the account running the host; the directory is not
created automatically. Configure `Import:AllowedDirectories` to use other directories:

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

## Install and offline behavior

The application is deployed on an intranet over plain HTTP, without an HTTPS certificate. Browsers only allow service
workers and PWA installation in a secure context (HTTPS or `localhost`), so neither is available to other machines on
the intranet; there the application runs as a regular website and needs a connection to the host.

On `localhost`, install the app using the browser's install option after the site is loaded. The published service
worker precaches static app assets and can restore the app shell for offline navigation; it bypasses API and health
requests. Data operations and live events still require the backend to be reachable.

If a certificate trusted by the client machines ever becomes available, installation and the offline shell could be used
across the intranet as well. This is not planned, and no feature may depend on it.

