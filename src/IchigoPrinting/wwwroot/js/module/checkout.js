(() => {
    const root = document.querySelector("[data-checkout]");
    if (!root || !window.Cart) return;

    const form = root.querySelector("[data-checkout-form]");
    const designList = root.querySelector("[data-checkout-designs]");
    const review = root.querySelector("[data-checkout-review]");
    const steps = [...root.querySelectorAll("[data-checkout-step]")];
    const progress = [...root.querySelectorAll("[data-progress-step]")];
    const money = value => new Intl.NumberFormat("vi-VN").format(value) + " ₫";
    let currentStep = 1;
    let lines = [];

    const element = (tag, className, value) => {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (value !== undefined) node.textContent = value;
        return node;
    };

    function showStep(number) {
        currentStep = number;
        steps.forEach(section => { section.hidden = Number(section.dataset.checkoutStep) !== number; });
        progress.forEach(item => {
            const step = Number(item.dataset.progressStep);
            item.classList.toggle("is-current", step === number);
            item.classList.toggle("is-complete", step < number);
            if (step === number) item.setAttribute("aria-current", "step");
            else item.removeAttribute("aria-current");
        });
        root.querySelector(".checkout-card")?.scrollIntoView({ behavior: "smooth", block: "start" });
    }

    function validateStep(number) {
        const section = steps.find(item => Number(item.dataset.checkoutStep) === number);
        if (!section) return false;
        for (const input of section.querySelectorAll("input, textarea, select")) {
            if (!input.checkValidity()) {
                input.reportValidity();
                return false;
            }
        }
        if (number === 2) {
            const fileInputs = [...section.querySelectorAll("input[type=file]")];
            const totalBytes = fileInputs.reduce((sum, input) => sum + (input.files?.[0]?.size ?? 0), 0);
            if (totalBytes > 120 * 1024 * 1024) {
                const input = fileInputs.find(item => item.files?.[0]);
                input?.setCustomValidity("Tổng dung lượng file trong một yêu cầu không được vượt quá 120 MB.");
                input?.reportValidity();
                return false;
            }
            fileInputs.forEach(input => input.setCustomValidity(""));
        }
        return true;
    }

    function addFileInput(container, index, side, required) {
        const field = element("div", "checkout-design-file");
        const title = element("span", "checkout-design-file__title", side === "FrontFile" ? "Thiết kế mặt trước" : "Thiết kế mặt sau");
        const input = document.createElement("input");
        input.type = "file";
        input.id = `design-file-${index}-${side.toLowerCase()}`;
        input.name = `Items[${index}].${side}`;
        input.accept = ".png,.jpg,.jpeg,.pdf,image/png,image/jpeg,application/pdf";
        input.required = required;
        if (required) input.setCustomValidity("Vui lòng chọn tệp thiết kế.");
        input.setAttribute("aria-label", `${title.textContent} · ${lines[index].name}`);
        const picker = element("label", "checkout-design-file__picker");
        picker.htmlFor = input.id;
        picker.append(element("span", "checkout-design-file__picker-icon", "↑"), element("span", "", "Chọn tệp"));
        const fileName = element("span", "checkout-design-file__name", required ? "Bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB" : "Không bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB");
        const remove = element("button", "checkout-design-file__remove", "Bỏ tệp");
        remove.type = "button";
        remove.disabled = true;
        input.addEventListener("change", () => {
            const file = input.files?.[0];
            input.setCustomValidity("");
            if (!file) {
                fileName.textContent = required ? "Bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB" : "Không bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB";
                remove.disabled = true;
                if (required) input.setCustomValidity("Vui lòng chọn tệp thiết kế.");
                return;
            }
            remove.disabled = false;
            const extension = file.name.split(".").pop()?.toLowerCase();
            if (!["png", "jpg", "jpeg", "pdf"].includes(extension) || file.size > 20 * 1024 * 1024 || file.size === 0) {
                input.setCustomValidity("Chọn tệp PNG, JPG hoặc PDF có dung lượng không quá 20 MB.");
                fileName.textContent = "Tệp không hợp lệ. Vui lòng chọn lại.";
                return;
            }
            fileName.textContent = `${file.name} · ${(file.size / (1024 * 1024)).toFixed(2)} MB`;
        });
        remove.addEventListener("click", () => {
            input.value = "";
            input.setCustomValidity(required ? "Vui lòng chọn tệp thiết kế." : "");
            remove.disabled = true;
            fileName.textContent = required ? "Bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB" : "Không bắt buộc · PNG, JPG hoặc PDF · tối đa 20 MB";
        });
        field.append(title, input, picker, fileName, remove);
        container.append(field);
    }

    async function loadCart() {
        const entries = await window.Cart.load();
        if (!entries.length) throw new Error("Giỏ hàng đang trống. Hãy quay lại chọn sản phẩm.");
        const query = new URLSearchParams();
        for (const entry of entries) query.append(entry.productOptionId != null ? "optionIds" : "legacyIds", entry.productOptionId ?? entry.productId);
        const response = await fetch(root.dataset.catalogUrl + "?" + query.toString(), { cache: "no-store" });
        if (!response.ok) throw new Error("Chưa tải được thông tin sản phẩm. Vui lòng tải lại trang.");
        const catalog = await response.json();
        const legacy = entries.some(entry => entry.productOptionId == null);
        if (legacy) throw new Error("Có sản phẩm chưa chọn quy cách. Hãy quay lại giỏ và chọn quy cách in trước khi gửi yêu cầu.");

        lines = entries.map(entry => {
            const option = catalog.options.find(item => item.productOptionId === Number(entry.productOptionId));
            if (!option) throw new Error("Một quy cách trong giỏ không còn bán. Hãy cập nhật giỏ hàng.");
            return { entry, option, name: option.name, quantity: Number(entry.quantity) };
        });

        designList.replaceChildren();
        lines.forEach((line, index) => {
            const card = element("article", "checkout-design-card");
            const heading = element("div", "checkout-design-card__heading");
            heading.append(element("h3", "", line.name), element("p", "", `${line.option.size} · ${line.option.material} · ${line.option.printSides} mặt · SL ${line.quantity}`));
            const fields = element("div", "checkout-design-card__files");
            addFileInput(fields, index, "FrontFile", true);
            if (line.option.printSides === 2) addFileInput(fields, index, "BackFile", true);
            const hiddenId = document.createElement("input");
            hiddenId.type = "hidden";
            hiddenId.name = `Items[${index}].CartItemId`;
            hiddenId.value = line.entry.id;
            const hiddenToken = document.createElement("input");
            hiddenToken.type = "hidden";
            hiddenToken.name = `Items[${index}].ConcurrencyToken`;
            hiddenToken.value = line.entry.concurrencyToken;
            const hiddenOption = document.createElement("input");
            hiddenOption.type = "hidden";
            hiddenOption.name = `Items[${index}].ProductOptionId`;
            hiddenOption.value = line.option.productOptionId;
            const hiddenQuantity = document.createElement("input");
            hiddenQuantity.type = "hidden";
            hiddenQuantity.name = `Items[${index}].Quantity`;
            hiddenQuantity.value = line.quantity;
            card.append(heading, fields, hiddenId, hiddenToken, hiddenOption, hiddenQuantity);
            designList.append(card);
        });
        root.dataset.cartReady = "true";
    }

    function addReviewSection(title, contents) {
        const section = element("section", "checkout-review__section");
        section.append(element("h3", "", title), contents);
        review.append(section);
    }

    function renderReview() {
        review.replaceChildren();
        const contact = element("dl", "checkout-review__details");
        [["Người đặt", "ContactName"], ["Điện thoại", "ContactPhone"], ["Email", "ContactEmail"]].forEach(([label, name]) => {
            contact.append(element("dt", "", label), element("dd", "", form.elements[name].value));
        });
        addReviewSection("Thông tin người đặt", contact);

        const productList = element("div", "checkout-review__products");
        let total = 0;
        lines.forEach((line, index) => {
            const itemTotal = Number(line.option.currentPrice) * line.quantity;
            total += itemTotal;
            const files = [...form.querySelectorAll(`[name='Items[${index}].FrontFile'], [name='Items[${index}].BackFile']`)]
                .filter(input => input.files?.[0])
                .map(input => input.files[0].name)
                .join(" · ");
            const item = element("article", "checkout-review__product");
            const info = element("div", "");
            info.append(element("strong", "", line.name), element("span", "", `${line.option.size} · ${line.option.material} · ${line.option.printSides} mặt · SL ${line.quantity}`), element("small", "", `Tệp thiết kế: ${files}`));
            item.append(info, element("strong", "checkout-review__price", money(itemTotal)));
            productList.append(item);
        });
        const totalRow = element("div", "checkout-review__total");
        totalRow.append(element("span", "", "Tổng tham khảo"), element("strong", "", money(total)));
        productList.append(totalRow, element("p", "checkout-review__shipping", "Phí giao hàng sẽ được xác định trong báo giá."));
        addReviewSection("Sản phẩm và thiết kế", productList);

        const shipping = element("dl", "checkout-review__details");
        [["Người nhận", "RecipientName"], ["Điện thoại", "RecipientPhone"], ["Tỉnh / thành", "ProvinceOrCity"], ["Phường / xã", "Ward"], ["Địa chỉ", "AddressLine"]].forEach(([label, name]) => {
            shipping.append(element("dt", "", label), element("dd", "", form.elements[name].value));
        });
        addReviewSection("Thông tin giao hàng", shipping);
        const note = form.elements.CustomerNote.value.trim();
        if (note) addReviewSection("Ghi chú", element("p", "checkout-review__note", note));
    }

    root.querySelectorAll("[data-next]").forEach(button => button.addEventListener("click", () => {
        if (!validateStep(currentStep)) return;
        if (currentStep === 2 && root.dataset.cartReady !== "true") return;
        if (currentStep === 3) renderReview();
        showStep(currentStep + 1);
    }));
    root.querySelectorAll("[data-previous]").forEach(button => button.addEventListener("click", () => showStep(currentStep - 1)));
    form.addEventListener("submit", event => {
        for (let number = 1; number <= 3; number++) {
            if (!validateStep(number)) {
                event.preventDefault();
                showStep(number);
                validateStep(number);
                return;
            }
        }
        if (root.dataset.cartReady !== "true") {
            event.preventDefault();
            showStep(2);
            return;
        }
        const submit = form.querySelector("[data-submit]");
        if (submit) {
            submit.disabled = true;
            submit.textContent = "Đang gửi yêu cầu...";
        }
    });

    loadCart().catch(error => {
        const alert = element("p", "checkout-alert", error.message);
        designList.replaceChildren(alert);
        root.dataset.cartReady = "false";
    });
    showStep(1);
})();
