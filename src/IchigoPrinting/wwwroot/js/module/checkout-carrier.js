// Delivery at checkout: GHN province and ward lists, the choice between home delivery and store pickup,
// and the fee the server prices (GHN, free shipping support, or the fallback estimate when GHN is down).
// The server prices the order again when the request is sent; the amounts shown here are never trusted.
(() => {
    const box = document.querySelector("[data-carrier]");
    const form = document.getElementById("checkout-form");
    if (!box || !form) return;
    const provinceSelect = box.querySelector("[data-carrier-province]");
    const wardSelect = box.querySelector("[data-carrier-ward]");
    const provinceName = box.querySelector("[data-carrier-province-name]");
    const wardName = box.querySelector("[data-carrier-ward-name]");
    const address = form.elements.AddressLine;
    const addressField = form.querySelector("[data-address-field]");
    const pickupOption = form.querySelector("[data-method-pickup]");
    const pickupInfo = form.querySelector("[data-pickup-info]");
    const status = form.querySelector("[data-carrier-status]");
    const retry = form.querySelector("[data-carrier-retry]");
    const fee = document.getElementById("checkout-shipping-fee");
    const total = document.getElementById("checkout-total");
    const supportRow = document.querySelector("[data-support-row]");
    const supportLabel = document.querySelector("[data-support-label]");
    const supportAmount = document.querySelector("[data-support-amount]");
    const freeHint = document.querySelector("[data-free-hint]");
    const button = form.querySelector(".checkout-submit");
    const blockedByCart = button.disabled;
    const money = value => new Intl.NumberFormat("vi-VN").format(value) + " ₫";
    const pickupText = pickupInfo.textContent;
    let resolved = false;
    let sequence = 0;
    let timer;
    let controller;

    const method = () => form.querySelector('input[name="DeliveryMethod"]:checked')?.value ?? "HomeDelivery";

    function setMethodUi() {
        const pickup = method() === "StorePickup";
        addressField.hidden = pickup;
        address.required = !pickup;
    }

    function show(message, state, result = null) {
        resolved = result !== null;
        status.textContent = message;
        status.parentElement.dataset.state = state;
        retry.hidden = state !== "error";
        fee.textContent = !resolved ? "Chưa xác định" : result.originalFee === 0 ? "Miễn phí" : money(result.originalFee);
        supportRow.hidden = !resolved || !result.support;
        if (resolved && result.support) {
            supportLabel.textContent = "Hỗ trợ phí giao hàng" + (result.program ? " (" + result.program + ")" : "");
            supportAmount.textContent = "−" + money(result.support);
        }
        freeHint.hidden = !resolved || !result.missingForFree;
        if (resolved && result.missingForFree)
            freeHint.textContent = "Mua thêm " + money(result.missingForFree) + " tiền hàng để được hỗ trợ phí giao hàng.";
        total.textContent = resolved ? money(Number(total.dataset.subtotal) + result.payable) : "Chưa xác định";
        button.disabled = blockedByCart || !resolved;
    }

    function fill(select, items, placeholder, selected) {
        const options = [new Option(placeholder, "")];
        for (const item of items) options.push(new Option(item.name, String(item.id), false, String(item.id) === String(selected)));
        select.replaceChildren(...options);
    }

    async function getJson(url) {
        const response = await fetch(url, { credentials: "same-origin", cache: "no-store", signal: AbortSignal.timeout(15000) });
        if (!response.ok) throw new Error();
        return response.json();
    }

    async function loadProvinces() {
        provinceSelect.disabled = true;
        try {
            const provinces = await getJson(box.dataset.provincesUrl);
            fill(provinceSelect, provinces, "Chọn tỉnh / thành phố", box.dataset.selectedProvince);
            provinceSelect.disabled = false;
            provinceName.value = provinceSelect.value ? provinceSelect.selectedOptions[0].text : "";
            if (provinceSelect.value) await loadWards(box.dataset.selectedWard);
        } catch {
            fill(provinceSelect, [], "Chưa tải được danh sách tỉnh/thành", "");
            show("Chưa kết nối được Giao Hàng Nhanh. Vui lòng thử lại.", "error");
        }
    }

    async function loadWards(selected) {
        provinceName.value = provinceSelect.value ? provinceSelect.selectedOptions[0].text : "";
        wardName.value = "";
        wardSelect.disabled = true;
        if (!provinceSelect.value) {
            fill(wardSelect, [], "Chọn tỉnh / thành phố trước", "");
            return;
        }
        fill(wardSelect, [], "Đang tải phường / xã…", "");
        try {
            const wards = await getJson(box.dataset.wardsUrl + "?provinceId=" + encodeURIComponent(provinceSelect.value));
            fill(wardSelect, wards, "Chọn phường / xã", selected);
            wardSelect.disabled = false;
            wardName.value = wardSelect.value ? wardSelect.selectedOptions[0].text : "";
        } catch {
            fill(wardSelect, [], "Chưa tải được phường / xã", "");
            show("Chưa kết nối được Giao Hàng Nhanh. Vui lòng thử lại.", "error");
        }
    }

    async function estimate() {
        const current = ++sequence;
        controller?.abort();
        if (!provinceSelect.value || !wardSelect.value) {
            pickupOption.hidden = method() !== "StorePickup";
            show("Chọn tỉnh/thành và phường/xã để xem cách nhận hàng và phí giao hàng.", "neutral");
            return;
        }
        controller = new AbortController();
        show(method() === "StorePickup" ? "Đang kiểm tra nhận tại cửa hàng…" : "Đang lấy phí từ Giao Hàng Nhanh…", "neutral");
        const body = new FormData();
        body.set("__RequestVerificationToken", form.elements.__RequestVerificationToken.value);
        body.set("provinceId", provinceSelect.value);
        body.set("wardId", wardSelect.value);
        body.set("address", address.value.trim());
        body.set("method", method());
        try {
            const response = await fetch(box.dataset.estimateUrl, {
                method: "POST", body, credentials: "same-origin", signal: controller.signal
            });
            if (!response.ok) throw new Error();
            const result = await response.json();
            if (current !== sequence) return;
            pickupOption.hidden = !result.pickupAvailable;
            if (!result.pickupAvailable && method() === "StorePickup") {
                // The new ward is outside the pickup area: fall back to home delivery and price it.
                form.querySelector('input[name="DeliveryMethod"][value="HomeDelivery"]').checked = true;
                setMethodUi();
                void estimate();
                return;
            }
            if (!result.ok) {
                show(result.error || "Chưa lấy được phí giao hàng.", address.value.trim() || method() === "StorePickup" ? "error" : "neutral");
                return;
            }
            if (result.method === "StorePickup") {
                pickupInfo.textContent = result.pickupAddress + ". Giờ nhận: " + result.pickupHours + ".";
                show("Nhận tại cửa hàng. Ichigo gửi mã nhận hàng qua email khi đơn sẵn sàng.", "resolved", result);
                return;
            }
            pickupInfo.textContent = pickupText;
            const note = result.estimate
                ? " Giao Hàng Nhanh chưa phản hồi nên đây là phí tạm tính; nhân viên xác nhận lại trong báo giá."
                : "";
            show("Giao đến: " + address.value.trim() + ", " + result.locality + "." + note, result.estimate ? "neutral" : "resolved", result);
        } catch (error) {
            if (error.name !== "AbortError" && current === sequence)
                show("Chưa lấy được phí giao hàng. Vui lòng thử lại.", "error");
        }
    }

    function schedule() {
        ++sequence;
        controller?.abort();
        show(address.value.trim() ? "Đang chờ địa chỉ hoàn chỉnh…" : "Nhập số nhà và tên đường để xem phí giao hàng.", "neutral");
        clearTimeout(timer);
        timer = setTimeout(estimate, 650);
    }

    provinceSelect.addEventListener("change", async () => { show("Chọn phường / xã.", "neutral"); await loadWards(""); void estimate(); });
    wardSelect.addEventListener("change", () => {
        wardName.value = wardSelect.value ? wardSelect.selectedOptions[0].text : "";
        void estimate();
    });
    address.addEventListener("input", schedule);
    for (const radio of form.querySelectorAll('input[name="DeliveryMethod"]'))
        radio.addEventListener("change", () => { setMethodUi(); void estimate(); });
    retry.addEventListener("click", async () => {
        if (provinceSelect.options.length <= 1) await loadProvinces();
        void estimate();
    });
    // Capture phase, so checkout.js never sends a request while the fee is unknown.
    form.addEventListener("submit", event => {
        if (resolved || !form.checkValidity()) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        status.focus?.();
    }, true);
    window.addEventListener("pageshow", () => { button.disabled = blockedByCart || !resolved; });

    setMethodUi();
    show("Chọn tỉnh/thành và phường/xã để xem cách nhận hàng và phí giao hàng.", "neutral");
    void loadProvinces().then(() => { if (wardSelect.value) void estimate(); });
})();
