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
