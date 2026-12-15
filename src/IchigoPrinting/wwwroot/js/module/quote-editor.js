// GD7-03: tính lại thành tiền, tổng và thuế GTGT ngay khi nhân viên sửa giá. Server vẫn tính lại khi gửi.
(() => {
    const form = document.querySelector("[data-quote-editor]");
    if (!form) return;
    const money = new Intl.NumberFormat("vi-VN");
    const vat = Number(form.dataset.vat) || 0;
    const shipping = Number(form.dataset.shipping) || 0;
    const value = input => Math.max(0, Math.floor(Number(input?.value) || 0));
    const show = (selector, amount) => { const el = form.querySelector(selector); if (el) el.textContent = money.format(amount) + " ₫"; };

    function update() {
        let goods = 0;
        form.querySelectorAll("[data-line]").forEach(line => {
            const total = value(line.querySelector("[data-unit]")) * (Number(line.dataset.quantity) || 0);
            goods += total;
            const out = line.querySelector("[data-line-total]");
            if (out) out.textContent = money.format(total) + " ₫";
        });
        const importFee = value(form.querySelector("[data-import]"));
        const total = goods + importFee + shipping;
        show("[data-sum-goods]", goods);
        show("[data-sum-import]", importFee);
        show("[data-sum-total]", total);
        show("[data-sum-vat]", vat > 0 ? Math.round(total * vat / (100 + vat)) : 0);
    }

    form.addEventListener("input", update);
    update();
})();
