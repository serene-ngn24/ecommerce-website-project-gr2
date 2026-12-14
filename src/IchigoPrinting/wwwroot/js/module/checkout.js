// Checkout submit: one request at a time. The delivery fee is handled by checkout-carrier.js,
// which stops the submit (capture phase) while the fee is unknown.
(() => {
    const form = document.getElementById("checkout-form");
    if (!form) return;
    const button = form.querySelector(".checkout-submit");
    form.addEventListener("submit", event => {
        if (!form.checkValidity()) { event.preventDefault(); form.querySelector(":invalid")?.focus(); return; }
        if (button.disabled) { event.preventDefault(); return; }
        button.disabled = true;
        button.textContent = "Đang gửi yêu cầu…";
    });
    window.addEventListener("pageshow", () => {
        if (button.textContent.includes("Đang gửi")) button.textContent = "Gửi yêu cầu đặt in";
    });
    if (document.querySelector('.checkout-alert[role="alert"]'))
        form.querySelector('[aria-invalid="true"], :invalid')?.focus();
})();
