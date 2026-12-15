(() => {
    const panel = document.querySelector('[data-sepay-status-url]');
    if (!panel) return;
    async function poll() {
        try {
            const response = await fetch(panel.dataset.sepayStatusUrl, {cache: 'no-store', credentials: 'same-origin'});
            if (response.ok) {
                const state = await response.json();
                if (state.finished) { window.location.assign(panel.dataset.sepayDetailsUrl); return; }
                if (state.refresh) { window.location.reload(); return; }
            }
        } catch (_) { /* network outage: retry */ }
        setTimeout(poll, 3000);
    }
    setTimeout(poll, 3000);
})();
