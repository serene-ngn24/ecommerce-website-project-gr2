(() => {
    const body = document.body;
    const isCustomer = body.dataset.cartCustomer === "true";
    const linesUrl = body.dataset.cartLinesUrl;
    const addUrl = body.dataset.cartAddUrl;
    const changeUrl = body.dataset.cartChangeUrl;
    const loginUrl = body.dataset.loginUrl;
    const token = document.querySelector("[data-cart-antiforgery] input[name='__RequestVerificationToken']")?.value
        ?? document.querySelector("input[name='__RequestVerificationToken']")?.value
        ?? "";
    let lines = [];
    let loading = null;

    function updateCartBadge() {
        const quantity = lines.reduce((sum, line) => sum + Number(line.quantity || 0), 0);
        document.querySelectorAll("[data-cart-count]").forEach(badge => {
            badge.textContent = String(quantity);
            badge.hidden = quantity === 0;
            badge.setAttribute("aria-hidden", "true");
            badge.closest(".cart-header-link")?.setAttribute("aria-label", quantity ? `Giỏ hàng: ${quantity} sản phẩm` : "Giỏ hàng");
        });
    }

    function signInForCart() {
        const returnUrl = location.pathname + location.search + location.hash;
        location.assign(`${loginUrl}?returnUrl=${encodeURIComponent(returnUrl)}`);
    }

    async function load() {
        if (!isCustomer) {
            lines = [];
            updateCartBadge();
            return lines;
        }
        if (loading) return loading;
        loading = (async () => {
            try {
                const response = await fetch(linesUrl, { cache: "no-store", credentials: "same-origin" });
                if (response.redirected) {
                    signInForCart();
                    throw new Error("Vui lòng đăng nhập để xem giỏ hàng.");
                }
                if (!response.ok) {
                    if (response.status === 401 || response.status === 403) signInForCart();
                    throw new Error("Không tải được giỏ hàng.");
                }
                lines = await response.json();
                updateCartBadge();
                window.dispatchEvent(new CustomEvent("customer-cart-updated", { detail: lines }));
                return lines;
            } finally {
                loading = null;
            }
        })();
        return loading;
    }

    async function post(url, data) {
        if (!isCustomer) {
            signInForCart();
            return false;
        }
        try {
            const response = await fetch(url, {
                method: "POST",
                credentials: "same-origin",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify(data)
            });
            if (response.redirected) {
                signInForCart();
                return false;
            }
            if (!response.ok) {
                if (response.status === 401 || response.status === 403) signInForCart();
                if (response.status === 409) await load();
                return false;
            }
            await load();
            return true;
        } catch {
            return false;
        }
    }

    window.Cart = {
        getCart: () => lines.slice(),
        load,
        updateCartBadge,
        addOption: (productOptionId, quantity) => post(addUrl, { productOptionId: Number(productOptionId), quantity: Number(quantity) }),
        setLineQuantity: (line, quantity) => post(changeUrl, {
            id: Number(line.id), quantity: Number(quantity), concurrencyToken: line.concurrencyToken
        }),
        addToCart: (productOptionId, quantity = 1) => post(addUrl, { productOptionId: Number(productOptionId), quantity: Number(quantity) })
    };

    if (isCustomer) void load().catch(() => {});
    else updateCartBadge();
    window.addEventListener("pageshow", () => { void load().catch(() => {}); });
    document.addEventListener("visibilitychange", () => {
        if (document.visibilityState === "visible") void load().catch(() => {});
    });
})();
