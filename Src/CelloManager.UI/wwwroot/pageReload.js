// The session storage belongs to one browser tab and survives a reload.
const key = 'cellomanager-reloaded-version';

export function getRememberedVersion() {
    try {
        return sessionStorage.getItem(key);
    } catch {
        return null;
    }
}

export function remember(version) {
    try {
        sessionStorage.setItem(key, version);
        return sessionStorage.getItem(key) === version;
    } catch {
        return false;
    }
}

export function forget() {
    try {
        sessionStorage.removeItem(key);
    } catch {
        // Nothing can be remembered, so there is nothing to forget.
    }
}

export async function reload() {
    try {
        if ('serviceWorker' in navigator) {
            const registrations = await navigator.serviceWorker.getRegistrations();
            await Promise.all(registrations.map(registration => registration.unregister()));
        }
        if ('caches' in globalThis) {
            const names = await caches.keys();
            await Promise.all(names.filter(name => name.startsWith('cellomanager-pwa-')).map(name => caches.delete(name)));
        }
    } catch (error) {
        console.warn('Cached files could not be removed.', error);
    }
    location.reload();
}
