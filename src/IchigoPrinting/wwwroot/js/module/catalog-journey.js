(() => {
    const detail = document.querySelector('[data-product-detail]');
    if (!detail) return;
    const select = detail.querySelector('[data-product-option]');
    const button = detail.querySelector('[data-add-option]');
    const display = detail.querySelector('[data-detail-price]');
    const quantity = detail.querySelector('[data-option-quantity]');
    const back = detail.querySelector('[data-back-design]');
    const designStatus = detail.querySelector('[data-design-status]');
    const prices = new Map(Array.from(detail.querySelectorAll('template[data-option-price]'),
        item => [item.dataset.optionPrice, item.content]));
    function syncQuantity() {
        const value = Number(quantity.value);
        detail.querySelector('[data-detail-step="-1"]').disabled = !Number.isSafeInteger(value) || value <= 1;
        detail.querySelector('[data-detail-step="1"]').disabled = !Number.isSafeInteger(value) || value >= 2147483647;
    }
    function update() {
        const id = select.value;
        display.replaceChildren((prices.get(id) ?? prices.get('')).cloneNode(true));
        button.disabled = !id || !prices.has(id);
        const twoSided = select.selectedOptions[0]?.dataset.printSides === '2';
        if (!twoSided && back.querySelector('input').files.length) {
            back.querySelector('input').value = '';
            back.querySelector('[data-file-label]').textContent = 'Chọn file thiết kế';
            designStatus.textContent = 'Đã bỏ file mặt sau vì quy cách mới chỉ in một mặt.';
        }
        back.hidden = !twoSided;
        const url = new URL(location.href);
        if (!button.disabled) url.searchParams.set('productOptionId', id);
        else url.searchParams.delete('productOptionId');
        if (url.href !== location.href) history.replaceState(null, '', url);
        syncQuantity();
    }
    select.addEventListener('change', update);
    detail.querySelectorAll('[data-detail-step]').forEach(step => step.addEventListener('click', () => {
        const next = Number(quantity.value) + Number(step.dataset.detailStep);
        if (!Number.isSafeInteger(next) || next < 1 || next > 2147483647) return;
        quantity.value = next;
        syncQuantity();
    }));
    quantity.addEventListener('input', syncQuantity);
    quantity.addEventListener('change', () => {
        const value = Number(quantity.value);
        if (!Number.isSafeInteger(value) || value < 1) quantity.value = '1';
        else if (value > 2147483647) quantity.value = '2147483647';
        syncQuantity();
    });
    detail.querySelectorAll('[data-detail-file]').forEach(input => input.addEventListener('change', () => {
        input.closest('label').querySelector('[data-file-label]').textContent =
            input.files?.length ? 'Đã chọn file: ' + input.files[0].name : 'Chọn file thiết kế';
        designStatus.textContent = input.files?.length ? 'File đã chọn; sẽ tải lên khi thêm vào giỏ.' : '';
    }));
    // GD7-03: thêm vào giỏ ngay trên trang sản phẩm, không chuyển sang giỏ hàng; toast có nút "Xem giỏ hàng".
    detail.querySelector('[data-product-add-form]').addEventListener('submit', async event => {
        const form = event.target;
        if (!form.checkValidity() || button.disabled) { event.preventDefault(); return; }
        if (!window.fetch || !window.IchigoNotify) { button.disabled = true; button.textContent = 'Đang thêm vào giỏ...'; return; }
        event.preventDefault();
        const label = button.textContent;
        button.disabled = true;
        button.textContent = 'Đang thêm vào giỏ...';
        try {
            const response = await fetch(form.action, {
                method: 'POST', body: new FormData(form), credentials: 'same-origin',
                headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
            });
            const result = await response.json().catch(() => null);
            if (response.status === 401 && result?.loginUrl) { location.assign(result.loginUrl); return; }
            if (!response.ok || !result?.ok) throw new Error(result?.message || 'Chưa thêm được vào giỏ. Vui lòng thử lại.');
            const badge = document.querySelector('[data-cart-count]');
            if (badge && result.state) { badge.textContent = result.state.totalQuantity; badge.hidden = result.state.totalQuantity === 0; }
            window.IchigoNotify.show({ type: 'success', title: 'Đã thêm vào giỏ', message: result.message, action: { label: 'Xem giỏ hàng', href: '/Cart' } });
            const requestId = form.querySelector('[name=addRequestId]');
            if (requestId && window.crypto?.randomUUID) requestId.value = crypto.randomUUID();
            form.querySelectorAll('[data-detail-file]').forEach(input => {
                input.value = '';
                input.closest('label')?.querySelector('[data-file-label]')?.replaceChildren('Chọn file thiết kế');
            });
            designStatus.textContent = '';
        } catch (error) {
            window.IchigoNotify.show({ type: 'error', message: error.message });
        } finally {
            button.disabled = false;
            button.textContent = label;
        }
    });
    update();
})();
