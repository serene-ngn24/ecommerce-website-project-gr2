(() => {
    const clearSubmittedCart = () => {
        if (!window.Cart) return;
        for (const line of window.Cart.getCart()) window.Cart.setLineQuantity(line, 0);
    };
    if (document.readyState === "complete") clearSubmittedCart();
    else document.addEventListener("DOMContentLoaded", clearSubmittedCart, { once: true });
})();
