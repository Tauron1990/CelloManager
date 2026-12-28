# Cello Manager Web App

## Publish the standalone client

Publish the Blazor WebAssembly client to produce static files that can be served by any static web host:

```powershell
dotnet publish .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj -c Release
```

The published site is in `NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\bin\Release\net11.0\publish\wwwroot`. It contains the WebAssembly runtime, app shell, web manifest, icons, and published service worker; it does not contain the API server.

## Host the client with its API

To publish the server and its bundled WebAssembly client together, run:

```powershell
dotnet publish .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -c Release
```

The hosting app serves the client shell and its API/SSE endpoints from the same origin. For a reverse-proxy subpath, configure `PathBase` (for example, `--PathBase=/cello`) so the host emits the matching base URL and keeps deep links working. If hosting the client separately, route its `/api` and `/health` requests to the backend on the same origin, or configure an equivalent same-origin reverse proxy.

## Database location

By default the host stores `spools.db` and `tasks.db` in `%APPDATA%\Tauron\CelloManager`. Set `DatabaseDirectory` (for example, `--DatabaseDirectory=C:\Temp\cello`) to use another directory; it is created if missing.

## Install and offline behavior

Service workers and PWA installation require a secure context: use HTTPS in deployment or `localhost` during development. Install the app using the browser's install option after the site is loaded. The published service worker precaches static app assets and can restore the app shell for offline navigation; it bypasses API and health requests. Data operations and live events still require the backend to be reachable.
