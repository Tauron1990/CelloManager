importScripts('./service-worker-assets.js');

const cachePrefix = 'cellomanager-pwa-';
const cacheName = `${cachePrefix}${self.assetsManifest.version}`;
// The manifest lists source maps that are not published. A single missing file would make cache.addAll fail.
const assetUrls = self.assetsManifest.assets
    .filter(asset => !asset.url.endsWith('.map'))
    .map(asset => new URL(asset.url, self.registration.scope).href);

self.addEventListener('install', event => {
    event.waitUntil(
        caches.open(cacheName)
            .then(cache => cache.addAll(assetUrls))
            .then(() => self.skipWaiting()));
});

self.addEventListener('activate', event => {
    event.waitUntil(
        caches.keys()
            .then(keys => Promise.all(keys
                .filter(key => key.startsWith(cachePrefix) && key !== cacheName)
                .map(key => caches.delete(key))))
            .then(() => self.clients.claim()));
});

self.addEventListener('fetch', event => {
    const request = event.request;
    if (request.method !== 'GET') {
        return;
    }

    const url = new URL(request.url);
    if (url.origin !== self.location.origin || isBackendRequest(url.pathname)) {
        return;
    }

    if (request.mode === 'navigate') {
        event.respondWith(
            fetch(request).catch(() => caches.open(cacheName)
                .then(cache => cache.match(new URL('index.html', self.registration.scope)))));
        return;
    }

    event.respondWith(caches.match(request).then(cached => cached || fetch(request)));
});

function isBackendRequest(pathname) {
    const scopePath = new URL(self.registration.scope).pathname;
    const appPath = (pathname.startsWith(scopePath) ? pathname.slice(scopePath.length) : pathname)
        .replace(/^\/+/, '')
        .toLowerCase();
    return appPath === 'api' || appPath.startsWith('api/') || appPath === 'health' || appPath.startsWith('health/');
}
