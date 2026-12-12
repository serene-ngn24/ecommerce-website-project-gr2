// GHN shipping at checkout: choose province and ward from GHN master data, then show the fee the server gets from GHN.
// The server prices the parcel again when the request is sent; the amount shown here is never trusted.
(() => {
    const box = document.querySelector("[data-carrier]");
    const form = document.getElementById("checkout-form");
    if (!box || !form) return;
    const provinceSelect = box.querySelector("[data-carrier-province]");
    const wardSelect = box.querySelector("[data-carrier-ward]");
    const provinceName = box.querySelector("[data-carrier-province-name]");
    const wardName = box.querySelector("[data-carrier-ward-name]");
    const address = form.elements.AddressLine;
    const status = form.querySelector("[data-carrier-status]");
    const retry = form.querySelector("[data-carrier-retry]");
    const fee = document.getElementById("checkout-shipping-fee");
    const total = document.getElementById("checkout-total");
    const button = form.querySelector(".checkout-submit");
    const blockedByCart = button.disabled;
    const label = document.querySelector("#checkout-shipping-fee-row > span");
    const money = value => new Intl.NumberFormat("vi-VN").format(value) + " ₫";
    let resolved = false;
    let sequence = 0;
    let timer;
    let controller;

    if (label) label.textContent = "Phí giao hàng (Giao Hàng Nhanh)";

    function show(message, state, amount = null) {
        resolved = amount !== null;
        status.textContent = message;
        status.parentElement.dataset.state = state;
        retry.hidden = state !== "error";
        fee.textContent = resolved ? money(amount) : "Chưa xác định";
        total.textContent = resolved ? money(Number(total.dataset.subtotal) + amount) : "Chưa xác định";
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
        if (!provinceSelect.value || !wardSelect.value || !address.value.trim()) {
            show("Chọn tỉnh/thành, phường/xã và nhập địa chỉ để xem phí giao hàng.", "neutral");
            return;
        }
        controller = new AbortController();
        show("Đang lấy phí từ Giao Hàng Nhanh…", "neutral");
        const body = new FormData();
        body.set("__RequestVerificationToken", form.elements.__RequestVerificationToken.value);
        body.set("provinceId", provinceSelect.value);
        body.set("wardId", wardSelect.value);
        body.set("address", address.value.trim());
        try {
            const response = await fetch(box.dataset.estimateUrl, {
                method: "POST", body, credentials: "same-origin", signal: controller.signal
            });
            if (!response.ok) throw new Error();
            const result = await response.json();
            if (current !== sequence) return;
            if (result.status === "resolved") show("Giao Hàng Nhanh, giao đến " + result.locality + ".", "resolved", result.fee);
            else show(result.message || "Chưa lấy được phí giao hàng.", result.status === "error" ? "error" : "neutral");
        } catch (error) {
            if (error.name !== "AbortError" && current === sequence)
                show("Chưa lấy được phí từ Giao Hàng Nhanh. Vui lòng thử lại.", "error");
        }
    }

    function schedule() {
        ++sequence;
        controller?.abort();
        show(address.value.trim() ? "Đang chờ địa chỉ hoàn chỉnh…" : "Nhập số nhà và tên đường để xem phí giao hàng.", "neutral");
        clearTimeout(timer);
        timer = setTimeout(estimate, 650);
    }

    provinceSelect.addEventListener("change", async () => { show("Chọn phường / xã.", "neutral"); await loadWards(""); });
    wardSelect.addEventListener("change", () => {
        wardName.value = wardSelect.value ? wardSelect.selectedOptions[0].text : "";
        void estimate();
    });
    address.addEventListener("input", schedule);
    retry.addEventListener("click", async () => {
        if (!provinceSelect.options.length || provinceSelect.options.length === 1) await loadProvinces();
        void estimate();
    });
    // Runs before checkout.js on the same form so a request is not sent while the fee is unknown.
    form.addEventListener("submit", event => {
        if (resolved || !form.checkValidity()) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        status.focus?.();
    }, true);
    window.addEventListener("pageshow", () => { button.disabled = blockedByCart || !resolved; });

    show("Chọn tỉnh/thành, phường/xã và nhập địa chỉ để xem phí giao hàng.", "neutral");
    void loadProvinces().then(() => { if (wardSelect.value) void estimate(); });
})();
