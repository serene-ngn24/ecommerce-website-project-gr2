// Keeps a guest's "Thêm vào giỏ hàng" through the sign-in step.
// A guest has no cart, so the request (quy cách, số lượng and the chosen design files) is kept in this browser
// (IndexedDB) and sent to the normal /Cart/Add endpoint once the customer is signed in. Nothing is stored on the server
// before sign-in. The kept request expires after 30 minutes and is removed once used.
(() => {
    const body = document.body;
    const signedIn = body.dataset.signedIn === "true";
    const isCustomer = body.dataset.cartCustomer === "true";
    const addUrl = body.dataset.cartAddUrl;
    const loginUrl = body.dataset.loginUrl;
    const maxAge = 30 * 60 * 1000;
    const notify = (type, title, message) => window.IchigoNotify?.show({ type, title, message });

    function open() {
        return new Promise((resolve, reject) => {
            const request = indexedDB.open("ichigo-cart-resume", 1);
            request.onupgradeneeded = () => request.result.createObjectStore("pending");
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error);
        });
    }
    async function store(mode, value) {
        const db = await open();
        try {
            return await new Promise((resolve, reject) => {
                const tx = db.transaction("pending", mode);
                const objects = tx.objectStore("pending");
                const request = value === undefined ? objects.get("add") : value === null ? objects.delete("add") : objects.put(value, "add");
                tx.oncomplete = () => resolve(request.result);
                tx.onerror = () => reject(tx.error);
            });
        } finally { db.close(); }
    }
    const remember = value => store("readwrite", { ...value, savedAt: Date.now() });
    const forget = () => store("readwrite", null).catch(() => {});

    function goToLogin(returnPath) {
        const back = new URL(returnPath, location.origin);
        back.searchParams.set("resumeAdd", "1");
        location.assign(`${loginUrl}?returnUrl=${encodeURIComponent(back.pathname + back.search)}`);
    }

    // Product catalog quick add calls this instead of going straight to the login page.
    window.IchigoCartResume = {
        async rememberAndSignIn(fields) {
            try { await remember({ productOptionId: String(fields.ProductOptionId), quantity: String(fields.Quantity ?? 1), files: [] }); }
            catch { /* Private mode can block IndexedDB; the customer then adds the item again after signing in. */ }
            goToLogin(location.pathname + location.search);
        }
    };

    if (!signedIn) {
        // Product detail page: keep the form, including design files, before sending the guest to sign in.
        document.addEventListener("submit", async event => {
            const form = event.target.closest?.("[data-product-add-form]");
            if (!form) return;
            event.preventDefault();
            event.stopImmediatePropagation();
            if (!form.checkValidity()) { form.reportValidity(); return; }
            const data = new FormData(form);
            const files = [];
            for (const name of ["frontFile", "backFile"]) {
                const file = data.get(name);
                if (file instanceof File && file.size > 0) files.push({ name, file, fileName: file.name });
            }
            try {
                await remember({
                    productOptionId: String(data.get("ProductOptionId") || ""),
                    quantity: String(data.get("Quantity") || "1"),
                    customerNote: data.get("CustomerNote") ? String(data.get("CustomerNote")) : null,
                    files
                });
                notify("info", "Đăng nhập để thêm vào giỏ", "Lựa chọn của bạn được giữ lại và sẽ tự thêm vào giỏ sau khi đăng nhập.");
            } catch {
                notify("warning", "Đăng nhập để thêm vào giỏ", "Trình duyệt không lưu tạm được lựa chọn. Sau khi đăng nhập, vui lòng chọn lại.");
            }
            const page = new URL(location.href);
            if (data.get("ProductOptionId")) page.searchParams.set("productOptionId", String(data.get("ProductOptionId")));
            goToLogin(page.pathname + page.search);
        }, true);
        return;
    }

    // Signed in: finish a kept request once, then clean the address bar.
    (async () => {
        let pending;
        try { pending = await store("readonly"); } catch { return; }
        const resumed = new URL(location.href);
        if (resumed.searchParams.has("resumeAdd")) {
            resumed.searchParams.delete("resumeAdd");
            history.replaceState(history.state, "", resumed.pathname + resumed.search + resumed.hash);
        }
        if (!pending) return;
        await forget();
        if (Date.now() - (pending.savedAt || 0) > maxAge || !pending.productOptionId) return;
        if (!isCustomer) {
            notify("warning", "Chưa thêm vào giỏ", "Tài khoản này không dùng giỏ hàng. Hãy đăng nhập bằng tài khoản khách hàng.");
            return;
        }
        const token = document.querySelector("[data-cart-antiforgery] input[name='__RequestVerificationToken']")?.value;
        const payload = new FormData();
        payload.set("__RequestVerificationToken", token || "");
        payload.set("ProductOptionId", pending.productOptionId);
        payload.set("Quantity", pending.quantity || "1");
        if (pending.customerNote) payload.set("CustomerNote", pending.customerNote);
        payload.set("addRequestId", crypto.randomUUID());
        for (const item of pending.files || []) payload.set(item.name, item.file, item.fileName);
        try {
            const response = await fetch(addUrl, {
                method: "POST", body: payload, credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" }
            });
            const result = await response.json().catch(() => null);
            if (!response.ok || !result?.ok) throw new Error(result?.message);
            const count = result.state?.totalQuantity;
            document.querySelectorAll("[data-cart-count]").forEach(badge => {
                if (Number.isSafeInteger(count)) { badge.textContent = String(count); badge.hidden = count === 0; }
            });
            window.dispatchEvent(new CustomEvent("customer-cart-updated"));
            notify("success", "Đã thêm vào giỏ hàng", (result.message || "Đã thêm yêu cầu in vào giỏ hàng.") + " Lựa chọn trước khi đăng nhập đã được giữ lại.");
        } catch (error) {
            notify("error", "Chưa thêm được vào giỏ", error?.message || "Vui lòng chọn lại quy cách và bấm Thêm vào giỏ hàng.");
        }
    })();
})();
