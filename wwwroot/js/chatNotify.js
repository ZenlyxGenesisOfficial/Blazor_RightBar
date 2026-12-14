export function permission() {
    return 'Notification' in window ? Notification.permission : 'unsupported';
}

export async function requestPermission() {
    if (!('Notification' in window)) return 'unsupported';
    if (Notification.permission === 'default') {
        try { return await Notification.requestPermission(); }
        catch { return Notification.permission; }
    }
    return Notification.permission;
}

let permissionArmed = false;
export function armPermission() {
    if (permissionArmed || !('Notification' in window) || Notification.permission !== 'default') return;
    permissionArmed = true;
    const ask = () => {
        document.removeEventListener('pointerdown', ask, true);
        document.removeEventListener('keydown', ask, true);
        try {
            const r = Notification.requestPermission();
            if (r && r.catch) r.catch(() => { });
        } catch { }
    };
    document.addEventListener('pointerdown', ask, true);
    document.addEventListener('keydown', ask, true);
}

export function isPageActive() {
    return !document.hidden && document.hasFocus();
}

export function isHidden() {
    return document.hidden;
}

export function show(title, body, tag, dotnetRef, key) {
    if (!('Notification' in window)) {
        console.info('[chat] notifikasi tidak didukung browser ini');
        return false;
    }
    if (Notification.permission !== 'granted') {
        console.info('[chat] notifikasi tidak ditampilkan, izin =', Notification.permission);
        return false;
    }
    try {
        const n = new Notification(title, { body: body, tag: tag, renotify: true });
        n.onclick = () => {
            window.focus();
            n.close();
            dotnetRef.invokeMethodAsync('OpenFromNotification', key);
        };
        return true;
    } catch (e) {
        console.info('[chat] gagal membuat notifikasi', e);
        return false;
    }
}

let activeHandler = null;

export function watchActive(dotnetRef) {
    stopWatching();
    activeHandler = () => {
        if (!document.hidden && document.hasFocus()) {
            dotnetRef.invokeMethodAsync('OnPageActive').catch(() => { });
        }
    };
    window.addEventListener('focus', activeHandler);
    document.addEventListener('visibilitychange', activeHandler);
}

export function stopWatching() {
    if (activeHandler) {
        window.removeEventListener('focus', activeHandler);
        document.removeEventListener('visibilitychange', activeHandler);
        activeHandler = null;
    }
}

let presenceHandlers = null;

export function watchPresence(dotnetRef) {
    stopPresence();
    const onVis = () => {
        dotnetRef.invokeMethodAsync('OnVisibilityChanged', !document.hidden).catch(() => { });
    };
    const onHide = (e) => {
        if (e.persisted) return;
        dotnetRef.invokeMethodAsync('OnPageClosing').catch(() => { });
    };
    document.addEventListener('visibilitychange', onVis);
    window.addEventListener('pagehide', onHide);
    presenceHandlers = { onVis, onHide };
}

export function stopPresence() {
    if (presenceHandlers) {
        document.removeEventListener('visibilitychange', presenceHandlers.onVis);
        window.removeEventListener('pagehide', presenceHandlers.onHide);
        presenceHandlers = null;
    }
}

export function getBrowserId() {
    try {
        let id = localStorage.getItem('chat.browserId');
        if (!id || id.length < 32) {
            const b = new Uint8Array(24);
            crypto.getRandomValues(b);
            id = Array.from(b, x => x.toString(16).padStart(2, '0')).join('');
            localStorage.setItem('chat.browserId', id);
        }
        return id;
    } catch {
        return null;
    }
}
