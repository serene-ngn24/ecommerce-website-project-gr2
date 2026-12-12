(function () {
    "use strict";

    const SELECTOR = ".checkout-design-file, .design-reupload__side";
    const MAX_BYTES = 20 * 1024 * 1024;
    const urls = new WeakMap();

    function clear(input, container) {
        const previous = urls.get(input);
        if (previous) URL.revokeObjectURL(previous);
        urls.delete(input);
        container.querySelector(":scope > .design-preview")?.remove();
    }

    function caption(text) {
        const node = document.createElement("p");
        node.className = "design-preview__caption";
        node.textContent = text;
        return node;
    }

    function render(input) {
        const container = input.closest(SELECTOR);
        if (!container) return;
        clear(input, container);
        const file = input.files && input.files[0];
        if (!file || file.size === 0 || file.size > MAX_BYTES) return;

        const figure = document.createElement("figure");
        figure.className = "design-preview";
        const frame = document.createElement("div");
        frame.className = "design-preview__frame";

        const isImage = file.type === "image/png" || file.type === "image/jpeg";
        const isPdf = file.type === "application/pdf" || /\.pdf$/i.test(file.name);
        if (!isImage && !isPdf) return;
        const url = URL.createObjectURL(file);
        urls.set(input, url);

        if (isImage) {
            const sheet = document.createElement("div");
            sheet.className = "design-preview__sheet";
            const image = document.createElement("img");
            image.alt = "Xem trước thiết kế " + file.name;
            const note = caption("Bản xem trước mô phỏng 2D. Màu in thực tế có thể khác.");
            image.addEventListener("load", function () {
                note.textContent = image.naturalWidth + " × " + image.naturalHeight + " px. Bản xem trước mô phỏng 2D, màu in thực tế có thể khác.";
            });
            image.addEventListener("error", function () {
                sheet.remove();
                frame.append(Object.assign(document.createElement("div"), { className: "design-preview__pdf", textContent: "Không đọc được ảnh này." }));
            });
            image.src = url;
            sheet.append(image);
            frame.append(sheet);
            figure.append(frame, note);
        } else {
            frame.append(Object.assign(document.createElement("div"), { className: "design-preview__pdf", textContent: "File PDF" }));
            figure.append(frame, caption("PDF không có bản xem trước. Nhân viên sẽ kiểm tra file sau khi bạn gửi."));
        }
        const open = document.createElement("a");
        open.className = "design-preview__open";
        open.href = url;
        open.target = "_blank";
        open.rel = "noopener";
        open.textContent = isPdf ? "Mở file PDF" : "Xem ảnh đầy đủ";
        figure.append(open);
        container.append(figure);
    }

    window.IchigoDesignPreview = {
        urlFor: function (input) { return urls.get(input) || null; }
    };

    document.addEventListener("change", function (event) {
        const input = event.target;
        if (!(input instanceof HTMLInputElement) || input.type !== "file") return;
        if (!input.closest(SELECTOR)) return;
        render(input);
    });

    // checkout.js clears the input with its "Bỏ tệp" button and does not fire change.
    document.addEventListener("click", function (event) {
        const button = event.target instanceof Element ? event.target.closest(".checkout-design-file__remove") : null;
        if (!button) return;
        const container = button.closest(SELECTOR);
        const input = container && container.querySelector("input[type=file]");
        if (input) window.setTimeout(function () { render(input); }, 0);
    });
})();
