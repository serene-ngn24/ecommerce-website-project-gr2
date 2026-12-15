// GD7-03, GD7-04: tính lại thành tiền, cước, thuế nhập khẩu, tổng và thuế GTGT ngay khi nhân viên sửa giá. Server vẫn tính lại khi gửi.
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
        const freight = value(form.querySelector("[data-freight]"));
        const duty = value(form.querySelector("[data-duty]"));
        const total = goods + freight + duty + shipping;
        show("[data-sum-goods]", goods);
        show("[data-sum-freight]", freight);
        show("[data-sum-duty]", duty);
        show("[data-sum-total]", total);
        show("[data-sum-vat]", vat > 0 ? Math.round(total * vat / (100 + vat)) : 0);
    }

    // Ticking or unticking the C/O box puts in the matching suggested duty; staff can still type over it.
    const origin = form.querySelector("[data-origin]");
    const dutyInput = form.querySelector("[data-duty]");
    origin?.addEventListener("change", () => {
        if (!dutyInput) return;
        dutyInput.value = origin.checked ? dutyInput.dataset.dutyOrigin : dutyInput.dataset.dutyMfn;
        update();
    });
    form.addEventListener("input", update);
    update();
})();
