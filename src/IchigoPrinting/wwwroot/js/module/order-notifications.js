(() => {
    const bell = document.querySelector("[data-order-notification-count-url]");
    if (!bell) return;

    const badge = bell.querySelector(".order-notification-badge");
    const label = bell.dataset.orderNotificationLabel;
    let timer;
    let pending = false;
    let authorized = true;

    function schedule() {
        clearTimeout(timer);
        if (!document.hidden && authorized) timer = setTimeout(refresh, 30_000);
    }

    function showCount(count) {
        badge.hidden = count === 0;
        badge.textContent = count > 99 ? "99+" : String(count);
        bell.setAttribute("aria-label", count > 0 ? `${label}, ${count} chưa đọc` : label);
    }

    async function refresh() {
        if (document.hidden || pending || !authorized) return;
        pending = true;
        try {
            const response = await fetch(bell.dataset.orderNotificationCountUrl, {
                cache: "no-store",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                signal: AbortSignal.timeout(10_000)
            });
            if (response.status === 401 || response.status === 403 || response.redirected) {
                authorized = false;
                showCount(0);
            } else if (response.ok) {
                const { unreadCount } = await response.json();
                if (Number.isInteger(unreadCount) && unreadCount >= 0) showCount(unreadCount);
            }
        } catch {
            // Keep the last count during a temporary connection failure.
        } finally {
            pending = false;
            schedule();
        }
    }

    document.addEventListener("visibilitychange", () => {
        clearTimeout(timer);
        if (!document.hidden) void refresh();
    });
    window.addEventListener("pageshow", event => {
        if (event.persisted) void refresh();
    });
    schedule();
})();
