(() => {
    const form = document.getElementById("checkout-form");
    const fee = document.getElementById("checkout-shipping-fee");
    const total = document.getElementById("checkout-total");
    if (!form || !fee || !total) return;
    const picker = document.querySelector('[data-province-picker]');
    if (picker) {
        const input = picker.querySelector('input');
        const list = picker.querySelector('[role="listbox"]');
        const options = [...list.querySelectorAll('[role="option"]')];
        const fold = value => value.toLocaleLowerCase('vi').replace(/đ/g, 'd')
            .normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim();
        let active = -1;
        const close = () => { list.hidden = true; input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant'); };
        const visible = () => options.filter(option => !option.hidden);
        const refresh = () => {
            const query = fold(input.value);
            options.forEach(option => { option.hidden = query !== '' && !fold(option.dataset.value).includes(query); });
            active = -1;
            list.hidden = visible().length === 0;
            input.setAttribute('aria-expanded', String(!list.hidden));
            input.setCustomValidity(options.some(option => option.dataset.value === input.value) || !input.value ? '' : 'Chọn tỉnh/thành phố trong danh sách.');
        };
        const choose = option => {
            input.value = option.dataset.value;
            input.setCustomValidity('');
            options.forEach(value => value.setAttribute('aria-selected', String(value === option)));
            close();
            input.dispatchEvent(new Event('input', { bubbles: true }));
            input.focus();
            close();
        };
        input.addEventListener('focus', refresh);
        input.addEventListener('input', refresh);
        input.addEventListener('keydown', event => {
            const matches = visible();
            if (event.key === 'Escape') { close(); return; }
            if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
                event.preventDefault();
                if (list.hidden) refresh();
                const choices = visible();
                if (!choices.length) return;
                active = (active + (event.key === 'ArrowDown' ? 1 : -1) + choices.length) % choices.length;
                choices.forEach(option => option.setAttribute('aria-selected', String(option === choices[active])));
                choices[active].id ||= `checkout-province-option-${options.indexOf(choices[active])}`;
                input.setAttribute('aria-activedescendant', choices[active].id);
                choices[active].scrollIntoView({ block: 'nearest' });
            } else if (event.key === 'Enter' && !list.hidden && active >= 0) {
                event.preventDefault(); choose(visible()[active]);
            }
        });
        list.addEventListener('pointerdown', event => {
            const option = event.target.closest('[role="option"]');
            if (!option) return;
            event.preventDefault(); choose(option);
        });
        input.addEventListener('blur', () => setTimeout(close, 120));
        document.addEventListener('pointerdown', event => { if (!picker.contains(event.target)) close(); });
    }
    const region = document.getElementById('checkout-region');
    const status = document.getElementById('checkout-shipping-status');
    const retry = document.getElementById('checkout-shipping-retry');
    const delivery = document.getElementById('checkout-delivery');
    const button = form.querySelector('.checkout-submit');
    const blockedByCart = button.disabled;
    let resolved = !status;
    let sequence = 0;
    let timer;
    let controller;

    const format = value => new Intl.NumberFormat("vi-VN").format(value) + " ₫";
    const render = (amount, message = '', kind = 'neutral', locality = '') => {
        resolved = amount !== null;
        fee.textContent = resolved ? format(amount) : 'Chưa xác định';
        total.textContent = resolved ? format(Number(total.dataset.subtotal) + amount) : 'Chưa xác định';
        if (status) {
            status.textContent = message;
            status.parentElement.dataset.state = kind;
            status.parentElement.hidden = resolved;
        }
        if (delivery) {
            delivery.hidden = !resolved;
            document.getElementById('checkout-shipping-fee-row').hidden = resolved;
            if (resolved) {
                document.getElementById('checkout-delivery-locality').textContent = `TP. Hồ Chí Minh · ${locality}`;
                document.getElementById('checkout-delivery-fee').textContent = format(amount);
            }
        }
        if (retry) retry.hidden = kind !== 'error';
        button.disabled = blockedByCart || !resolved;
    };
    if (region) {
        const refresh = () => {
            const amount = Number(region.selectedOptions[0]?.dataset.fee);
            render(Number.isSafeInteger(amount) ? amount : null);
        };
        region.addEventListener('change', refresh);
        refresh();
    }
    if (status) {
        const fields = ['ProvinceOrCity', 'AddressLine'].map(name => form.elements[name]);
        const estimate = async () => {
            const current = ++sequence;
            controller?.abort();
            controller = new AbortController();
            const [province, address] = fields.map(field => field.value.trim());
            if (!province || !address) { render(null, 'Nhập địa chỉ để xem phí giao hàng dự kiến.'); return; }
            if (!form.elements.ProvinceOrCity.checkValidity()) { render(null, 'Chọn tỉnh/thành phố trong danh sách.'); return; }
            render(null, 'Đang xác định phí giao hàng…');
            const body = new FormData();
            body.set('__RequestVerificationToken', form.elements.__RequestVerificationToken.value);
            body.set('province', province); body.set('address', address);
            try {
                const response = await fetch('/Customer/Checkout/EstimateShipping', {
                    method: 'POST', body, credentials: 'same-origin', signal: controller.signal
                });
                if (!response.ok) throw new Error();
                const result = await response.json();
                if (current !== sequence) return;
                if (result.status === 'resolved') {
                    form.elements.ShippingRegionCode.value = result.code;
                    render(result.fee, '', 'resolved', result.locality || result.name);
                } else render(null, result.status === 'outside'
                    ? 'Khu vực này chưa được hỗ trợ tính phí tự động.'
                    : result.status === 'missing-district' ? 'Vui lòng bổ sung quận/huyện trong địa chỉ.'
                    : result.status === 'insufficient-address' ? 'Vui lòng bổ sung tên đường để ước tính phí.'
                    : result.status === 'ambiguous' ? 'Địa chỉ có nhiều khu vực khác nhau. Vui lòng kiểm tra lại.'
                    : 'Chưa xác định được khu vực giao hàng. Vui lòng kiểm tra địa chỉ.');
            } catch (error) {
                if (error.name !== 'AbortError' && current === sequence)
                    render(null, 'Chưa thể tính phí giao hàng. Vui lòng thử lại.', 'error');
            }
        };
        for (const field of fields) field.addEventListener('input', () => {
            ++sequence;
            controller?.abort();
            form.elements.ShippingRegionCode.value = '';
            render(null, fields.every(value => value.value.trim()) ? 'Đang chờ địa chỉ hoàn chỉnh…' : 'Nhập địa chỉ để xem phí giao hàng dự kiến.');
            clearTimeout(timer);
            timer = setTimeout(estimate, 650);
        });
        retry?.addEventListener('click', estimate);
        estimate();
    }
    form.addEventListener("submit", event => {
        if (!form.checkValidity()) { event.preventDefault(); form.querySelector(':invalid')?.focus(); return; }
        if (button.disabled || !resolved) { event.preventDefault(); return; }
        button.disabled = true;
        button.textContent = "Đang gửi yêu cầu…";
    });
    window.addEventListener('pageshow', () => {
        if (button.textContent.includes('Đang gửi')) {
            button.textContent = 'Gửi yêu cầu đặt in';
            button.disabled = blockedByCart || !resolved;
        }
    });
    if (document.querySelector('.checkout-alert[role="alert"]'))
        form.querySelector('[aria-invalid="true"], :invalid')?.focus();
})();
