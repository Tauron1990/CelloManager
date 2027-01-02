export function getUserAgent() {
    return navigator.userAgent ?? '';
}

// Missing in an insecure context, that is over plain HTTP from everywhere except localhost.
export function canCopy() {
    return typeof navigator.clipboard?.writeText === 'function';
}

export async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false;
    }
}

// The address is relative to the base element of the page. Only the returned window tells whether the browser blocked the tab,
// therefore "noopener", which hides it, must not be used.
export function openTab(address) {
    const tab = window.open(address, '_blank');
    if (!tab || tab.closed) return 'blocked';
    tab.opener = null;
    return 'opened';
}
