// "Liên hệ về đơn hàng" opens the existing live chat widget so the customer can mention the order code.
document.addEventListener("click", (event) => {
    const button = event.target.closest("[data-chat-order]");
    if (!button) return;
    const launcher = document.querySelector("[data-chat-open]");
    if (!launcher) return;
    if (launcher.getAttribute("aria-expanded") !== "true") launcher.click();
    const input = document.querySelector("[data-chat-input]");
    if (input && !input.value) {
        input.value = "Mình cần hỗ trợ về đơn " + button.dataset.chatOrder + ".";
        input.focus();
    }
});
