// Thông báo chung của website: toast ở góc trên và hộp xác nhận.
// IchigoNotify.show({ type: "success" | "info" | "warning" | "error", title, message })
// IchigoNotify.confirm({ title, message, confirmText, cancelText }) trả về Promise<boolean>.
// Khi trang tải xong, các thông báo do server render (TempData) cũng được hiện thành toast.
(() => {
    "use strict";
    if (window.IchigoNotify) return;

    const TITLES = { success: "Thành công", info: "Thông báo", warning: "Cần lưu ý", error: "Chưa thực hiện được" };
    const ICONS = { success: "✓", info: "i", warning: "!", error: "×" };
    const DURATION = { success: 5000, info: 6000, warning: 10000, error: 0 };
    const MAX_TOASTS = 3;

    const css = `
.ichigo-toasts{position:fixed;top:88px;right:20px;z-index:1000;display:grid;gap:10px;width:min(380px,calc(100vw - 24px));pointer-events:none}
.ichigo-toast{pointer-events:auto;display:grid;grid-template-columns:32px minmax(0,1fr) 28px;gap:10px;align-items:start;padding:14px 14px 14px 12px;border-radius:12px;background:#fff;border:1px solid #eadde0;border-left:5px solid var(--tone);box-shadow:0 12px 32px rgba(42,30,33,.18);font-size:14px;line-height:1.45;color:#2a1e21;animation:ichigo-toast-in .22s ease-out}
.ichigo-toast.is-leaving{animation:ichigo-toast-out .18s ease-in forwards}
.ichigo-toast__icon{display:grid;place-items:center;width:32px;height:32px;border-radius:50%;background:var(--tone);color:#fff;font-weight:800;font-size:16px;font-family:Georgia,serif}
.ichigo-toast__title{display:block;font-weight:700;margin-bottom:2px}
.ichigo-toast__message{margin:0}
.ichigo-toast__action{display:inline-block;margin-top:8px;padding:6px 12px;border-radius:8px;background:#991f37;color:#fff;font-weight:700;font-size:13px;text-decoration:none}
.ichigo-toast__action:hover,.ichigo-toast__action:focus-visible{background:#7a1829;color:#fff}
.ichigo-toast__close{border:0;background:none;color:#7a6a6e;font-size:20px;line-height:1;cursor:pointer;padding:2px;border-radius:6px}
.ichigo-toast__close:hover,.ichigo-toast__close:focus-visible{background:#f4ecee;color:#2a1e21}
.ichigo-toast--success{--tone:#2d7a52}.ichigo-toast--info{--tone:#3a5f8f}.ichigo-toast--warning{--tone:#c26a00}.ichigo-toast--error{--tone:#9d2433}
.ichigo-confirm{border:0;border-radius:16px;padding:0;width:min(460px,calc(100vw - 24px));box-shadow:0 24px 60px rgba(42,30,33,.3);color:#2a1e21}
.ichigo-confirm::backdrop{background:rgba(42,30,33,.45)}
.ichigo-confirm__body{display:grid;grid-template-columns:44px minmax(0,1fr);gap:14px;padding:22px 22px 8px}
.ichigo-confirm__icon{display:grid;place-items:center;width:44px;height:44px;border-radius:50%;background:#fff1de;color:#c26a00;font-weight:800;font-size:22px;font-family:Georgia,serif}
.ichigo-confirm h2{margin:2px 0 6px;font-size:1.1rem}
.ichigo-confirm p{margin:0 0 8px;font-size:.92rem;line-height:1.5;color:#4a3a3e}
.ichigo-confirm__actions{display:flex;justify-content:flex-end;gap:10px;flex-wrap:wrap;padding:12px 22px 20px}
.ichigo-confirm__actions button{min-height:40px;padding:8px 16px;border-radius:8px;font:inherit;font-weight:700;cursor:pointer}
.ichigo-confirm__cancel{border:1px solid #991f37;background:#fff;color:#991f37}
.ichigo-confirm__ok{border:1px solid #991f37;background:#991f37;color:#fff}
@keyframes ichigo-toast-in{from{opacity:0;transform:translateY(-8px)}to{opacity:1;transform:none}}
@keyframes ichigo-toast-out{to{opacity:0;transform:translateX(16px)}}
@media (max-width:640px){.ichigo-toasts{top:76px;right:12px;left:12px;width:auto}}
@media (prefers-reduced-motion:reduce){.ichigo-toast,.ichigo-toast.is-leaving{animation:none}}`;

    let region = null;

    function ensureRegion() {
        if (region && document.body.contains(region)) return region;
        if (!document.getElementById("ichigo-notify-style")) {
            const style = document.createElement("style");
            style.id = "ichigo-notify-style";
            style.textContent = css;
            document.head.append(style);
        }
        region = document.createElement("div");
        region.className = "ichigo-toasts";
        region.setAttribute("aria-live", "polite");
        region.setAttribute("aria-relevant", "additions");
        document.body.append(region);
        return region;
    }

    function close(toast) {
        if (!toast.isConnected || toast.classList.contains("is-leaving")) return;
        clearTimeout(toast._timer);
        toast.classList.add("is-leaving");
        setTimeout(() => toast.remove(), 180);
    }

    function show(options) {
        const opts = typeof options === "string" ? { message: options } : (options || {});
        const message = String(opts.message || "").trim();
        if (!message) return null;
        const type = TITLES[opts.type] ? opts.type : "info";
        const host = ensureRegion();
        // Cùng nội dung đang hiện thì chỉ làm mới, không xếp chồng.
        for (const existing of host.children) {
            if (existing.dataset.message === message) close(existing);
        }
        const toast = document.createElement("div");
        toast.className = `ichigo-toast ichigo-toast--${type}`;
        toast.dataset.message = message;
        toast.setAttribute("role", type === "error" || type === "warning" ? "alert" : "status");
        const icon = document.createElement("span");
        icon.className = "ichigo-toast__icon";
        icon.setAttribute("aria-hidden", "true");
        icon.textContent = ICONS[type];
        const body = document.createElement("div");
        const title = document.createElement("strong");
        title.className = "ichigo-toast__title";
        title.textContent = opts.title || TITLES[type];
        const text = document.createElement("p");
        text.className = "ichigo-toast__message";
        text.textContent = message;
        body.append(title, text);
        // Nút hành động tùy chọn trong toast, ví dụ { action: { label: "Xem giỏ hàng", href: "/Cart" } }.
        if (opts.action?.href && opts.action?.label) {
            const link = document.createElement("a");
            link.className = "ichigo-toast__action";
            link.href = opts.action.href;
            link.textContent = opts.action.label;
            body.append(link);
        }
        const button = document.createElement("button");
        button.type = "button";
        button.className = "ichigo-toast__close";
        button.setAttribute("aria-label", "Đóng thông báo");
        button.textContent = "×";
        button.addEventListener("click", () => close(toast));
        toast.append(icon, body, button);
        host.prepend(toast);
        while (host.children.length > MAX_TOASTS) close(host.lastElementChild);

        const duration = opts.duration ?? DURATION[type];
        const start = () => { if (duration > 0) toast._timer = setTimeout(() => close(toast), duration); };
        toast.addEventListener("mouseenter", () => clearTimeout(toast._timer));
        toast.addEventListener("mouseleave", start);
        toast.addEventListener("focusin", () => clearTimeout(toast._timer));
        start();
        return { close: () => close(toast) };
    }

    function confirm(options) {
        const opts = options || {};
        ensureRegion();
        const dialog = document.createElement("dialog");
        dialog.className = "ichigo-confirm";
        dialog.setAttribute("aria-labelledby", "ichigo-confirm-title");
        const body = document.createElement("div");
        body.className = "ichigo-confirm__body";
        const icon = document.createElement("span");
        icon.className = "ichigo-confirm__icon";
        icon.setAttribute("aria-hidden", "true");
        icon.textContent = "!";
        const content = document.createElement("div");
        const heading = document.createElement("h2");
        heading.id = "ichigo-confirm-title";
        heading.textContent = opts.title || "Bạn chắc chứ?";
        content.append(heading);
        for (const line of [].concat(opts.message || [])) {
            const p = document.createElement("p");
            p.textContent = line;
            content.append(p);
        }
        body.append(icon, content);
        const actions = document.createElement("div");
        actions.className = "ichigo-confirm__actions";
        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.className = "ichigo-confirm__cancel";
        cancel.textContent = opts.cancelText || "Hủy";
        const ok = document.createElement("button");
        ok.type = "button";
        ok.className = "ichigo-confirm__ok";
        ok.textContent = opts.confirmText || "Đồng ý";
        actions.append(cancel, ok);
        dialog.append(body, actions);
        document.body.append(dialog);
        return new Promise(resolve => {
            const finish = value => { dialog.close(); dialog.remove(); resolve(value); };
            cancel.addEventListener("click", () => finish(false));
            ok.addEventListener("click", () => finish(true));
            dialog.addEventListener("cancel", event => { event.preventDefault(); finish(false); });
            dialog.showModal();
            (opts.focus === "confirm" ? ok : cancel).focus();
        });
    }

    // Thông báo server render sẵn (TempData): hiện thành toast và ẩn bản trong trang.
    function adoptServerMessages() {
        const selectors = ".cart-notice, .orders-alert, p.ui-alert, .admin-notice, main > .admin-error[role=alert]";
        document.querySelectorAll(selectors).forEach(node => {
            const message = node.textContent.trim();
            if (!message || node.hidden || node.closest("dialog, form")) return;
            const error = /error|danger/.test(node.className) || node.getAttribute("role") === "alert";
            show({ type: error ? "error" : "success", message });
            node.hidden = true;
        });
    }

    // GD7-03: thay hộp confirm() của trình duyệt. Form hoặc nút gửi có data-confirm sẽ hỏi bằng hộp của website.
    // data-confirm-title, data-confirm-ok là tiêu đề và chữ trên nút đồng ý (không bắt buộc).
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;
        const submitter = event.submitter;
        const source = submitter?.dataset.confirm ? submitter : form;
        const message = source.dataset.confirm;
        if (!message || form.dataset.confirmed === "1") return;
        event.preventDefault();
        event.stopImmediatePropagation();
        confirm({
            title: source.dataset.confirmTitle || "Xác nhận thao tác",
            message,
            confirmText: source.dataset.confirmOk || "Đồng ý",
            cancelText: "Quay lại",
            focus: "confirm"
        }).then(ok => {
            if (!ok) return;
            form.dataset.confirmed = "1";
            if (typeof form.requestSubmit === "function") form.requestSubmit(submitter && form.contains(submitter) ? submitter : undefined);
            else form.submit();
            setTimeout(() => { delete form.dataset.confirmed; }, 0);
        });
    }, true);

    // Thông báo kiểm tra ô nhập của trình duyệt bằng tiếng Việt, thay câu mặc định theo ngôn ngữ máy.
    document.addEventListener("invalid", event => {
        const field = event.target;
        if (!(field instanceof HTMLInputElement || field instanceof HTMLSelectElement || field instanceof HTMLTextAreaElement)) return;
        const v = field.validity;
        field.setCustomValidity("");
        if (v.valid) return;
        const text = v.valueMissing ? (field.type === "checkbox" ? "Đánh dấu ô này để tiếp tục." : field.tagName === "SELECT" ? "Vui lòng chọn một mục." : field.type === "file" ? "Vui lòng chọn file." : "Vui lòng nhập thông tin này.")
            : v.typeMismatch ? (field.type === "email" ? "Email chưa đúng định dạng." : "Giá trị chưa đúng định dạng.")
            : v.patternMismatch ? (field.title || "Giá trị chưa đúng định dạng yêu cầu.")
            : v.rangeUnderflow ? `Giá trị phải từ ${Number(field.min).toLocaleString("vi-VN")} trở lên.`
            : v.rangeOverflow ? `Giá trị không được lớn hơn ${Number(field.max).toLocaleString("vi-VN")}.`
            : v.stepMismatch ? "Giá trị chưa hợp lệ." : v.tooLong ? `Tối đa ${field.maxLength} ký tự.` : v.tooShort ? `Tối thiểu ${field.minLength} ký tự.`
            : v.badInput ? "Vui lòng nhập số hợp lệ." : "";
        if (text) field.setCustomValidity(text);
    }, true);
    ["input", "change"].forEach(type => document.addEventListener(type, event => {
        if (typeof event.target?.setCustomValidity === "function") event.target.setCustomValidity("");
    }, true));

    window.IchigoNotify = { show, confirm };
    document.documentElement.classList.add("ichigo-notify-ready");
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", adoptServerMessages);
    else adoptServerMessages();
})();
