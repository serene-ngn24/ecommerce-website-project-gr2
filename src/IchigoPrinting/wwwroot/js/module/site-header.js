// Shared header: shadow once the page scrolls; links marked data-chat-open-link open the chat widget.
(() => {
    const header = document.querySelector(".site-header");
    if (header) {
        const update = () => header.classList.toggle("is-scrolled", window.scrollY > 8);
        update();
        window.addEventListener("scroll", update, { passive: true });
    }
    document.addEventListener("click", event => {
        const link = event.target.closest("[data-chat-open-link]");
        if (!link) return;
        const launcher = document.querySelector("[data-chat-open]");
        if (!launcher) return;
        event.preventDefault();
        if (launcher.getAttribute("aria-expanded") !== "true") launcher.click();
    });
})();
