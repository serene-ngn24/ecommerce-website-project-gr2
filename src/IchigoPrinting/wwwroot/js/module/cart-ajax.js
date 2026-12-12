(() => {
    const content = document.getElementById('cart-content');
    const feedback = document.querySelector('[data-cart-feedback]');
    if (!content || !feedback) return;
    document.documentElement.classList.add('cart-js');
    const pending = new Map();
    const uploading = new Set();
    const dialog = document.querySelector('[data-cart-dialog]');
    let working = false, timer, noticeTimer;

    const row = id => content.querySelector('[data-cart-row="' + id + '"]');
    const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
    const errorText = error => error instanceof TypeError
        ? 'Mất kết nối. Kiểm tra mạng và thử lại.' : error?.message || 'Không thể cập nhật giỏ hàng.';
    function notice(message, error = false) {
        // Dùng thông báo chung của website khi có (notify.js); giữ dòng trạng thái cũ cho trình đọc màn hình.
        if (window.IchigoNotify) window.IchigoNotify.show({ type: error ? 'error' : 'success', message });
        clearTimeout(noticeTimer);
        feedback.textContent = message;
        feedback.classList.toggle('is-error', error);
        noticeTimer = setTimeout(() => { feedback.textContent = ''; }, error ? 8000 : 3000);
    }
    async function refreshMarkup(full = false) {
        const response = await fetch('/Cart', { credentials: 'same-origin' });
        if (!response.ok) throw new Error('Không tải được trạng thái giỏ hàng.');
        const page = new DOMParser().parseFromString(await response.text(), 'text/html');
        if (full) {
            const y = window.scrollY;
            content.replaceChildren(...page.querySelector('#cart-content').childNodes);
            window.scrollTo(0, y);
        } else {
            const next = page.querySelector('.cart-suggestions');
            const current = content.querySelector('.cart-suggestions');
            if (next && current) current.replaceWith(next);
        }
    }
    function apply(state) {
        const serverIds = new Set(state.items.map(item => String(item.id)));
        for (const current of content.querySelectorAll('[data-cart-row]'))
            if (!serverIds.has(current.dataset.cartRow)) current.remove();
        for (const item of state.items) {
            const current = row(item.id);
            if (!current) continue;
            for (const form of current.querySelectorAll('form')) {
                const token = form.querySelector('[name="ConcurrencyToken"], [name="concurrencyToken"]');
                if (token) token.value = item.token;
            }
            const input = current.querySelector('[name=Quantity]');
            input.value = pending.has(item.id) ? pending.get(item.id) : item.quantity;
            current.querySelector('[data-cart-line-total]').textContent = item.lineTotal;
            const unit = current.querySelector('[data-cart-unit]');
            if (unit) unit.textContent = item.unitPrice;
            current.querySelector('[data-qty-step="-1"]').disabled = !item.available || Number(input.value) <= 1;
        }
        const badge = document.querySelector('[data-cart-count]');
        if (badge) { badge.textContent = state.totalQuantity; badge.hidden = state.totalQuantity === 0; }
        const count = content.querySelector('[data-cart-count-label]');
        if (count) count.textContent = state.count + ' dòng · ' + state.totalQuantity + ' sản phẩm';
        const quantity = content.querySelector('[data-cart-quantity]');
        if (quantity) quantity.textContent = state.totalQuantity;
        const subtotal = content.querySelector('[data-cart-subtotal]');
        if (subtotal) subtotal.textContent = state.subtotal;
        const checkout = content.querySelector('.cart-checkout-btn');
        if (checkout) {
            if (checkout.tagName === 'BUTTON') checkout.disabled = !state.canCheckout;
            else if (!state.canCheckout) checkout.setAttribute('aria-disabled', 'true');
            else checkout.removeAttribute('aria-disabled');
        }
    }
    async function reconcile() {
        const response = await fetch('/Cart/State', { credentials: 'same-origin' });
        if (!response.ok) throw new Error('Không thể đồng bộ giỏ hàng.');
        const state = await response.json();
        pending.clear();
        await refreshMarkup(true);
        apply(state);
        return state;
    }
    async function send(form) {
        const response = await fetch(form.action, {
            method: 'POST', body: new FormData(form), credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
        });
        const result = await response.json();
        if (!response.ok || !result.ok) throw new Error(result.message || 'Không thể cập nhật giỏ hàng.');
        return result;
    }
    async function drain() {
        if (working) return;
        working = true;
        try {
            while (pending.size) {
                const [id, target] = pending.entries().next().value;
                pending.delete(id);
                const current = row(id);
                if (!current) continue;
                const form = target === null ? current.querySelector('form[action$="/Remove"]')
                    : current.querySelector('.cart-quantity-form');
                if (!form) continue;
                if (target !== null) form.elements.Quantity.value = target;
                try {
                    const result = await send(form);
                    apply(result.state);
                    if (result.state.count === 0) await refreshMarkup(true);
                    // Xóa dòng có thể làm giỏ đủ điều kiện gửi yêu cầu: dựng lại toàn bộ để nút "Tiếp tục" thành liên kết thật.
                    else if (target === null) { await refreshMarkup(true); apply(result.state); }
                    if (!pending.size) notice(result.message);
                } catch (error) {
                    pending.clear();
                    try { await reconcile(); }
                    catch { /* The row stays visible until network recovery. */ }
                    notice(errorText(error), true);
                    break;
                }
            }
        } finally { working = false; if (pending.size) drain(); }
    }
    function queue(id, target, delay = 0) {
        pending.set(Number(id), target);
        clearTimeout(timer);
        timer = setTimeout(drain, delay);
    }
    async function flushQueue() {
        clearTimeout(timer);
        await drain();
        while (working) await pause(30);
    }
    async function upload(form) {
        const current = form.closest('[data-cart-row]');
        const id = Number(current.dataset.cartRow);
        if (uploading.has(id)) return;
        const input = form.querySelector('input[type=file]');
        if (!input.files?.length) return;
        await flushQueue();
        uploading.add(id);
        const status = form.querySelector('[data-upload-state]');
        const choice = form.querySelector('.cart-upload-choice');
        status.textContent = 'Đang tải lên...';
        status.classList.remove('is-error');
        choice.classList.add('is-uploading');
        input.disabled = true;
        for (const control of current.querySelectorAll('[data-qty-step], .cart-quantity-form input'))
            control.disabled = true;
        try {
            input.disabled = false;
            const payload = new FormData(form);
            input.disabled = true;
            const response = await fetch(form.action, {
                method: 'POST', body: payload, credentials: 'same-origin',
                headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
            });
            const result = await response.json().catch(() => null);
            if (!response.ok || !result?.ok)
                throw new Error(result?.message || (response.status === 413
                    ? 'File vượt giới hạn 20 MiB.' : 'Không thể tải thiết kế. Thử lại.'));
            await reconcile();
            document.querySelectorAll('.cart-notice').forEach(item => item.remove());
            notice(result.message || 'Đã tải thiết kế lên.');
        } catch (error) {
            try { await reconcile(); }
            catch {
                input.disabled = false;
                input.value = '';
                choice.classList.remove('is-uploading');
                for (const control of current.querySelectorAll('[data-qty-step], .cart-quantity-form input'))
                    control.disabled = false;
            }
            const latest = row(id)?.querySelector('[name=side][value="' + form.elements.side.value + '"]')?.closest('form');
            const inline = latest?.querySelector('[data-upload-state]');
            if (inline) { inline.textContent = errorText(error); inline.classList.add('is-error'); }
            notice(errorText(error), true);
        } finally { uploading.delete(id); }
    }
    content.addEventListener('click', event => {
        if (uploading.size && event.target.closest('.cart-checkout-btn')) {
            event.preventDefault();
            notice('Đợi tải thiết kế hoàn tất trước khi tiếp tục.', true);
            return;
        }
        const unavailableCheckout = event.target.closest('.cart-checkout-btn[aria-disabled="true"]');
        if (unavailableCheckout) {
            event.preventDefault();
            notice('Kiểm tra lại quy cách và file thiết kế trước khi tiếp tục.', true);
            return;
        }
        const button = event.target.closest('[data-qty-step]');
        if (!button) return;
        const current = button.closest('[data-cart-row]');
        if (uploading.has(Number(current.dataset.cartRow))) return;
        const input = current.querySelector('[name=Quantity]');
        const next = Number(input.value) + Number(button.dataset.qtyStep);
        if (!Number.isSafeInteger(next) || next < 1 || next > 2147483647) return;
        input.value = next;
        current.querySelector('[data-qty-step="-1"]').disabled = next <= 1;
        queue(current.dataset.cartRow, next, 180);
    });
    content.addEventListener('input', event => {
        if (!event.target.matches('.cart-quantity-form [name=Quantity]')) return;
        const input = event.target;
        const value = Number(input.value);
        if (Number.isSafeInteger(value) && value >= 1 && value <= 2147483647)
            queue(input.closest('[data-cart-row]').dataset.cartRow, value, 650);
    });
    content.addEventListener('change', event => {
        if (!event.target.matches('.cart-upload-form input[type=file]')) return;
        if (event.target.files?.length) upload(event.target.form);
    });
    content.addEventListener('submit', async event => {
        const form = event.target;
        if (!form.closest('[data-cart-row]')) return;
        if (form.classList.contains('cart-upload-form')) {
            event.preventDefault();
            upload(form);
            return;
        }
        if (form.classList.contains('cart-quantity-form')) {
            event.preventDefault();
            if (form.checkValidity())
                queue(form.closest('[data-cart-row]').dataset.cartRow, Number(form.elements.Quantity.value));
            return;
        }
        if (!form.querySelector('[data-has-design]')) return;
        event.preventDefault();
        const current = form.closest('[data-cart-row]');
        const button = form.querySelector('[data-has-design]');
        if (button.dataset.hasDesign === 'true' && dialog?.showModal) {
            dialog.showModal();
            const answer = await new Promise(resolve => {
                dialog.querySelector('[data-cart-cancel]').onclick = () => resolve(false);
                dialog.querySelector('[data-cart-confirm]').onclick = () => resolve(true);
                dialog.oncancel = () => resolve(false);
            });
            dialog.close();
            if (!answer) return;
        }
        queue(current.dataset.cartRow, null);
    });
})();
