// BR08: change delivery details of an order (customer before the quote is accepted, staff until the parcel leaves).
// Province and ward come from GHN; the new fee is shown before saving and priced again by the server on save.
(() => {
    for (const form of document.querySelectorAll("[data-order-shipping]")) setUp(form);

    function setUp(form) {
        const provinceSelect = form.querySelector("[data-carrier-province]");
        const wardSelect = form.querySelector("[data-carrier-ward]");
        const address = form.querySelector("[data-address-field] input");
        const addressField = form.querySelector("[data-address-field]");
        const pickupOption = form.querySelector("[data-method-pickup]");
        const radios = [...form.querySelectorAll('input[type="radio"]')];
        const status = form.querySelector("[data-shipping-status]");
        const save = form.querySelector("[data-shipping-save]");
        const token = form.querySelector("input[name='__RequestVerificationToken']")?.value ?? "";
        const feeLocked = form.dataset.feeLocked === "true";
        const money = value => new Intl.NumberFormat("vi-VN").format(value) + " ₫";
        let sequence = 0;
        let timer;
        let priced = false;
        let loaded = false;

        const method = () => radios.find(radio => radio.checked)?.value ?? "HomeDelivery";
        const setMethodUi = () => {
            const pickup = method() === "StorePickup";
            addressField.hidden = pickup;
            address.required = !pickup;
        };
        const show = (text, ok = false) => {
            status.textContent = text;
            priced = ok;
            save.disabled = !ok;
        };
        const fill = (select, items, placeholder, selected = "") => select.replaceChildren(new Option(placeholder, ""),
            ...items.map(item => new Option(item.name, String(item.id), false, String(item.id) === String(selected))));
        const getJson = async url => {
            const response = await fetch(url, { credentials: "same-origin", cache: "no-store", signal: AbortSignal.timeout(15000) });
            if (!response.ok) throw new Error();
            return response.json();
        };

        async function loadWards(selected = "") {
            wardSelect.disabled = true;
            if (!provinceSelect.value) { fill(wardSelect, [], "Chọn tỉnh / thành phố trước"); return; }
            fill(wardSelect, [], "Đang tải phường / xã…");
            try {
                fill(wardSelect, await getJson(form.dataset.wardsUrl + "?provinceId=" + encodeURIComponent(provinceSelect.value)),
                    "Chọn phường / xã", selected);
                wardSelect.disabled = false;
            } catch { fill(wardSelect, [], "Chưa tải được phường / xã"); }
        }

        async function estimate() {
            const current = ++sequence;
            if (!provinceSelect.value || !wardSelect.value) { show("Chọn tỉnh/thành và phường/xã."); return; }
            if (method() === "HomeDelivery" && !address.value.trim()) {
                show("Nhập số nhà và tên đường để xem phí mới.");
            } else {
                show(method() === "StorePickup" ? "Đang kiểm tra nhận tại cửa hàng…" : "Đang lấy phí từ Giao Hàng Nhanh…");
            }
            const body = new FormData();
            body.set("__RequestVerificationToken", token);
            body.set("provinceId", provinceSelect.value);
            body.set("wardId", wardSelect.value);
            body.set("address", address.value.trim());
            body.set("method", method());
            try {
                const response = await fetch(form.dataset.estimateUrl, { method: "POST", body, credentials: "same-origin" });
                if (!response.ok) throw new Error();
                const result = await response.json();
                if (current !== sequence) return;
                pickupOption.hidden = !result.pickupAvailable;
                if (!result.pickupAvailable && method() === "StorePickup") {
                    radios.find(radio => radio.value === "HomeDelivery").checked = true;
                    setMethodUi();
                    void estimate();
                    return;
                }
                if (!result.ok) {
                    if (method() === "StorePickup" || address.value.trim()) show(result.error || "Chưa lấy được phí giao hàng.");
                    return;
                }
                let text = result.method === "StorePickup"
                    ? "Nhận tại cửa hàng, miễn phí."
                    : `Giao đến: ${address.value.trim()}, ${result.locality}. Phí theo địa chỉ mới: ${money(result.payable)}` +
                      (result.support ? ` (đã trừ hỗ trợ ${money(result.support)})` : "") + ".";
                if (result.estimate) text += " Giao Hàng Nhanh chưa phản hồi nên đây là phí tạm tính.";
                if (feeLocked) text += " Phí đã chốt trong báo giá không đổi.";
                show(text, true);
            } catch {
                if (current === sequence) show("Chưa lấy được phí giao hàng. Vui lòng thử lại.");
            }
        }

        provinceSelect.addEventListener("change", async () => { await loadWards(); void estimate(); });
        wardSelect.addEventListener("change", () => void estimate());
        address.addEventListener("input", () => { clearTimeout(timer); show("Đang chờ địa chỉ hoàn chỉnh…"); timer = setTimeout(estimate, 650); });
        for (const radio of radios) radio.addEventListener("change", () => { setMethodUi(); void estimate(); });
        form.addEventListener("submit", event => {
            if (!priced) { event.preventDefault(); return; }
            save.disabled = true;
            save.textContent = "Đang lưu…";
        });

        async function load() {
            if (loaded) return;
            loaded = true;
            try {
                fill(provinceSelect, await getJson(form.dataset.provincesUrl), "Chọn tỉnh / thành phố", form.dataset.selectedProvince);
                if (provinceSelect.value) await loadWards(form.dataset.selectedWard);
            } catch { fill(provinceSelect, [], "Chưa tải được danh sách tỉnh/thành"); }
            void estimate();
        }

        setMethodUi();
        show("Chọn tỉnh/thành, phường/xã và cách nhận hàng để xem phí.");
        const details = form.closest("details");
        if (!details || details.open) void load();
        else details.addEventListener("toggle", () => { if (details.open) void load(); });
    }
})();
