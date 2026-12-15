// GD7-03: bấm một mã ưu đãi đang có trên báo giá thì điền mã và áp dụng luôn.
(() => {
    document.querySelectorAll("[data-voucher-apply]").forEach(chip => chip.addEventListener("click", () => {
        const form = chip.closest(".voucher-box")?.querySelector(".voucher-form");
        const input = form?.querySelector("[data-voucher-input]");
        if (!form || !input) return;
        input.value = chip.dataset.voucherApply;
        chip.setAttribute("aria-busy", "true");
        if (typeof form.requestSubmit === "function") form.requestSubmit(); else form.submit();
    }));
})();

// GD5-17: lets the customer check a voucher code at checkout before sending the print request.
// The server decides validity and the estimated discount; the official amount is set again on the quote.
(() => {
    const box = document.querySelector("[data-voucher-preview]");
    if (!box) return;
    const input = box.querySelector("input");
    const button = box.querySelector("[data-voucher-check]");
    const status = box.querySelector("[data-voucher-status]");
    const row = document.querySelector("[data-voucher-row]");
    const label = row?.querySelector("[data-voucher-label]");
    const amount = row?.querySelector("[data-voucher-amount]");
    const defaultText = status.textContent;
    const money = new Intl.NumberFormat("vi-VN");
    let checked = "";

    function show(text, state) {
        status.textContent = text;
        status.classList.toggle("is-valid", state === "valid");
        status.classList.toggle("is-invalid", state === "invalid");
        input.setAttribute("aria-invalid", state === "invalid" ? "true" : "false");
    }

    function clearSummary() {
        if (row) row.hidden = true;
    }

    async function check() {
        const code = input.value.trim();
        clearSummary();
        if (!code) {
            checked = "";
            show(defaultText, "");
            return;
        }
        button.disabled = true;
        show("Đang kiểm tra mã…", "");
        try {
            const response = await fetch(box.dataset.voucherPreview + "?code=" + encodeURIComponent(code), {
                credentials: "same-origin", cache: "no-store", headers: { Accept: "application/json" },
                signal: AbortSignal.timeout(10000)
            });
            const data = response.ok ? await response.json() : null;
            if (!data) throw new Error();
            checked = code;
            if (data.ok) {
                show(data.message, "valid");
                if (row) {
                    label.textContent = "Giảm dự kiến (mã " + data.code + ")";
                    amount.textContent = "−" + money.format(data.discount) + " ₫";
                    row.hidden = false;
                }
            } else {
                show(data.message, "invalid");
            }
        } catch {
            show("Chưa kiểm tra được mã. Mã vẫn sẽ được kiểm tra khi bạn gửi yêu cầu.", "");
        } finally {
            button.disabled = false;
        }
    }

    button.addEventListener("click", () => void check());
    input.addEventListener("keydown", event => {
        if (event.key === "Enter") { event.preventDefault(); void check(); }
    });
    input.addEventListener("input", () => {
        if (input.value.trim() !== checked) { clearSummary(); show(defaultText, ""); }
    });
    // GD7-02: bấm một mã đang có thì điền mã và kiểm tra ngay.
    const chips = [...box.querySelectorAll("[data-voucher-pick]")];
    function markChip() {
        const code = input.value.trim().toUpperCase();
        chips.forEach(chip => chip.setAttribute("aria-pressed", chip.dataset.voucherPick === code ? "true" : "false"));
    }
    chips.forEach(chip => chip.addEventListener("click", () => {
        input.value = chip.dataset.voucherPick;
        markChip();
        void check();
    }));
    input.addEventListener("input", markChip);
    markChip();
    if (input.value.trim() && input.getAttribute("aria-invalid") !== "true") void check();
})();
