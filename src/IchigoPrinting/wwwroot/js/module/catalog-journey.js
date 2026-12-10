(() => {
    const detail = document.querySelector("[data-product-detail]");
    if (!detail) return;
    const select = detail.querySelector("[data-product-option]");
    const button = detail.querySelector("[data-add-option]");
    const display = detail.querySelector("[data-detail-price]");
    const prices = new Map(Array.from(detail.querySelectorAll("template[data-option-price]"),
        item => [item.dataset.optionPrice, item.content]));
    const update = () => {
        const id = select.value;
        display.replaceChildren((prices.get(id) ?? prices.get("")).cloneNode(true));
        button.disabled = !id || !prices.has(id);
        const url = new URL(location.href);
        if (!button.disabled) url.searchParams.set("productOptionId", id);
        else url.searchParams.delete("productOptionId");
        if (url.href !== location.href) history.replaceState(null, "", url);
    };
    select.addEventListener("change", update);
    update();
})();
