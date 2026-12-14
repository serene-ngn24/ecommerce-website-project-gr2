(() => {
    const cards = [...document.querySelectorAll('[data-product-quick]')];
    if (!cards.length) return;
    const dialog = document.querySelector('[data-quick-dialog]');
    const select = dialog.querySelector('#quick-option');
    const quantity = dialog.querySelector('#quick-quantity');
    const toast = document.querySelector('[data-quick-toast]');
    const pending = new Map();
    const busyAdds = new Set();
    const errorText = error => error instanceof TypeError
        ? 'Mất kết nối. Kiểm tra mạng và thử lại.' : error?.message || 'Không thể cập nhật giỏ hàng.';
    let state = { items: [], totalQuantity: 0 }, activeCard, toastTimer;

    function message(text, error = false) {
        clearTimeout(toastTimer);
        toast.textContent = text;
        toast.classList.toggle('is-error', error);
        toastTimer = setTimeout(() => { toast.textContent = ''; }, error ? 6500 : 3500);
    }
    async function refresh() {
        const response = await fetch('/Cart/State', { credentials: 'same-origin' });
        if (response.status === 401 || response.redirected && response.url.includes('/Account/Login')) {
            state = { items: [], totalQuantity: 0 };
            render();
            return;
        }
        if (!response.ok) throw new Error('Không tải được trạng thái giỏ hàng.');
        state = await response.json();
        render();
    }
    function render() {
        const badge = document.querySelector('[data-cart-count]');
        if (badge) { badge.textContent = state.totalQuantity; badge.hidden = state.totalQuantity === 0; }
        for (const card of cards) {
            const id = Number(card.dataset.productId);
            const candidates = state.items.filter(item => item.productId === id && !item.hasDesign && !item.hasNote);
            const add = card.querySelector('[data-quick-add]');
            const stepper = card.querySelector('[data-quick-stepper]');
            if (candidates.length === 1) {
                card.dataset.cartItemId = candidates[0].id;
                add.hidden = true;
                stepper.hidden = false;
                stepper.querySelector('output').textContent = candidates[0].quantity;
            } else {
                delete card.dataset.cartItemId;
                add.hidden = false;
                stepper.hidden = true;
                add.textContent = candidates.length > 1 ? 'Xem giỏ hàng' : 'Thêm vào giỏ';
                card.dataset.ambiguous = candidates.length > 1 ? 'true' : 'false';
            }
        }
    }
    async function post(url, fields) {
        const payload = new FormData();
        payload.append('__RequestVerificationToken', document.querySelector('.product-quick-token [name=__RequestVerificationToken]').value);
        for (const [name, value] of Object.entries(fields)) payload.append(name, String(value));
        const response = await fetch(url, {
            method: 'POST', body: payload, credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
        });
        const result = await response.json().catch(() => null);
        if (response.status === 401 && result?.loginUrl) {
            // Keep the guest's choice so it is added to the cart right after sign-in (cart-resume.js).
            if (window.IchigoCartResume) await window.IchigoCartResume.rememberAndSignIn(fields);
            else location.assign(result.loginUrl);
            return null;
        }
        if (!response.ok || !result?.ok) throw new Error(result?.message || 'Không thể cập nhật giỏ hàng.');
        state = result.state;
        render();
        return result;
    }
    async function add(card, optionId, count) {
        if (busyAdds.has(card)) return;
        busyAdds.add(card);
        const button = card.querySelector('[data-quick-add]');
        button.setAttribute('aria-busy', 'true');
        try {
            const requestId = card.dataset.pendingRequestId || crypto.randomUUID();
            card.dataset.pendingRequestId = requestId;
            const result = await post('/Cart/Add', {
                ProductOptionId: optionId, Quantity: count, addRequestId: requestId
            });
            if (result) {
                delete card.dataset.pendingRequestId;
                message('Đã thêm vào giỏ. Bạn có thể bổ sung thiết kế trong giỏ hàng.');
            }
            return !!result;
        } catch (error) {
            try {
                await refresh();
                if (candidatesFor(card).length) delete card.dataset.pendingRequestId;
            } catch { /* Reuse the same request key after network recovery. */ }
            message(errorText(error), true);
            return false;
        } finally {
            busyAdds.delete(card);
            button.removeAttribute('aria-busy');
        }
    }
    function candidatesFor(card) {
        return state.items.filter(item => item.productId === Number(card.dataset.productId) && !item.hasDesign && !item.hasNote);
    }
    async function drain(card) {
        const work = pending.get(card);
        if (!work || work.busy) return;
        work.busy = true;
        try {
            while (pending.has(card)) {
                const target = work.target;
                const item = candidatesFor(card).find(candidate => candidate.id === work.id);
                if (!item) { pending.delete(card); break; }
                try {
                    const result = target <= 0
                        ? await post('/Cart/Remove', { CartItemId: item.id, ConcurrencyToken: item.token })
                        : await post('/Cart/UpdateQuantity', {
                            CartItemId: item.id, ConcurrencyToken: item.token, Quantity: target
                        });
                    if (!result) break;
                    if (work.target === target) pending.delete(card);
                    if (target <= 0) pending.delete(card);
                } catch (error) {
                    pending.delete(card);
                    try { await refresh(); } catch { /* Retry remains available. */ }
                    message(errorText(error), true);
                    break;
                }
            }
        } finally { work.busy = false; }
    }
    document.addEventListener('click', event => {
        const addButton = event.target.closest('[data-quick-add]');
        if (addButton) {
            const card = addButton.closest('[data-product-quick]');
            if (card.dataset.ambiguous === 'true') { event.preventDefault(); location.assign('/Cart'); return; }
            event.preventDefault();
            if (busyAdds.has(card)) return;
            const options = [...card.querySelector('[data-quick-options]').content.querySelectorAll('option')];
            if (options.length === 1) { add(card, options[0].value, 1); return; }
            activeCard = card;
            dialog.querySelector('[data-quick-title]').textContent = card.closest('.product').querySelector('.product__title').textContent;
            select.replaceChildren(new Option('Chọn quy cách', ''), ...options.map(option => option.cloneNode(true)));
            quantity.value = '1';
            dialog.querySelector('[data-quick-dialog-status]').textContent = '';
            dialog.showModal();
            select.focus();
            return;
        }
        const step = event.target.closest('[data-quick-step]');
        if (!step) return;
        const card = step.closest('[data-product-quick]');
        const item = candidatesFor(card).find(candidate => String(candidate.id) === card.dataset.cartItemId);
        if (!item) { refresh().catch(() => message('Không đồng bộ được giỏ hàng.', true)); return; }
        const current = pending.get(card);
        const target = (current?.target ?? item.quantity) + Number(step.dataset.quickStep);
        if (!Number.isSafeInteger(target) || target < 0 || target > 2147483647) return;
        if (current) current.target = target;
        else pending.set(card, { id: item.id, target, busy: false });
        drain(card);
    });
    dialog.querySelector('[data-quick-close]').addEventListener('click', () => dialog.close());
    dialog.querySelector('[data-quick-option-form]').addEventListener('submit', async event => {
        event.preventDefault();
        if (!event.target.checkValidity() || !activeCard) return;
        const button = event.target.querySelector('[type=submit]');
        button.disabled = true;
        const added = await add(activeCard, select.value, Number(quantity.value));
        button.disabled = false;
        if (added) dialog.close();
    });
    window.addEventListener('pageshow', () => refresh().catch(() => message('Không đồng bộ được giỏ hàng.', true)));
})();
