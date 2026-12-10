(() => {
    const detail = document.querySelector("[data-product-detail]");
    const cart = document.querySelector("[data-catalog-cart]");
    const money = value => value.toLocaleString("vi-VN") + " ₫";

    if (detail) {
        const select = detail.querySelector("[data-product-option]");
        const quantity = detail.querySelector("[data-option-quantity]");
        const button = detail.querySelector("[data-add-option]");
        const status = detail.querySelector("[data-option-status]");
        const priceDisplay = detail.querySelector("[data-detail-price]");
        const prices = new Map(Array.from(detail.querySelectorAll("template[data-option-price]"),
            template => [template.dataset.optionPrice, template.content]));
        const legacyId = Number(detail.dataset.legacyId);
        const legacy = window.Cart.getCart().find(item => item.productOptionId == null && Number(item.productId) === legacyId);
        if (legacy) quantity.value = legacy.quantity;
        function selectOption() {
            const optionId = select.value;
            const price = prices.get(optionId) ?? prices.get("");
            priceDisplay.replaceChildren(price.cloneNode(true));
            button.disabled = !optionId || !prices.has(optionId);
            const url = new URL(location.href);
            if (!button.disabled) url.searchParams.set("productOptionId", optionId);
            else url.searchParams.delete("productOptionId");
            if (url.href !== location.href) history.replaceState(null, "", url);
        }
        select.addEventListener("change", selectOption);
        quantity.addEventListener("input", () => { status.textContent = ""; });
        button.addEventListener("click", () => {
            const optionId = select.value;
            if (!optionId || !prices.has(optionId)) return;
            const count = quantity.valueAsNumber;
            if (!quantity.checkValidity() || !Number.isInteger(count)) {
                status.textContent = "Nhập số lượng là số nguyên từ 1 đến 2.147.483.647.";
                quantity.focus();
                quantity.reportValidity();
                return;
            }
            if (window.Cart.addOption(Number(optionId), count, legacyId)) {
                location.assign(detail.dataset.optionCart);
            } else {
                status.textContent = "Chưa lưu được lựa chọn vào giỏ. Vui lòng thử lại.";
            }
        });
        selectOption();
    }

    if (!cart) return;
    const status = cart.querySelector("[data-cart-message]");
    const layout = cart.querySelector("[data-cart-layout]");
    const lines = cart.querySelector("[data-cart-lines]");
    const empty = cart.querySelector("[data-empty-cart]");
    cart.querySelector("[data-checkout-link]")?.addEventListener("click", event => {
        if (window.Cart.getCart().some(entry => entry.productOptionId == null)) {
            event.preventDefault();
            status.textContent = "Hãy chọn quy cách in cho từng sản phẩm trước khi gửi yêu cầu.";
        }
    });
    const text = (tag, value, className) => {
        const element = document.createElement(tag);
        element.textContent = value;
        if (className) element.className = className;
        return element;
    };
    let renderVersion = 0;
    async function render() {
        const version = ++renderVersion;
        const entries = window.Cart.getCart();
        empty.hidden = entries.length !== 0;
        if (!entries.length) { layout.hidden = true; return; }
        const query = new URLSearchParams();
        for (const entry of entries) query.append(entry.productOptionId != null ? "optionIds" : "legacyIds", entry.productOptionId ?? entry.productId);
        try {
            const response = await fetch(cart.dataset.catalogCart + "?" + query, { cache: "no-store" });
            if (!response.ok) throw new Error("Cart data unavailable");
            const catalog = await response.json();
            if (version !== renderVersion) return;
            lines.replaceChildren();
            let total = 0;
            let unpriced = false;
            for (const entry of entries) {
                const option = catalog.options.find(item => item.productOptionId === Number(entry.productOptionId));
                const legacy = catalog.legacyProducts.find(item => item.productId === Number(entry.productId));
                const product = option ?? legacy;
                const count = Number(entry.quantity);
                const label = option ? option.size + " · " + option.material + " · " + option.printSides + " mặt"
                    : legacy ? "Chưa chọn quy cách" : "Quy cách hiện không còn trong danh mục";
                unpriced ||= !option;
                if (option) total += option.currentPrice * count;
                const row = text("article", "", "cart-item journey-cart-line");
                if (option) row.dataset.productOptionId = option.productOptionId;
                const name = product?.name || "Sản phẩm không còn bán";
                if (product?.imagePath) {
                    const image = document.createElement("img");
                    image.className = "cart-item__image";
                    image.src = "/" + product.imagePath.replace(/^\/+/, "");
                    image.alt = name;
                    image.loading = "lazy";
                    row.append(image);
                }
                const info = text("div", "", "cart-item__info");
                const title = text("h2", name, "cart-item__name");
                if (product) {
                    const url = new URL(cart.dataset.detailsUrl, location.href);
                    url.pathname = url.pathname.replace(/product-slug$/, encodeURIComponent(product.slug));
                    if (option) url.searchParams.set("productOptionId", option.productOptionId);
                    else url.searchParams.set("legacy", "1");
                    const link = text("a", name);
                    link.href = url;
                    title.replaceChildren(link);
                    if (legacy) {
                        const choose = text("a", "Chọn quy cách");
                        choose.href = url;
                        info.append(title, text("p", label), choose);
                    }
                }
                if (!legacy) info.append(title, text("p", label));
                if (option) {
                    info.append(text("p", "Đơn giá tham khảo: " + money(option.currentPrice)));
                    info.append(text("p", "Thành tiền tham khảo: " + money(option.currentPrice * count), "cart-item__subtotal"));
                }
                const actions = text("div", "", "cart-item__actions");
                const change = (value, action) => {
                    if (window.Cart.setLineQuantity(entry, value)) {
                        status.textContent = action;
                        void render();
                    } else status.textContent = "Chưa cập nhật được giỏ hàng.";
                };
                const quantity = text("input", "");
                quantity.type = "number";
                quantity.min = "1";
                quantity.step = "1";
                quantity.value = count;
                quantity.setAttribute("aria-label", "Số lượng " + name + " · " + label);
                quantity.addEventListener("change", () => {
                    const next = Number(quantity.value);
                    if (quantity.checkValidity() && next > 0) change(next, "Đã cập nhật số lượng " + name + ".");
                });
                const remove = text("button", "Xóa", "cart-item__remove");
                remove.type = "button";
                remove.setAttribute("aria-label", "Xóa " + name + " khỏi giỏ hàng");
                remove.addEventListener("click", () => change(0, "Đã xóa " + name + " khỏi giỏ hàng."));
                actions.append(quantity, remove);
                row.append(info, actions);
                lines.append(row);
            }
            cart.querySelector("[data-cart-total]").textContent = money(total);
            cart.querySelector("[data-unpriced-cart]").hidden = !unpriced;
            layout.hidden = false;
        } catch {
            if (version === renderVersion) status.textContent = "Chưa tải được giá trong giỏ. Vui lòng tải lại trang.";
        }
    }
    window.addEventListener("pageshow", render);
    window.addEventListener("storage", render);
    void render();
})();
