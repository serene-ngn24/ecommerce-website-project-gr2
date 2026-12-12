// Ichigo Studio: tạo file in từ mẫu có sẵn ngay trên trình duyệt.
// File xuất ra được gắn vào ô tải thiết kế, sau đó đi qua đúng luồng kiểm tra file phía server như file khách tự tải.
(function () {
    "use strict";

    const SCRIPT = document.currentScript;
    const DATA_URL = SCRIPT && SCRIPT.src
        ? new URL("../../data/design-templates.json", SCRIPT.src).href
        : "/data/design-templates.json";
    const FONT_CSS = SCRIPT && SCRIPT.src
        ? new URL("../../fonts/studio/studio-fonts.css", SCRIPT.src).href
        : "/fonts/studio/studio-fonts.css";
    const FONT_SAMPLE = "AaĐđẤấỜờỮữ 0123 Yêu";
    const CONTAINERS = ".checkout-design-file[data-studio-slug], .design-reupload__side[data-studio-slug], .cart-design-file[data-studio-slug]";
    const MAX_UPLOAD_BYTES = Math.floor(19.5 * 1024 * 1024);
    const MAX_PHOTO_BYTES = 30 * 1024 * 1024;
    const MAX_PHOTO_PIXELS = 60000000;
    const PREVIEW_LONG_SIDE = 1100;
    const A_SERIES = { A3: [297, 420], A4: [210, 297], A5: [148, 210], A6: [105, 148], A7: [74, 105] };

    const SAMPLE_BASE = SCRIPT && SCRIPT.src
        ? new URL("../../images/studio/", SCRIPT.src).href
        : "/images/studio/";
    let dataPromise = null;
    let samplePromise = null;
    let samples = null;
    let fontPromise = null;
    const inputStates = new WeakMap();

    // ---------- Dữ liệu và font ----------

    function loadData() {
        if (!dataPromise) {
            dataPromise = fetch(DATA_URL, { cache: "no-cache" })
                .then(response => { if (!response.ok) throw new Error("templates"); return response.json(); })
                .catch(error => { dataPromise = null; throw error; });
        }
        return dataPromise;
    }

    function loadFonts(data) {
        if (fontPromise) return fontPromise;
        fontPromise = new Promise(resolve => {
            if (!document.querySelector("link[data-studio-fonts]")) {
                const link = document.createElement("link");
                link.rel = "stylesheet";
                link.href = FONT_CSS;
                link.dataset.studioFonts = "true";
                link.addEventListener("load", resolve, { once: true });
                link.addEventListener("error", resolve, { once: true });
                document.head.append(link);
            } else {
                resolve();
            }
            window.setTimeout(resolve, 5000);
        }).then(() => {
            if (!document.fonts || !document.fonts.load) return undefined;
            const requests = data.fonts.map(font => document.fonts.load(`${font.weight} 40px "${font.family}"`, FONT_SAMPLE));
            requests.push(document.fonts.load(`500 40px "Ichigo Be Vietnam Pro"`, FONT_SAMPLE), document.fonts.load(`700 40px "Ichigo Be Vietnam Pro"`, FONT_SAMPLE));
            return Promise.race([Promise.all(requests), new Promise(resolve => window.setTimeout(resolve, 5000))]);
        }).catch(() => undefined);
        return fontPromise;
    }

    // Ảnh mẫu (Unsplash, Pexels, Pixabay) đặt vào khung ảnh khi xem bộ sưu tập. Không dùng khi xuất file in của khách.
    function loadSamples(data) {
        if (samplePromise) return samplePromise;
        const groups = data.samples || {};
        const loadOne = item => new Promise(resolve => {
            const image = new Image();
            image.decoding = "async";
            image.onload = () => resolve({ image, fx: item.fx == null ? 0.5 : item.fx, fy: item.fy == null ? 0.5 : item.fy });
            image.onerror = () => resolve(null);
            image.src = SAMPLE_BASE + item.src;
        });
        samplePromise = Promise.all(Object.entries(groups).map(async ([kind, items]) =>
            [kind, (await Promise.all(items.map(loadOne))).filter(Boolean)]))
            .then(entries => { samples = Object.fromEntries(entries); return samples; })
            .catch(() => { samples = {}; return samples; });
        return samplePromise;
    }

    function drawSamplePhoto(ctx, box, seed) {
        const ratio = box.w / box.h;
        const kind = ratio > 1.2 ? "landscape" : ratio < 0.83 ? "portrait" : "square";
        const list = samples && (samples[kind] && samples[kind].length ? samples[kind] : samples.portrait);
        if (!list || !list.length) return false;
        const pick = list[seed % list.length];
        const image = pick.image;
        const scale = Math.max(box.w / image.naturalWidth, box.h / image.naturalHeight);
        const width = image.naturalWidth * scale;
        const height = image.naturalHeight * scale;
        const x = box.x + Math.min(0, Math.max(box.w - width, box.w / 2 - pick.fx * width));
        const y = box.y + Math.min(0, Math.max(box.h - height, box.h / 2 - pick.fy * height));
        ctx.drawImage(image, x, y, width, height);
        return true;
    }

    // ---------- Thông số in ----------

    function toNumber(value) { return Number(String(value).replace(",", ".")); }

    function parseSize(sizeText, product) {
        const text = String(sizeText || "").trim();
        let width = 0;
        let height = 0;
        const series = A_SERIES[text.toUpperCase()];
        const pair = text.match(/([\d.,]+)\s*[×xX*]\s*([\d.,]+)\s*(mm|cm)/i);
        const single = text.match(/([\d.,]+)\s*(mm|cm)/i);
        if (series) {
            [width, height] = series;
        } else if (pair) {
            const unit = pair[3].toLowerCase() === "cm" ? 10 : 1;
            width = toNumber(pair[1]) * unit;
            height = toNumber(pair[2]) * unit;
        } else if (single) {
            const unit = single[2].toLowerCase() === "cm" ? 10 : 1;
            height = toNumber(single[1]) * unit;
            width = height * (product.aspect || 1);
        }
        if (!(width > 0 && height > 0)) return null;
        const longSide = Math.max(width, height);
        const shortSide = Math.min(width, height);
        if (product.orientation === "landscape") return [longSide, shortSide];
        if (product.orientation === "portrait") return [shortSide, longSide];
        return [width, height];
    }

    function buildSpec(product, sizeText, rotated) {
        const size = parseSize(sizeText, product);
        if (!size) return null;
        let [width, height] = size;
        if (rotated && product.rotatable) [width, height] = [height, width];
        const bleed = product.bleedMm || 0;
        const dpi = product.dpi || 300;
        const pxPerMm = dpi / 25.4;
        return {
            W: width, H: height, bleed, safe: product.safeMm || 0, dpi, shape: product.shape || "rect",
            radius: product.radiusMm || 0, mockup: product.mockup || "card",
            pixelWidth: Math.round((width + bleed * 2) * pxPerMm),
            pixelHeight: Math.round((height + bleed * 2) * pxPerMm)
        };
    }

    function orientationOf(spec) {
        const ratio = spec.W / spec.H;
        if (ratio > 1.2) return "landscape";
        if (ratio < 0.83) return "portrait";
        return "square";
    }

    function layoutFor(template, spec) {
        const orientation = orientationOf(spec);
        return template.layouts[orientation] || null;
    }

    function templatesFor(data, product, spec, side) {
        const list = (product.templates || [])
            .map(id => ({ id, template: data.templates[id] }))
            .filter(entry => entry.template && layoutFor(entry.template, spec));
        if (side === "back") list.sort((a, b) => (b.template.preferSide === "back") - (a.template.preferSide === "back"));
        return list;
    }

    // ---------- Vẽ ----------

    function fontWeight(data, family, fallback) {
        const font = data.fonts.find(item => item.family === family);
        return font ? font.weight : (fallback || 700);
    }

    function colorOf(state, key) {
        if (!key) return "#000000";
        return key.startsWith("#") ? key : (state.colors[key] || "#000000");
    }

    function textOf(state, template, key) {
        const field = (template.fields.texts || []).find(item => item.key === key);
        let value = state.texts[key];
        if (value === undefined) value = field ? field.default : "";
        value = String(value || "").trim();
        return field && field.upper ? value.toLocaleUpperCase("vi-VN") : value;
    }

    function roundedRectPath(ctx, x, y, w, h, r) {
        const radius = Math.max(0, Math.min(r, w / 2, h / 2));
        ctx.moveTo(x + radius, y);
        ctx.lineTo(x + w - radius, y);
        ctx.arcTo(x + w, y, x + w, y + radius, radius);
        ctx.lineTo(x + w, y + h - radius);
        ctx.arcTo(x + w, y + h, x + w - radius, y + h, radius);
        ctx.lineTo(x + radius, y + h);
        ctx.arcTo(x, y + h, x, y + h - radius, radius);
        ctx.lineTo(x, y + radius);
        ctx.arcTo(x, y, x + radius, y, radius);
        ctx.closePath();
    }

    // Đường viền thành phẩm (đường cắt), lùi vào trong một khoảng inset.
    function trimPath(ctx, spec, inset) {
        const offset = inset || 0;
        ctx.beginPath();
        if (spec.shape === "circle") {
            ctx.arc(spec.W / 2, spec.H / 2, Math.max(0.1, Math.min(spec.W, spec.H) / 2 - offset), 0, Math.PI * 2);
        } else {
            const radius = spec.shape === "rounded" ? Math.max(0, spec.radius - offset) : 0;
            roundedRectPath(ctx, offset, offset, spec.W - offset * 2, spec.H - offset * 2, radius);
        }
    }

    function layerBox(layer, spec) {
        let x = layer.x * spec.W;
        let y = layer.y * spec.H;
        let right = (layer.x + layer.w) * spec.W;
        let bottom = (layer.y + layer.h) * spec.H;
        if (layer.bleed) {
            if (layer.x <= 0) x = -spec.bleed;
            if (layer.y <= 0) y = -spec.bleed;
            if (layer.x + layer.w >= 1) right = spec.W + spec.bleed;
            if (layer.y + layer.h >= 1) bottom = spec.H + spec.bleed;
        }
        return { x, y, w: right - x, h: bottom - y };
    }

    function shapePath(ctx, box, shape, radius) {
        ctx.beginPath();
        if (shape === "circle") {
            ctx.ellipse(box.x + box.w / 2, box.y + box.h / 2, box.w / 2, box.h / 2, 0, 0, Math.PI * 2);
        } else {
            roundedRectPath(ctx, box.x, box.y, box.w, box.h, shape === "rounded" ? radius : 0);
        }
    }

    function starPath(ctx, cx, cy, outer) {
        const inner = outer * 0.45;
        ctx.beginPath();
        for (let i = 0; i < 10; i++) {
            const radius = i % 2 === 0 ? outer : inner;
            const angle = -Math.PI / 2 + i * Math.PI / 5;
            const px = cx + Math.cos(angle) * radius;
            const py = cy + Math.sin(angle) * radius;
            if (i === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
        }
        ctx.closePath();
    }

    function heartPath(ctx, cx, cy, size) {
        const s = size / 2;
        ctx.beginPath();
        ctx.moveTo(cx, cy + s * 0.9);
        ctx.bezierCurveTo(cx - s * 1.6, cy - s * 0.2, cx - s * 0.6, cy - s * 1.3, cx, cy - s * 0.45);
        ctx.bezierCurveTo(cx + s * 0.6, cy - s * 1.3, cx + s * 1.6, cy - s * 0.2, cx, cy + s * 0.9);
        ctx.closePath();
    }

    function sparklePath(ctx, cx, cy, size) {
        const r = size / 2;
        const i = r * 0.16;
        ctx.beginPath();
        ctx.moveTo(cx, cy - r);
        ctx.quadraticCurveTo(cx + i, cy - i, cx + r, cy);
        ctx.quadraticCurveTo(cx + i, cy + i, cx, cy + r);
        ctx.quadraticCurveTo(cx - i, cy + i, cx - r, cy);
        ctx.quadraticCurveTo(cx - i, cy - i, cx, cy - r);
        ctx.closePath();
    }

    const HOLO = ["#ff9ad5", "#a0e7ff", "#c6ffdd", "#fbd786", "#f7a8ff", "#c3a0ff"];
    const CHROME = [[0, "#ffffff"], [0.32, "#c9d2de"], [0.5, "#6f7a89"], [0.53, "#eef2f7"], [0.78, "#aab4c2"], [1, "#ffffff"]];

    // Số ngẫu nhiên có hạt giống để bản xem trước và file in luôn giống nhau.
    function seeded(seed) {
        let a = seed >>> 0;
        return () => {
            a = (a + 0x6D2B79F5) | 0;
            let t = Math.imul(a ^ (a >>> 15), 1 | a);
            t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
            return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
        };
    }

    function hashText(text) {
        let hash = 2166136261;
        for (const char of String(text)) hash = Math.imul(hash ^ char.charCodeAt(0), 16777619);
        return hash >>> 0;
    }

    let grainCanvas = null;
    function grainTile() {
        if (grainCanvas) return grainCanvas;
        grainCanvas = document.createElement("canvas");
        grainCanvas.width = 128;
        grainCanvas.height = 128;
        const context = grainCanvas.getContext("2d");
        const image = context.createImageData(128, 128);
        const rand = seeded(20261211);
        for (let i = 0; i < image.data.length; i += 4) {
            const value = rand() > 0.5 ? 255 : 0;
            image.data[i] = value;
            image.data[i + 1] = value;
            image.data[i + 2] = value;
            image.data[i + 3] = Math.floor(rand() * 255);
        }
        context.putImageData(image, 0, 0);
        return grainCanvas;
    }

    // Ảnh minh họa tự vẽ cho khung ảnh ở bộ sưu tập mẫu (không dùng ảnh của ai).
    function drawSampleArt(ctx, box, seed) {
        const rand = seeded(seed);
        const palettes = [
            ["#1b0b33", "#5b1a7a", "#ff4fd8", "#39f3ff", "#ffd166"],
            ["#ffd6e0", "#ffafcc", "#ff8fab", "#fff1e6", "#cdb4db"],
            ["#a0c4ff", "#bdb2ff", "#ffc6ff", "#fdffb6", "#caffbf"]
        ];
        const palette = palettes[seed % palettes.length];
        const unit = Math.min(box.w, box.h);
        const background = ctx.createLinearGradient(box.x, box.y, box.x + box.w * 0.4, box.y + box.h);
        background.addColorStop(0, palette[0]);
        background.addColorStop(1, palette[1]);
        ctx.fillStyle = background;
        ctx.fillRect(box.x, box.y, box.w, box.h);
        if (seed % palettes.length === 0) {
            for (let i = 0; i < 4; i++) {
                const x = box.x + box.w * (0.15 + rand() * 0.7);
                ctx.fillStyle = `rgba(255,255,255,${0.05 + rand() * 0.07})`;
                ctx.beginPath();
                ctx.moveTo(x, box.y);
                ctx.lineTo(x - box.w * 0.25, box.y + box.h);
                ctx.lineTo(x + box.w * 0.25, box.y + box.h);
                ctx.closePath();
                ctx.fill();
            }
        }
        for (let i = 0; i < 28; i++) {
            const x = box.x + rand() * box.w;
            const y = box.y + rand() * box.h;
            const radius = unit * (0.04 + rand() * 0.16);
            const glow = ctx.createRadialGradient(x, y, 0, x, y, radius);
            const color = palette[2 + (i % 3)];
            glow.addColorStop(0, color + "cc");
            glow.addColorStop(0.6, color + "44");
            glow.addColorStop(1, color + "00");
            ctx.fillStyle = glow;
            ctx.beginPath();
            ctx.arc(x, y, radius, 0, Math.PI * 2);
            ctx.fill();
        }
    }

    // Chữ được vẽ theo đơn vị pixel thật để tránh lỗi làm tròn cỡ chữ quá nhỏ khi khung vẽ tính bằng mm.
    function setFont(ctx, weight, px, family) {
        ctx.font = `${weight} ${px}px "${family}", "Ichigo Be Vietnam Pro", "Be Vietnam Pro", "Segoe UI", Arial, sans-serif`;
    }

    function wrapLines(ctx, text, maxWidth, maxLines) {
        const words = text.split(/\s+/).filter(Boolean);
        if (maxLines <= 1 || words.length <= 1) return [text];
        const lines = [];
        let current = "";
        for (const word of words) {
            const candidate = current ? current + " " + word : word;
            if (ctx.measureText(candidate).width <= maxWidth || !current) {
                current = candidate;
            } else {
                lines.push(current);
                current = word;
            }
        }
        if (current) lines.push(current);
        return lines;
    }

    function drawText(ctx, data, state, template, layer, spec, k) {
        const value = textOf(state, template, layer.key);
        if (!value) return;
        const family = layer.font === "$title" ? state.font : layer.font;
        const weight = layer.font === "$title" ? fontWeight(data, family) : (layer.weight || fontWeight(data, family));
        const unit = Math.min(spec.W, spec.H);
        const maxWidthPx = (layer.maxW || 0.9) * spec.W * k;
        const maxLines = layer.lines || 1;
        let px = layer.size * unit * k;
        const minPx = px * 0.25;
        // Font viết tay có nét cao và đuôi dài hơn khung chữ, nên giới hạn cả chiều cao để không đè lên dòng khác.
        const maxHeightPx = px * (1.08 + 1.18 * (maxLines - 1));
        let lines = [value];
        ctx.save();
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        for (let attempt = 0; attempt < 60; attempt++) {
            setFont(ctx, weight, px, family);
            if ("letterSpacing" in ctx) ctx.letterSpacing = `${(layer.letterSpacing || 0) * px}px`;
            lines = wrapLines(ctx, value, maxWidthPx, maxLines);
            const metrics = lines.map(line => ctx.measureText(line));
            const widest = Math.max(...metrics.map(item => item.width));
            const ascent = Math.max(...metrics.map(item => item.actualBoundingBoxAscent || px * 0.7));
            const descent = Math.max(...metrics.map(item => item.actualBoundingBoxDescent || px * 0.2));
            const blockHeight = ascent + descent + (lines.length - 1) * px * 1.18;
            if ((lines.length <= maxLines && widest <= maxWidthPx && blockHeight <= maxHeightPx) || px <= minPx) break;
            px *= 0.94;
        }
        if (lines.length > maxLines) lines = lines.slice(0, maxLines);
        let y = layer.y;
        if (layer.withSub && textOf(state, template, layer.withSub.key)) y = layer.withSub.y;
        const lineHeight = px * 1.18;
        const centerX = (spec.bleed + layer.x * spec.W) * k;
        const centerY = (spec.bleed + y * spec.H) * k;
        const firstY = centerY - (lines.length - 1) * lineHeight / 2;
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        const lastY = firstY + (lines.length - 1) * lineHeight;
        let fill = colorOf(state, layer.color);
        if (layer.fill === "chrome") {
            fill = ctx.createLinearGradient(0, firstY - px * 0.55, 0, lastY + px * 0.55);
            CHROME.forEach(([stop, color]) => fill.addColorStop(stop, color));
        } else if (layer.fill === "holo") {
            fill = ctx.createLinearGradient(centerX - maxWidthPx / 2, 0, centerX + maxWidthPx / 2, 0);
            HOLO.forEach((color, index) => fill.addColorStop(index / (HOLO.length - 1), color));
        }
        lines.forEach((line, index) => {
            const lineY = firstY + index * lineHeight;
            if (layer.echo) {
                ctx.fillStyle = colorOf(state, layer.echo.color);
                ctx.fillText(line, centerX + layer.echo.dx * px, lineY + layer.echo.dy * px);
            }
            if (layer.stroke) {
                ctx.lineJoin = "round";
                ctx.miterLimit = 2;
                ctx.lineWidth = layer.stroke.width * px * 2;
                ctx.strokeStyle = colorOf(state, layer.stroke.color);
                ctx.strokeText(line, centerX, lineY);
            }
            if (layer.glow) {
                ctx.save();
                ctx.shadowColor = colorOf(state, layer.glow.color);
                ctx.shadowBlur = layer.glow.size * px;
                ctx.fillStyle = fill;
                ctx.fillText(line, centerX, lineY);
                ctx.fillText(line, centerX, lineY);
                ctx.restore();
            }
            ctx.fillStyle = fill;
            ctx.fillText(line, centerX, lineY);
        });
        ctx.restore();
    }

    function drawArcText(ctx, data, state, template, layer, spec, k) {
        const value = textOf(state, template, layer.key);
        if (!value) return;
        const family = layer.font === "$title" ? state.font : layer.font;
        const weight = layer.font === "$title" ? fontWeight(data, family) : (layer.weight || fontWeight(data, family));
        const unit = Math.min(spec.W, spec.H);
        const radiusPx = layer.r * unit * k;
        const maxArc = layer.maxArc || 2.4;
        let px = layer.size * unit * k;
        const chars = Array.from(value);
        let widths = [];
        let total = 0;
        ctx.save();
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        for (let attempt = 0; attempt < 60; attempt++) {
            setFont(ctx, weight, px, family);
            widths = chars.map(char => ctx.measureText(char).width);
            const spacing = px * 0.08;
            total = widths.reduce((sum, width) => sum + width + spacing, -spacing);
            if (total / radiusPx <= maxArc) break;
            px *= 0.95;
        }
        const spacing = px * 0.08;
        const cx = (spec.bleed + layer.cx * spec.W) * k;
        const cy = (spec.bleed + layer.cy * spec.H) * k;
        const top = layer.position !== "bottom";
        const startAngle = top ? -Math.PI / 2 - total / radiusPx / 2 : Math.PI / 2 + total / radiusPx / 2;
        ctx.fillStyle = colorOf(state, layer.color);
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        let offset = 0;
        chars.forEach((char, index) => {
            const middle = offset + widths[index] / 2;
            const angle = top ? startAngle + middle / radiusPx : startAngle - middle / radiusPx;
            ctx.save();
            ctx.translate(cx + Math.cos(angle) * radiusPx, cy + Math.sin(angle) * radiusPx);
            ctx.rotate(top ? angle + Math.PI / 2 : angle - Math.PI / 2);
            ctx.fillText(char, 0, 0);
            ctx.restore();
            offset += widths[index] + spacing;
        });
        ctx.restore();
    }

    function drawPlaceholder(ctx, box) {
        ctx.fillStyle = "#efe6e8";
        ctx.fillRect(box.x, box.y, box.w, box.h);
        const unit = Math.min(box.w, box.h);
        ctx.fillStyle = "#cdb9be";
        ctx.beginPath();
        ctx.arc(box.x + box.w / 2, box.y + box.h * 0.42, unit * 0.16, 0, Math.PI * 2);
        ctx.fill();
        ctx.beginPath();
        ctx.ellipse(box.x + box.w / 2, box.y + box.h * 0.42 + unit * 0.42, unit * 0.3, unit * 0.22, 0, Math.PI, 0);
        ctx.fill();
    }

    // Tính vị trí ảnh sao cho ảnh luôn phủ kín khung (giống object-fit: cover), cộng thêm phóng to và kéo của khách.
    function photoPlacement(photo, box) {
        const rotated = photo.rotation % 180 !== 0;
        const imageWidth = rotated ? photo.height : photo.width;
        const imageHeight = rotated ? photo.width : photo.height;
        const scale = Math.max(box.w / imageWidth, box.h / imageHeight) * photo.zoom;
        const drawWidth = imageWidth * scale;
        const drawHeight = imageHeight * scale;
        const maxX = Math.max(0, (drawWidth - box.w) / 2);
        const maxY = Math.max(0, (drawHeight - box.h) / 2);
        photo.offsetX = Math.max(-maxX, Math.min(maxX, photo.offsetX));
        photo.offsetY = Math.max(-maxY, Math.min(maxY, photo.offsetY));
        return { scale, drawWidth, drawHeight, cx: box.x + box.w / 2 + photo.offsetX, cy: box.y + box.h / 2 + photo.offsetY };
    }

    function effectiveDpi(photo, box) {
        const placement = photoPlacement(photo, box);
        return 25.4 / placement.scale;
    }

    function drawPhoto(ctx, state, layer, spec, options, k) {
        const box = layerBox(layer, spec);
        state.slots.push({ key: layer.key, box, shape: layer.shape });
        const photo = state.photos[layer.key];
        const unit = Math.min(spec.W, spec.H);
        const radius = (layer.radius || 0) * Math.min(box.w, box.h);
        if (layer.outline || layer.shadow) {
            ctx.save();
            if (layer.shadow) {
                ctx.shadowColor = "rgba(42, 30, 33, 0.25)";
                ctx.shadowBlur = 0.03 * unit * k;
                ctx.shadowOffsetY = 0.01 * unit * k;
            }
            shapePath(ctx, box, layer.shape, radius);
            ctx.fillStyle = layer.outline ? colorOf(state, layer.outline.color) : "#ffffff";
            if (layer.outline) {
                ctx.lineJoin = "round";
                ctx.lineWidth = layer.outline.width * unit * 2;
                ctx.strokeStyle = ctx.fillStyle;
                ctx.stroke();
            }
            ctx.fill();
            ctx.restore();
        }
        ctx.save();
        shapePath(ctx, box, layer.shape, radius);
        ctx.clip();
        if (photo) {
            const placement = photoPlacement(photo, box);
            ctx.translate(placement.cx, placement.cy);
            ctx.rotate(photo.rotation * Math.PI / 180);
            ctx.drawImage(photo.image, -photo.width * placement.scale / 2, -photo.height * placement.scale / 2,
                photo.width * placement.scale, photo.height * placement.scale);
        } else if (options.sample) {
            if (!drawSamplePhoto(ctx, box, options.sampleSeed || 1)) drawSampleArt(ctx, box, options.sampleSeed || 1);
        } else if (options.placeholder) {
            drawPlaceholder(ctx, box);
        }
        ctx.restore();
    }

    function renderDesign(ctx, data, state, template, spec, k, options) {
        const layout = layoutFor(template, spec);
        state.slots = [];
        ctx.save();
        ctx.setTransform(k, 0, 0, k, spec.bleed * k, spec.bleed * k);
        ctx.fillStyle = "#ffffff";
        ctx.fillRect(-spec.bleed, -spec.bleed, spec.W + spec.bleed * 2, spec.H + spec.bleed * 2);
        const unit = Math.min(spec.W, spec.H);
        for (const layer of layout) {
            ctx.save();
            ctx.globalAlpha = layer.opacity == null ? 1 : layer.opacity;
            switch (layer.type) {
                case "fill":
                    ctx.fillStyle = colorOf(state, layer.color);
                    ctx.fillRect(-spec.bleed, -spec.bleed, spec.W + spec.bleed * 2, spec.H + spec.bleed * 2);
                    break;
                case "gradient": {
                    const angle = (layer.angle == null ? 90 : layer.angle) * Math.PI / 180;
                    const totalW = spec.W + spec.bleed * 2;
                    const totalH = spec.H + spec.bleed * 2;
                    const half = (Math.abs(Math.cos(angle)) * totalW + Math.abs(Math.sin(angle)) * totalH) / 2;
                    const cx = spec.W / 2;
                    const cy = spec.H / 2;
                    const gradient = ctx.createLinearGradient(cx - Math.cos(angle) * half, cy - Math.sin(angle) * half,
                        cx + Math.cos(angle) * half, cy + Math.sin(angle) * half);
                    layer.stops.forEach(([stop, color]) => gradient.addColorStop(stop, colorOf(state, color)));
                    ctx.fillStyle = gradient;
                    ctx.fillRect(-spec.bleed, -spec.bleed, totalW, totalH);
                    break;
                }
                case "holo": {
                    const box = layerBox(layer, spec);
                    const gradient = ctx.createLinearGradient(box.x, box.y, box.x + box.w, box.y + box.h);
                    HOLO.forEach((color, index) => gradient.addColorStop(index / (HOLO.length - 1), color));
                    ctx.fillStyle = gradient;
                    ctx.beginPath();
                    roundedRectPath(ctx, box.x, box.y, box.w, box.h, (layer.radius || 0) * unit);
                    ctx.fill();
                    break;
                }
                case "halftone": {
                    const box = layerBox(layer, spec);
                    const step = (layer.spacing || 0.04) * unit;
                    const from = layer.from == null ? 0.1 : layer.from;
                    const to = layer.to == null ? 0.9 : layer.to;
                    ctx.beginPath();
                    ctx.rect(box.x, box.y, box.w, box.h);
                    ctx.clip();
                    ctx.fillStyle = colorOf(state, layer.color);
                    for (let y = box.y + step / 2, row = 0; y < box.y + box.h + step; y += step * 0.866, row++) {
                        for (let x = box.x + (row % 2 ? step / 2 : 0); x < box.x + box.w + step; x += step) {
                            const t = layer.dir === "x" ? (x - box.x) / box.w : (y - box.y) / box.h;
                            const radius = step / 2 * (from + (to - from) * Math.min(1, Math.max(0, t)));
                            if (radius <= 0) continue;
                            ctx.beginPath();
                            ctx.arc(x, y, radius, 0, Math.PI * 2);
                            ctx.fill();
                        }
                    }
                    break;
                }
                case "grain": {
                    const pattern = ctx.createPattern(grainTile(), "repeat");
                    const size = layer.size || 0.18;
                    if (pattern.setTransform) pattern.setTransform(new DOMMatrix([size, 0, 0, size, 0, 0]));
                    ctx.fillStyle = pattern;
                    ctx.fillRect(-spec.bleed, -spec.bleed, spec.W + spec.bleed * 2, spec.H + spec.bleed * 2);
                    break;
                }
                case "checker": {
                    const box = layerBox(layer, spec);
                    const size = (layer.size || 0.08) * unit;
                    ctx.beginPath();
                    ctx.rect(box.x, box.y, box.w, box.h);
                    ctx.clip();
                    ctx.fillStyle = colorOf(state, layer.color);
                    for (let y = box.y, row = 0; y < box.y + box.h; y += size, row++) {
                        for (let x = box.x + (row % 2) * size; x < box.x + box.w; x += size * 2) ctx.fillRect(x, y, size, size);
                    }
                    break;
                }
                case "scallop": {
                    const radius = (layer.r || 0.025) * unit;
                    const inset = (layer.inset || 0.04) * unit;
                    ctx.fillStyle = colorOf(state, layer.color);
                    ctx.strokeStyle = ctx.fillStyle;
                    ctx.lineWidth = radius * 0.9;
                    if (spec.shape === "circle") {
                        const ring = Math.min(spec.W, spec.H) / 2 - inset;
                        const count = Math.max(10, Math.round(Math.PI * ring / radius));
                        for (let i = 0; i < count; i++) {
                            const angle = i / count * Math.PI * 2;
                            ctx.beginPath();
                            ctx.arc(spec.W / 2 + Math.cos(angle) * ring, spec.H / 2 + Math.sin(angle) * ring, radius, 0, Math.PI * 2);
                            ctx.fill();
                        }
                        ctx.beginPath();
                        ctx.arc(spec.W / 2, spec.H / 2, ring, 0, Math.PI * 2);
                        ctx.stroke();
                    } else {
                        const left = inset;
                        const top = inset;
                        const right = spec.W - inset;
                        const bottom = spec.H - inset;
                        const edge = (x1, y1, x2, y2) => {
                            const length = Math.hypot(x2 - x1, y2 - y1);
                            const count = Math.max(2, Math.round(length / (radius * 2)));
                            for (let i = 0; i <= count; i++) {
                                ctx.beginPath();
                                ctx.arc(x1 + (x2 - x1) * i / count, y1 + (y2 - y1) * i / count, radius, 0, Math.PI * 2);
                                ctx.fill();
                            }
                        };
                        edge(left, top, right, top);
                        edge(right, top, right, bottom);
                        edge(right, bottom, left, bottom);
                        edge(left, bottom, left, top);
                        ctx.strokeRect(left, top, right - left, bottom - top);
                    }
                    break;
                }
                case "line":
                    ctx.strokeStyle = colorOf(state, layer.color);
                    ctx.lineWidth = layer.width * unit;
                    if (layer.dash) ctx.setLineDash([layer.dash * unit, layer.dash * unit]);
                    ctx.beginPath();
                    ctx.moveTo(layer.x1 * spec.W, layer.y1 * spec.H);
                    ctx.lineTo(layer.x2 * spec.W, layer.y2 * spec.H);
                    ctx.stroke();
                    break;
                case "ticket": {
                    const radius = (layer.r || 0.06) * unit;
                    ctx.fillStyle = colorOf(state, layer.color);
                    ctx.strokeStyle = colorOf(state, layer.lineColor || layer.color);
                    ctx.lineWidth = 0.008 * unit;
                    ctx.setLineDash([0.03 * unit, 0.025 * unit]);
                    ctx.beginPath();
                    if (layer.axis === "y") {
                        const y = layer.at * spec.H;
                        ctx.moveTo(radius * 1.4, y);
                        ctx.lineTo(spec.W - radius * 1.4, y);
                        ctx.stroke();
                        [[0, y], [spec.W, y]].forEach(([x, cy]) => { ctx.beginPath(); ctx.arc(x, cy, radius, 0, Math.PI * 2); ctx.fill(); });
                    } else {
                        const x = layer.at * spec.W;
                        ctx.moveTo(x, radius * 1.4);
                        ctx.lineTo(x, spec.H - radius * 1.4);
                        ctx.stroke();
                        [[x, 0], [x, spec.H]].forEach(([cx, y]) => { ctx.beginPath(); ctx.arc(cx, y, radius, 0, Math.PI * 2); ctx.fill(); });
                    }
                    break;
                }
                case "rect": {
                    const box = layerBox(layer, spec);
                    ctx.fillStyle = colorOf(state, layer.color);
                    if (layer.shadow) {
                        ctx.shadowColor = "rgba(42, 30, 33, 0.22)";
                        ctx.shadowBlur = 0.04 * unit * k;
                        ctx.shadowOffsetY = 0.012 * unit * k;
                    }
                    ctx.beginPath();
                    roundedRectPath(ctx, box.x, box.y, box.w, box.h, (layer.radius || 0) * unit);
                    ctx.fill();
                    break;
                }
                case "frame": {
                    const lineWidth = layer.width * unit;
                    const inset = layer.inset * unit;
                    ctx.strokeStyle = colorOf(state, layer.color);
                    ctx.lineWidth = lineWidth;
                    if (layer.glow) {
                        ctx.shadowColor = colorOf(state, layer.glow.color);
                        ctx.shadowBlur = layer.glow.size * unit * k;
                    }
                    if (spec.shape === "circle") {
                        trimPath(ctx, spec, inset + lineWidth / 2);
                    } else {
                        ctx.beginPath();
                        const radius = Math.max((layer.radius || 0) * unit, spec.radius - inset);
                        roundedRectPath(ctx, inset + lineWidth / 2, inset + lineWidth / 2,
                            spec.W - inset * 2 - lineWidth, spec.H - inset * 2 - lineWidth, radius);
                    }
                    ctx.stroke();
                    break;
                }
                case "ring":
                    ctx.strokeStyle = colorOf(state, layer.color);
                    ctx.lineWidth = layer.width * unit;
                    ctx.beginPath();
                    ctx.arc(layer.cx * spec.W, layer.cy * spec.H, layer.r * unit, 0, Math.PI * 2);
                    ctx.stroke();
                    break;
                case "deco":
                    ctx.fillStyle = colorOf(state, layer.color);
                    for (const [x, y, size] of layer.items) {
                        if (layer.shape === "heart") heartPath(ctx, x * spec.W, y * spec.H, size * unit);
                        else if (layer.shape === "sparkle") sparklePath(ctx, x * spec.W, y * spec.H, size * unit);
                        else starPath(ctx, x * spec.W, y * spec.H, size * unit / 2);
                        ctx.fill();
                    }
                    break;
                case "photo":
                    drawPhoto(ctx, state, layer, spec, options, k);
                    break;
                case "text":
                    drawText(ctx, data, state, template, layer, spec, k);
                    break;
                case "arcText":
                    drawArcText(ctx, data, state, template, layer, spec, k);
                    break;
                default:
                    break;
            }
            ctx.restore();
        }
        ctx.restore();
        if (options.guides) drawGuides(ctx, spec, k);
    }

    function drawGuides(ctx, spec, k) {
        ctx.save();
        ctx.setTransform(k, 0, 0, k, spec.bleed * k, spec.bleed * k);
        // Vùng sẽ bị cắt bỏ hoặc gập ra sau: phủ mờ để khách thấy rõ.
        ctx.beginPath();
        ctx.rect(-spec.bleed, -spec.bleed, spec.W + spec.bleed * 2, spec.H + spec.bleed * 2);
        if (spec.shape === "circle") {
            ctx.arc(spec.W / 2, spec.H / 2, Math.min(spec.W, spec.H) / 2, 0, Math.PI * 2, true);
        } else {
            const radius = spec.shape === "rounded" ? spec.radius : 0;
            ctx.moveTo(radius, 0);
            ctx.arcTo(0, 0, 0, radius, radius);
            ctx.lineTo(0, spec.H - radius);
            ctx.arcTo(0, spec.H, radius, spec.H, radius);
            ctx.lineTo(spec.W - radius, spec.H);
            ctx.arcTo(spec.W, spec.H, spec.W, spec.H - radius, radius);
            ctx.lineTo(spec.W, radius);
            ctx.arcTo(spec.W, 0, spec.W - radius, 0, radius);
            ctx.closePath();
        }
        ctx.fillStyle = "rgba(255, 255, 255, 0.55)";
        ctx.fill("evenodd");
        const dash = Math.max(spec.W, spec.H) / 90;
        ctx.setLineDash([dash, dash * 0.7]);
        ctx.lineWidth = Math.max(spec.W, spec.H) / 450;
        ctx.strokeStyle = "#d62839";
        trimPath(ctx, spec, 0);
        ctx.stroke();
        if (spec.safe > 0) {
            ctx.strokeStyle = "#2a9d8f";
            trimPath(ctx, spec, spec.safe);
            ctx.stroke();
        }
        ctx.restore();
    }

    // ---------- Xem trên sản phẩm (mô phỏng 2D) ----------

    function renderMockup(canvas, data, state, template, spec, mockupOptions) {
        const settings = Object.assign({ caption: true, background: true, sample: false, sampleSeed: 1, scale: 1 }, mockupOptions);
        const design = document.createElement("canvas");
        const k = Math.min(900 / (spec.W + spec.bleed * 2), 900 / (spec.H + spec.bleed * 2));
        design.width = Math.round((spec.W + spec.bleed * 2) * k);
        design.height = Math.round((spec.H + spec.bleed * 2) * k);
        renderDesign(design.getContext("2d"), data, state, template, spec, k,
            { placeholder: true, guides: false, sample: settings.sample, sampleSeed: settings.sampleSeed });

        const ctx = canvas.getContext("2d");
        const width = canvas.width;
        const height = canvas.height;
        ctx.clearRect(0, 0, width, height);
        if (settings.background) {
            const background = ctx.createLinearGradient(0, 0, 0, height);
            background.addColorStop(0, "#f7f1f2");
            background.addColorStop(1, "#e9dfe1");
            ctx.fillStyle = background;
            ctx.fillRect(0, 0, width, height);
        }

        const type = spec.mockup;
        const extraTop = type === "keychain" ? 0.22 : type === "banner" ? 0.12 : 0;
        const extraBottom = type === "uchiwa" ? 0.75 : type === "standee" ? 0.2 : 0;
        const fit = Math.min(width * 0.78 * settings.scale / spec.W, height * 0.8 * settings.scale / (spec.H * (1 + extraTop + extraBottom)));
        const w = spec.W * fit;
        const h = spec.H * fit;
        const x = (width - w) / 2;
        const y = (height - h * (1 + extraTop + extraBottom)) / 2 + h * extraTop;
        const sourceX = spec.bleed * k;
        const sourceY = spec.bleed * k;
        const sourceW = spec.W * k;
        const sourceH = spec.H * k;
        const outline = context => {
            context.beginPath();
            if (spec.shape === "circle") context.arc(x + w / 2, y + h / 2, Math.min(w, h) / 2, 0, Math.PI * 2);
            else roundedRectPath(context, x, y, w, h, spec.shape === "rounded" ? spec.radius * fit : (type === "card" ? 1.2 * fit : 0));
        };

        if (type === "uchiwa") {
            ctx.fillStyle = "#d9c6a5";
            ctx.beginPath();
            roundedRectPath(ctx, x + w / 2 - w * 0.06, y + h * 0.9, w * 0.12, h * 0.75, w * 0.04);
            ctx.fill();
        }
        if (type === "keychain") {
            ctx.strokeStyle = "#b8b8c0";
            ctx.lineWidth = Math.max(2, w * 0.035);
            ctx.beginPath();
            ctx.arc(x + w / 2, y - h * 0.13, h * 0.08, 0, Math.PI * 2);
            ctx.stroke();
            ctx.fillStyle = "rgba(255,255,255,0.75)";
            ctx.beginPath();
            roundedRectPath(ctx, x + w / 2 - w * 0.12, y - h * 0.08, w * 0.24, h * 0.14, w * 0.05);
            ctx.fill();
        }
        if (type === "banner") {
            ctx.strokeStyle = "#9a8a8e";
            ctx.lineWidth = Math.max(1.5, h * 0.012);
            ctx.beginPath();
            ctx.moveTo(x + w * 0.04, y + h * 0.06);
            ctx.lineTo(x + w * 0.2, y - h * 0.12);
            ctx.lineTo(x + w * 0.8, y - h * 0.12);
            ctx.lineTo(x + w * 0.96, y + h * 0.06);
            ctx.stroke();
        }
        if (type === "standee") {
            ctx.fillStyle = "rgba(255,255,255,0.85)";
            ctx.beginPath();
            ctx.ellipse(x + w / 2, y + h + h * 0.06, w * 0.42, h * 0.07, 0, 0, Math.PI * 2);
            ctx.fill();
            ctx.strokeStyle = "rgba(120,100,105,0.35)";
            ctx.lineWidth = 1.5;
            ctx.stroke();
        }

        ctx.save();
        ctx.shadowColor = "rgba(42, 30, 33, 0.28)";
        ctx.shadowBlur = Math.max(8, w * 0.03);
        ctx.shadowOffsetY = Math.max(4, w * 0.012);
        if (type === "standee" || type === "keychain") {
            ctx.fillStyle = "rgba(255,255,255,0.9)";
            ctx.beginPath();
            roundedRectPath(ctx, x - w * 0.03, y - w * 0.03, w * 1.06, h + w * 0.06, (spec.radius + 2) * fit);
            ctx.fill();
        }
        outline(ctx);
        ctx.fillStyle = "#ffffff";
        ctx.fill();
        ctx.restore();

        ctx.save();
        outline(ctx);
        ctx.clip();
        ctx.drawImage(design, sourceX, sourceY, sourceW, sourceH, x, y, w, h);
        let gloss;
        if (type === "badge") {
            gloss = ctx.createRadialGradient(x + w * 0.35, y + h * 0.3, w * 0.05, x + w / 2, y + h / 2, w * 0.6);
            gloss.addColorStop(0, "rgba(255,255,255,0.45)");
            gloss.addColorStop(0.5, "rgba(255,255,255,0)");
            gloss.addColorStop(1, "rgba(0,0,0,0.25)");
        } else if (type === "banner") {
            gloss = ctx.createLinearGradient(x, y, x + w, y);
            for (let i = 0; i <= 6; i++) gloss.addColorStop(i / 6, i % 2 ? "rgba(0,0,0,0.07)" : "rgba(255,255,255,0.08)");
        } else {
            gloss = ctx.createLinearGradient(x, y, x + w, y + h);
            gloss.addColorStop(0, "rgba(255,255,255,0.28)");
            gloss.addColorStop(0.45, "rgba(255,255,255,0)");
            gloss.addColorStop(1, "rgba(0,0,0,0.06)");
        }
        ctx.fillStyle = gloss;
        ctx.fillRect(x, y, w, h);
        ctx.restore();

        if (settings.caption) {
            ctx.fillStyle = "#6b5a5e";
            ctx.font = `700 ${Math.max(12, width * 0.018)}px "Ichigo Be Vietnam Pro", Arial, sans-serif`;
            ctx.textAlign = "center";
            ctx.fillText("Mô phỏng 2D, màu và chất liệu thực tế có thể khác", width / 2, height - Math.max(14, height * 0.03));
        }
    }

    // ---------- Trạng thái ----------

    function defaultsFor(template) {
        const colors = {};
        (template.fields.colors || []).forEach(field => { colors[field.key] = field.default; });
        return { colors, font: template.fields.font ? template.fields.font.default : "Ichigo Be Vietnam Pro" };
    }

    function applyTemplate(state, templateId, template) {
        const defaults = defaultsFor(template);
        state.templateId = templateId;
        state.colors = defaults.colors;
        state.font = defaults.font;
        const keys = new Set((template.fields.texts || []).map(field => field.key));
        for (const key of Object.keys(state.texts)) if (!keys.has(key) && !state.editedTexts.has(key)) delete state.texts[key];
    }

    function newState() {
        return { texts: {}, editedTexts: new Set(), photos: {}, colors: {}, font: "", rights: false, rotated: false, slots: [] };
    }

    function serializeState(state) {
        const photos = {};
        for (const [key, photo] of Object.entries(state.photos)) {
            photos[key] = { blob: photo.blob, name: photo.name, zoom: photo.zoom, offsetX: photo.offsetX, offsetY: photo.offsetY, rotation: photo.rotation };
        }
        return {
            templateId: state.templateId, texts: Object.assign({}, state.texts), editedTexts: [...state.editedTexts],
            colors: Object.assign({}, state.colors), font: state.font, rights: state.rights, rotated: state.rotated, photos
        };
    }

    async function deserializeState(saved) {
        const state = newState();
        Object.assign(state, {
            templateId: saved.templateId, texts: Object.assign({}, saved.texts), editedTexts: new Set(saved.editedTexts || []),
            colors: Object.assign({}, saved.colors), font: saved.font, rights: Boolean(saved.rights), rotated: Boolean(saved.rotated)
        });
        for (const [key, photo] of Object.entries(saved.photos || {})) {
            if (!photo || !photo.blob) continue;
            try {
                const file = new File([photo.blob], photo.name || "anh.png", { type: photo.blob.type });
                const loaded = await loadPhoto(file);
                Object.assign(loaded, { zoom: photo.zoom || 1, offsetX: photo.offsetX || 0, offsetY: photo.offsetY || 0, rotation: photo.rotation || 0 });
                state.photos[key] = loaded;
            } catch {
                // Ảnh hỏng thì bỏ qua, khách chọn lại ảnh.
            }
        }
        return state;
    }

    // ---------- Bản thiết kế lưu trong trình duyệt ----------
    // Mỗi quy cách và mỗi mặt có một bản thiết kế, lưu trong IndexedDB của trình duyệt.
    // Khi giỏ hàng chuyển sang CSDL (GD5-06), chỉ cần đọc bản này qua window.IchigoStudio.drafts
    // rồi tải file lên CartItem; trình thiết kế không phải sửa.

    const DRAFT_DB = "ichigo-studio";
    const DRAFT_STORE = "drafts";
    const DRAFT_MAX_AGE = 30 * 24 * 60 * 60 * 1000;
    let draftDbPromise = null;

    function draftDb() {
        if (!("indexedDB" in window)) return Promise.reject(new Error("indexeddb"));
        if (!draftDbPromise) {
            draftDbPromise = new Promise((resolve, reject) => {
                const request = indexedDB.open(DRAFT_DB, 1);
                request.onupgradeneeded = () => request.result.createObjectStore(DRAFT_STORE);
                request.onsuccess = () => resolve(request.result);
                request.onerror = () => reject(request.error);
            }).catch(error => { draftDbPromise = null; throw error; });
        }
        return draftDbPromise;
    }

    function draftKey(optionId, side) { return `option:${Number(optionId)}:${side === "back" ? "back" : "front"}`; }

    async function draftRequest(mode, action) {
        const db = await draftDb();
        return new Promise((resolve, reject) => {
            const transaction = db.transaction(DRAFT_STORE, mode);
            const request = action(transaction.objectStore(DRAFT_STORE));
            transaction.oncomplete = () => resolve(request ? request.result : undefined);
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    }

    const drafts = {
        get(optionId, side) {
            if (!(Number(optionId) > 0)) return Promise.resolve(null);
            return draftRequest("readonly", store => store.get(draftKey(optionId, side)))
                .then(draft => draft && Date.now() - draft.savedAt < DRAFT_MAX_AGE ? draft : null)
                .catch(() => null);
        },
        put(draft) {
            return draftRequest("readwrite", store => store.put(Object.assign({}, draft, { savedAt: Date.now() }),
                draftKey(draft.optionId, draft.side))).catch(() => undefined);
        },
        remove(optionId, side) {
            return draftRequest("readwrite", store => store.delete(draftKey(optionId, side))).catch(() => undefined);
        },
        cleanup() {
            return draftRequest("readwrite", store => {
                const cursorRequest = store.openCursor();
                cursorRequest.onsuccess = () => {
                    const cursor = cursorRequest.result;
                    if (!cursor) return;
                    if (!cursor.value || Date.now() - cursor.value.savedAt > DRAFT_MAX_AGE) cursor.delete();
                    cursor.continue();
                };
                return null;
            }).catch(() => undefined);
        }
    };

    // ---------- Giao diện ----------

    const ui = {};
    let session = null;

    function el(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    function buildDialog() {
        if (ui.dialog) return;
        const dialog = el("dialog", "studio");
        dialog.setAttribute("aria-labelledby", "studio-title");
        dialog.innerHTML = `
            <div class="studio__shell">
                <header class="studio__header">
                    <div>
                        <p class="studio__eyebrow">ICHIGO STUDIO</p>
                        <h2 id="studio-title" class="studio__title"></h2>
                        <p class="studio__spec" data-studio-spec></p>
                    </div>
                    <button type="button" class="studio__close" data-studio-close aria-label="Đóng Ichigo Studio">×</button>
                </header>
                <div class="studio__body">
                    <section class="studio__templates" aria-labelledby="studio-templates-title">
                        <h3 id="studio-templates-title">1. Chọn mẫu</h3>
                        <div class="studio__template-list" data-studio-templates></div>
                    </section>
                    <section class="studio__stage" aria-label="Bản xem trước">
                        <div class="studio__tabs" role="tablist">
                            <button type="button" role="tab" class="studio__tab" data-studio-view="print" aria-selected="true">Bản in</button>
                            <button type="button" role="tab" class="studio__tab" data-studio-view="mockup" aria-selected="false">Xem trên sản phẩm</button>
                        </div>
                        <div class="studio__canvas-wrap"><canvas class="studio__canvas" data-studio-canvas></canvas></div>
                        <div class="studio__stage-tools">
                            <label class="studio__check"><input type="checkbox" data-studio-guides checked> Hiện đường cắt và vùng an toàn</label>
                            <label class="studio__check" data-studio-rotate-wrap hidden><input type="checkbox" data-studio-rotate> Khổ ngang</label>
                        </div>
                        <p class="studio__legend" data-studio-legend><span class="studio__legend-cut">Đường cắt</span><span class="studio__legend-safe">Vùng an toàn cho chữ</span><span class="studio__legend-bleed">Phần mờ sẽ bị cắt hoặc gập</span></p>
                        <p class="studio__product-note" data-studio-note></p>
                    </section>
                    <section class="studio__panel" aria-labelledby="studio-panel-title">
                        <h3 id="studio-panel-title">2. Nội dung</h3>
                        <div data-studio-fields></div>
                    </section>
                </div>
                <footer class="studio__footer">
                    <p class="studio__message" data-studio-message role="status" aria-live="polite"></p>
                    <div class="studio__actions">
                        <button type="button" class="btn btn--outline" data-studio-close>Hủy</button>
                        <button type="button" class="btn" data-studio-apply>Dùng thiết kế này</button>
                    </div>
                </footer>
            </div>`;
        document.body.append(dialog);
        ui.dialog = dialog;
        ui.title = dialog.querySelector(".studio__title");
        ui.spec = dialog.querySelector("[data-studio-spec]");
        ui.templates = dialog.querySelector("[data-studio-templates]");
        ui.canvas = dialog.querySelector("[data-studio-canvas]");
        ui.fields = dialog.querySelector("[data-studio-fields]");
        ui.message = dialog.querySelector("[data-studio-message]");
        ui.guides = dialog.querySelector("[data-studio-guides]");
        ui.rotate = dialog.querySelector("[data-studio-rotate]");
        ui.rotateWrap = dialog.querySelector("[data-studio-rotate-wrap]");
        ui.legend = dialog.querySelector("[data-studio-legend]");
        ui.note = dialog.querySelector("[data-studio-note]");
        ui.apply = dialog.querySelector("[data-studio-apply]");
        ui.tabs = [...dialog.querySelectorAll("[data-studio-view]")];

        dialog.querySelectorAll("[data-studio-close]").forEach(button => button.addEventListener("click", () => dialog.close()));
        dialog.addEventListener("close", () => { session = null; });
        ui.guides.addEventListener("change", scheduleRender);
        ui.rotate.addEventListener("change", () => {
            if (!session) return;
            session.state.rotated = ui.rotate.checked;
            session.spec = buildSpec(session.product, session.sizeText, session.state.rotated);
            const valid = templatesFor(session.data, session.product, session.spec, session.side);
            if (!valid.some(entry => entry.id === session.state.templateId)) applyTemplate(session.state, valid[0].id, valid[0].template);
            refreshAll();
        });
        ui.tabs.forEach(tab => tab.addEventListener("click", () => {
            if (!session) return;
            session.view = tab.dataset.studioView;
            ui.tabs.forEach(item => item.setAttribute("aria-selected", String(item === tab)));
            scheduleRender();
        }));
        ui.apply.addEventListener("click", () => { applyDesign().catch(() => showMessage("Chưa tạo được file in. Vui lòng thử lại.", true)); });
        bindCanvasDrag();
    }

    function showMessage(text, isError) {
        ui.message.textContent = text || "";
        ui.message.classList.toggle("is-error", Boolean(isError));
    }

    let renderQueued = false;
    function scheduleRender() {
        if (renderQueued) return;
        renderQueued = true;
        window.requestAnimationFrame(() => { renderQueued = false; renderStage(); });
    }

    function renderStage() {
        if (!session) return;
        const { data, state, spec } = session;
        const template = data.templates[state.templateId];
        const canvas = ui.canvas;
        const mockup = session.view === "mockup";
        ui.legend.hidden = mockup || !ui.guides.checked;
        if (mockup) {
            canvas.width = 1000;
            canvas.height = 760;
            session.previewScale = 0;
            renderMockup(canvas, data, state, template, spec);
            return;
        }
        const totalW = spec.W + spec.bleed * 2;
        const totalH = spec.H + spec.bleed * 2;
        const k = Math.min(PREVIEW_LONG_SIDE / totalW, PREVIEW_LONG_SIDE / totalH);
        canvas.width = Math.round(totalW * k);
        canvas.height = Math.round(totalH * k);
        session.previewScale = k;
        renderDesign(canvas.getContext("2d"), data, state, template, spec, k, { placeholder: true, guides: ui.guides.checked });
        updatePhotoQuality();
    }

    function renderThumbnails() {
        const { data, state, spec, product, side } = session;
        ui.templates.replaceChildren();
        const list = templatesFor(data, product, spec, side);
        const heading = ui.dialog.querySelector("#studio-templates-title");
        if (heading) heading.textContent = `1. Chọn mẫu (${list.length})`;
        for (const entry of list) {
            const button = el("button", "studio__template");
            button.type = "button";
            button.setAttribute("aria-pressed", String(entry.id === state.templateId));
            const canvas = el("canvas", "studio__template-canvas");
            const totalW = spec.W + spec.bleed * 2;
            const totalH = spec.H + spec.bleed * 2;
            const k = Math.min(240 / totalW, 160 / totalH);
            canvas.width = Math.round(totalW * k);
            canvas.height = Math.round(totalH * k);
            const preview = { texts: {}, editedTexts: new Set(), photos: {}, slots: [] };
            Object.assign(preview, defaultsFor(entry.template));
            renderDesign(canvas.getContext("2d"), data, preview, entry.template, spec, k,
                { placeholder: true, guides: false, sample: true, sampleSeed: hashText(entry.id) });
            button.append(canvas, el("span", "studio__template-name", entry.template.name));
            button.addEventListener("click", () => {
                applyTemplate(state, entry.id, entry.template);
                showMessage("");
                refreshAll();
            });
            ui.templates.append(button);
        }
    }

    function colorControl(field) {
        const { state, data } = session;
        const wrap = el("div", "studio__field");
        const label = el("span", "studio__label", field.label);
        const swatches = el("div", "studio__swatches");
        const picker = document.createElement("input");
        picker.type = "color";
        picker.className = "studio__color";
        picker.value = state.colors[field.key];
        picker.setAttribute("aria-label", field.label + ": chọn màu khác");
        const markSelected = () => swatches.querySelectorAll("button").forEach(button =>
            button.setAttribute("aria-pressed", String(button.dataset.color.toLowerCase() === String(state.colors[field.key]).toLowerCase())));
        for (const color of data.swatches) {
            const swatch = el("button", "studio__swatch");
            swatch.type = "button";
            swatch.style.background = color;
            swatch.dataset.color = color;
            swatch.setAttribute("aria-label", `${field.label}: ${color}`);
            swatch.addEventListener("click", () => { state.colors[field.key] = color; picker.value = color; markSelected(); scheduleRender(); });
            swatches.append(swatch);
        }
        picker.addEventListener("input", () => { state.colors[field.key] = picker.value; markSelected(); scheduleRender(); });
        markSelected();
        swatches.append(picker);
        wrap.append(label, swatches);
        return wrap;
    }

    function photoControl(field) {
        const { state } = session;
        const wrap = el("div", "studio__field studio__photo");
        wrap.append(el("span", "studio__label", field.label));
        const input = document.createElement("input");
        input.type = "file";
        input.accept = "image/png,image/jpeg,image/webp";
        input.className = "studio__photo-input";
        input.id = "studio-photo-" + field.key;
        const pick = el("label", "studio__photo-pick", state.photos[field.key] ? "Đổi ảnh" : "Chọn ảnh từ máy");
        pick.htmlFor = input.id;
        const info = el("p", "studio__hint", "PNG, JPG hoặc WEBP. Kéo ảnh trên bản in để căn vị trí.");
        const quality = el("p", "studio__quality");
        quality.dataset.studioQuality = field.key;
        const controls = el("div", "studio__photo-controls");
        const zoomLabel = el("label", "studio__zoom", "Phóng to");
        const zoom = document.createElement("input");
        zoom.type = "range";
        zoom.min = "1";
        zoom.max = "3";
        zoom.step = "0.01";
        zoom.value = state.photos[field.key] ? String(state.photos[field.key].zoom) : "1";
        zoomLabel.append(zoom);
        const rotate = el("button", "studio__mini", "Xoay 90°");
        rotate.type = "button";
        const remove = el("button", "studio__mini", "Bỏ ảnh");
        remove.type = "button";
        controls.append(zoomLabel, rotate, remove);
        controls.hidden = !state.photos[field.key];

        input.addEventListener("change", () => {
            const file = input.files && input.files[0];
            input.value = "";
            if (!file) return;
            loadPhoto(file).then(photo => {
                const previous = state.photos[field.key];
                if (previous) URL.revokeObjectURL(previous.url);
                state.photos[field.key] = photo;
                pick.textContent = "Đổi ảnh";
                controls.hidden = false;
                zoom.value = "1";
                showMessage("");
                renderPanel();
                scheduleRender();
            }).catch(error => showMessage(error.message, true));
        });
        zoom.addEventListener("input", () => {
            const photo = state.photos[field.key];
            if (!photo) return;
            photo.zoom = Number(zoom.value);
            scheduleRender();
        });
        rotate.addEventListener("click", () => {
            const photo = state.photos[field.key];
            if (!photo) return;
            photo.rotation = (photo.rotation + 90) % 360;
            photo.offsetX = 0;
            photo.offsetY = 0;
            scheduleRender();
        });
        remove.addEventListener("click", () => {
            const photo = state.photos[field.key];
            if (photo) URL.revokeObjectURL(photo.url);
            delete state.photos[field.key];
            renderPanel();
            scheduleRender();
        });
        wrap.append(input, pick, info, controls, quality);
        return wrap;
    }

    function renderPanel() {
        const { data, state } = session;
        const template = data.templates[state.templateId];
        ui.fields.replaceChildren();
        for (const field of template.fields.texts || []) {
            const wrap = el("label", "studio__field");
            wrap.append(el("span", "studio__label", field.label));
            const input = field.multiline ? document.createElement("textarea") : document.createElement("input");
            if (field.multiline) input.rows = 2; else input.type = "text";
            input.className = "studio__input";
            input.maxLength = field.max || 40;
            input.value = state.texts[field.key] !== undefined ? state.texts[field.key] : field.default;
            input.placeholder = field.default || "";
            input.addEventListener("input", () => {
                state.texts[field.key] = input.value;
                state.editedTexts.add(field.key);
                scheduleRender();
            });
            wrap.append(input);
            ui.fields.append(wrap);
        }
        if (template.fields.font) {
            const wrap = el("label", "studio__field");
            wrap.append(el("span", "studio__label", template.fields.font.label));
            const select = document.createElement("select");
            select.className = "studio__input";
            for (const font of data.fonts) {
                const option = el("option", "", font.label);
                option.value = font.family;
                option.selected = font.family === state.font;
                select.append(option);
            }
            select.addEventListener("change", () => { state.font = select.value; scheduleRender(); });
            wrap.append(select);
            ui.fields.append(wrap);
        }
        for (const field of template.fields.photos || []) ui.fields.append(photoControl(field));
        const colorKeys = (template.fields.colors || []).map(field => field.key);
        if ((data.themes || []).length && colorKeys.length) {
            const wrap = el("div", "studio__field");
            wrap.append(el("span", "studio__label", "Bộ màu gợi ý"));
            const list = el("div", "studio__themes");
            for (const theme of data.themes) {
                const button = el("button", "studio__theme");
                button.type = "button";
                const chips = el("span", "studio__theme-chips");
                ["bg", "accent", "ink"].forEach(key => {
                    const chip = el("span", "studio__theme-chip");
                    chip.style.background = theme.colors[key];
                    chips.append(chip);
                });
                button.append(chips, el("span", "", theme.name));
                button.addEventListener("click", () => {
                    for (const key of colorKeys) if (theme.colors[key]) state.colors[key] = theme.colors[key];
                    renderPanel();
                    scheduleRender();
                });
                list.append(button);
            }
            wrap.append(list);
            ui.fields.append(wrap);
        }
        for (const field of template.fields.colors || []) ui.fields.append(colorControl(field));

        const usesPhoto = (template.fields.photos || []).some(field => state.photos[field.key]);
        if (usesPhoto) {
            const rights = el("label", "studio__rights");
            const checkbox = document.createElement("input");
            checkbox.type = "checkbox";
            checkbox.checked = state.rights;
            checkbox.addEventListener("change", () => { state.rights = checkbox.checked; showMessage(""); });
            rights.append(checkbox, document.createTextNode(" Tôi xác nhận có quyền sử dụng hình ảnh này để in (ảnh tự chụp, tự vẽ hoặc đã được chủ sở hữu cho phép). Ichigo có thể từ chối in hình vi phạm bản quyền."));
            ui.fields.append(rights);
        }
    }

    function updatePhotoQuality() {
        if (!session) return;
        const { state, spec } = session;
        ui.fields.querySelectorAll("[data-studio-quality]").forEach(node => {
            const key = node.dataset.studioQuality;
            const photo = state.photos[key];
            const slot = state.slots.find(item => item.key === key);
            if (!photo || !slot) { node.textContent = ""; node.className = "studio__quality"; return; }
            const dpi = Math.round(effectiveDpi(photo, slot.box));
            let level = "good";
            let text = `Độ nét khi in khoảng ${dpi} dpi. Ảnh đủ nét.`;
            if (dpi < spec.dpi * 0.5) {
                level = "bad";
                text = `Độ nét khi in khoảng ${dpi} dpi. Ảnh quá nhỏ so với khổ in, bản in sẽ bị mờ. Nên dùng ảnh gốc lớn hơn hoặc giảm phóng to.`;
            } else if (dpi < spec.dpi * 0.8) {
                level = "warn";
                text = `Độ nét khi in khoảng ${dpi} dpi. Bản in có thể hơi mờ khi nhìn gần.`;
            }
            node.textContent = text;
            node.className = "studio__quality studio__quality--" + level;
            photo.quality = level;
        });
    }

    function loadPhoto(file) {
        return new Promise((resolve, reject) => {
            if (!/^image\/(png|jpeg|webp)$/.test(file.type)) { reject(new Error("Chỉ dùng ảnh PNG, JPG hoặc WEBP.")); return; }
            if (file.size > MAX_PHOTO_BYTES) { reject(new Error("Ảnh lớn hơn 30 MB. Hãy chọn ảnh nhỏ hơn.")); return; }
            const url = URL.createObjectURL(file);
            const image = new Image();
            image.decoding = "async";
            image.onload = () => {
                const width = image.naturalWidth;
                const height = image.naturalHeight;
                if (!width || !height || width * height > MAX_PHOTO_PIXELS) {
                    URL.revokeObjectURL(url);
                    reject(new Error("Kích thước ảnh không hợp lệ hoặc quá lớn (tối đa 60 triệu điểm ảnh)."));
                    return;
                }
                resolve({ image, url, width, height, zoom: 1, offsetX: 0, offsetY: 0, rotation: 0, name: file.name, blob: file });
            };
            image.onerror = () => { URL.revokeObjectURL(url); reject(new Error("Không đọc được ảnh này.")); };
            image.src = url;
        });
    }

    function bindCanvasDrag() {
        let drag = null;
        const toDesign = event => {
            const rect = ui.canvas.getBoundingClientRect();
            const k = session.previewScale;
            const px = (event.clientX - rect.left) * (ui.canvas.width / rect.width);
            const py = (event.clientY - rect.top) * (ui.canvas.height / rect.height);
            return { x: px / k - session.spec.bleed, y: py / k - session.spec.bleed, scale: (ui.canvas.width / rect.width) / k };
        };
        const hit = point => session.state.slots.find(slot =>
            point.x >= slot.box.x && point.x <= slot.box.x + slot.box.w && point.y >= slot.box.y && point.y <= slot.box.y + slot.box.h);
        ui.canvas.addEventListener("pointerdown", event => {
            if (!session || !session.previewScale) return;
            const point = toDesign(event);
            const slot = hit(point);
            if (!slot) return;
            const photo = session.state.photos[slot.key];
            if (!photo) {
                ui.fields.querySelector("#studio-photo-" + slot.key)?.click();
                return;
            }
            drag = { slot, photo, startX: point.x, startY: point.y, originX: photo.offsetX, originY: photo.offsetY };
            ui.canvas.setPointerCapture(event.pointerId);
            ui.canvas.classList.add("is-dragging");
        });
        ui.canvas.addEventListener("pointermove", event => {
            if (!session || !session.previewScale) return;
            const point = toDesign(event);
            if (!drag) {
                const slot = hit(point);
                ui.canvas.style.cursor = slot ? (session.state.photos[slot.key] ? "grab" : "pointer") : "default";
                return;
            }
            drag.photo.offsetX = drag.originX + (point.x - drag.startX);
            drag.photo.offsetY = drag.originY + (point.y - drag.startY);
            scheduleRender();
        });
        const stop = () => { drag = null; ui.canvas.classList.remove("is-dragging"); };
        ui.canvas.addEventListener("pointerup", stop);
        ui.canvas.addEventListener("pointercancel", stop);
    }

    function refreshAll() {
        const { product, spec, sizeText, side, productName } = session;
        ui.title.textContent = `${productName} · ${side === "back" ? "Mặt sau" : "Mặt trước"}`;
        ui.spec.textContent = `Quy cách ${sizeText}. Thành phẩm ${formatMm(spec.W)} × ${formatMm(spec.H)} mm, lề tràn ${formatMm(spec.bleed)} mm mỗi cạnh. File in ${spec.pixelWidth} × ${spec.pixelHeight} px, ${spec.dpi} dpi.`;
        ui.note.textContent = product.note || "";
        ui.rotateWrap.hidden = !product.rotatable;
        ui.rotate.checked = Boolean(session.state.rotated);
        renderThumbnails();
        renderPanel();
        scheduleRender();
    }

    function formatMm(value) { return Number.isInteger(value) ? String(value) : value.toFixed(1).replace(".", ","); }

    // ---------- Xuất file ----------

    let applyingInput = null;

    function downloadFallback(file) {
        const url = URL.createObjectURL(file);
        const link = document.createElement("a");
        link.href = url;
        link.download = file.name;
        document.body.append(link);
        link.click();
        link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 30000);
    }

    function canvasBlob(canvas, type, quality) {
        return new Promise(resolve => canvas.toBlob(resolve, type, quality));
    }

    function slug(text) {
        return String(text).normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/g, "d").replace(/Đ/g, "D")
            .toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "").slice(0, 40);
    }

    async function applyDesign() {
        const current = session;
        if (!current) return;
        const { data, state, spec, input } = current;
        const template = data.templates[state.templateId];
        const photoFields = template.fields.photos || [];
        const missing = photoFields.find(field => !state.photos[field.key]);
        if (missing) { showMessage(`Mẫu này cần ${missing.label.toLowerCase()}. Hãy chọn ảnh hoặc đổi sang mẫu khác.`, true); return; }
        const usesPhoto = photoFields.some(field => state.photos[field.key]);
        if (usesPhoto && !state.rights) { showMessage("Vui lòng xác nhận quyền sử dụng hình ảnh trước khi dùng thiết kế.", true); return; }
        const untouched = (template.fields.texts || []).filter(field => field.default && state.texts[field.key] === undefined);
        if (untouched.length && !current.confirmedDefaults) {
            current.confirmedDefaults = true;
            showMessage(`Bạn chưa đổi chữ mẫu ở: ${untouched.map(field => field.label).join(", ")}. Bấm "Dùng thiết kế này" lần nữa nếu vẫn muốn giữ.`, true);
            return;
        }
        if (usesPhoto && photoFields.some(field => state.photos[field.key] && state.photos[field.key].quality === "bad") && !current.confirmedQuality) {
            current.confirmedQuality = true;
            showMessage("Ảnh có độ nét thấp so với khổ in nên bản in sẽ bị mờ. Bấm lần nữa nếu vẫn muốn dùng.", true);
            return;
        }

        ui.apply.disabled = true;
        showMessage("Đang tạo file in đúng khổ...");
        try {
            await loadFonts(data);
            const canvas = document.createElement("canvas");
            canvas.width = spec.pixelWidth;
            canvas.height = spec.pixelHeight;
            const k = spec.dpi / 25.4;
            const exportState = Object.assign({}, state, { slots: [] });
            renderDesign(canvas.getContext("2d"), data, exportState, template, spec, k, { placeholder: false, guides: false });
            let blob = await canvasBlob(canvas, "image/png");
            let extension = "png";
            if (!blob || blob.size > MAX_UPLOAD_BYTES) {
                blob = await canvasBlob(canvas, "image/jpeg", 0.92);
                extension = "jpg";
                if (blob && blob.size > MAX_UPLOAD_BYTES) blob = await canvasBlob(canvas, "image/jpeg", 0.82);
            }
            if (!blob || blob.size > MAX_UPLOAD_BYTES) { showMessage("File in vượt 20 MB. Hãy thử ảnh khác hoặc giảm phóng to.", true); return; }
            const name = `ichigo-studio-${slug(current.productName)}-${state.templateId}-${current.side === "back" ? "mat-sau" : "mat-truoc"}.${extension}`;
            const file = new File([blob], name, { type: extension === "png" ? "image/png" : "image/jpeg", lastModified: Date.now() });
            const target = current.target;
            if (target.optionId) {
                await drafts.put({
                    optionId: Number(target.optionId), side: current.side, slug: target.slug, size: target.size,
                    productName: current.productName, templateId: state.templateId, rights: usesPhoto && state.rights,
                    usesPhoto, fileName: name, file, state: serializeState(state)
                });
            }
            if (input) {
                try {
                    const transfer = new DataTransfer();
                    transfer.items.add(file);
                    applyingInput = input;
                    input.files = transfer.files;
                } catch {
                    applyingInput = null;
                    downloadFallback(file);
                    showMessage("Trình duyệt này không cho gắn file tự động. File in đã được tải về máy, hãy chọn file đó ở ô tải thiết kế.", true);
                    return;
                }
                input.dataset.studio = "1";
                input.dataset.studioRights = usesPhoto ? "1" : "0";
                input.dataset.studioSize = String(target.size || "");
                inputStates.set(input, state);
                input.dispatchEvent(new Event("change", { bubbles: true }));
                applyingInput = null;
                updateLaunchLabel(input);
            }
            if (typeof target.onApplied === "function") target.onApplied(file);
            if (session === current) ui.dialog.close();
        } finally {
            ui.apply.disabled = false;
        }
    }

    // ---------- Mở studio ----------

    // target: { slug, size, side, name, optionId, input, templateId, onApplied }
    async function openStudio(target) {
        const data = await loadData();
        const product = data.products[target.slug];
        if (!product) return false;
        buildDialog();
        const side = target.side === "back" ? "back" : "front";
        let state = target.input ? inputStates.get(target.input) || null : null;
        if (!state && target.optionId) {
            const draft = await drafts.get(target.optionId, side);
            if (draft && draft.state) state = await deserializeState(draft.state);
        }
        if (!state) state = newState();
        const spec = buildSpec(product, target.size, state.rotated);
        if (!spec) return false;
        const valid = templatesFor(data, product, spec, side);
        if (!valid.length) return false;
        const wanted = target.templateId ? valid.find(entry => entry.id === target.templateId) : null;
        if (wanted && wanted.id !== state.templateId) applyTemplate(state, wanted.id, wanted.template);
        else if (!valid.some(entry => entry.id === state.templateId)) applyTemplate(state, valid[0].id, valid[0].template);
        session = {
            data, product, spec, state, side, target, input: target.input || null, view: "print", previewScale: 0,
            sizeText: target.size, productName: target.name || product.name || "Sản phẩm"
        };
        ui.tabs.forEach(tab => tab.setAttribute("aria-selected", String(tab.dataset.studioView === "print")));
        showMessage("Đang tải font chữ...");
        refreshAll();
        if (!ui.dialog.open) ui.dialog.showModal();
        await Promise.all([loadFonts(data), loadSamples(data)]);
        if (session && session.state === state) {
            showMessage("");
            renderThumbnails();
            scheduleRender();
        }
        return true;
    }

    // ---------- Kiểm tra file khách tự tải ----------

    const notify = (type, message, title) => {
        if (window.IchigoNotify) window.IchigoNotify.show({ type, message, title });
    };

    // Ước tính độ nét khi in của ảnh khách tự chọn (không phải file Studio xuất) theo khổ in của quy cách.
    // Trả về null nếu không đánh giá được (PDF, sản phẩm chưa có thông số, trình duyệt không đọc được ảnh).
    async function assessOwnFile(file, slug, sizeText) {
        if (!file || !/^image\/(png|jpeg)$/.test(file.type)) return null;
        const data = await loadData();
        const product = data.products[slug];
        const spec = product && buildSpec(product, sizeText, false);
        if (!spec) return null;
        let width = 0;
        let height = 0;
        try {
            const bitmap = await createImageBitmap(file);
            width = bitmap.width;
            height = bitmap.height;
            if (bitmap.close) bitmap.close();
        } catch { return null; }
        const mmW = spec.W + spec.bleed * 2;
        const mmH = spec.H + spec.bleed * 2;
        const [imgLong, imgShort] = width >= height ? [width, height] : [height, width];
        const [mmLong, mmShort] = mmW >= mmH ? [mmW, mmH] : [mmH, mmW];
        const dpi = Math.round(Math.min(imgLong / mmLong, imgShort / mmShort) * 25.4);
        return {
            width, height, dpi, target: spec.dpi,
            needLong: Math.round(mmLong / 25.4 * spec.dpi), needShort: Math.round(mmShort / 25.4 * spec.dpi),
            ratioOff: Math.abs((imgLong / imgShort) / (mmLong / mmShort) - 1) > 0.12,
            severe: dpi < spec.dpi * 0.5, mild: dpi < spec.dpi * 0.8
        };
    }

    // Ảnh quá nhỏ: hỏi khách bằng hộp xác nhận. Ảnh hơi nhỏ hoặc lệch tỉ lệ: chỉ cảnh báo.
    // Trả về true nếu giữ file, false nếu khách muốn chọn ảnh khác.
    async function reviewOwnFile(file, slug, sizeText, label) {
        const result = await assessOwnFile(file, slug, sizeText).catch(() => null);
        if (!result) return true;
        const size = `${result.width} × ${result.height} px`;
        const needed = result.height > result.width
            ? `${result.needShort} × ${result.needLong}` : `${result.needLong} × ${result.needShort}`;
        const advice = `Nên dùng ảnh từ ${needed} px trở lên.`;
        if (result.severe && window.IchigoNotify) {
            const keep = await window.IchigoNotify.confirm({
                title: "Ảnh này in ra sẽ bị mờ",
                message: [
                    `File ${label} (${size}) chỉ đạt khoảng ${result.dpi} dpi khi in khổ ${sizeText}, trong khi bản in đẹp cần khoảng ${result.target} dpi.`,
                    advice + " Nếu vẫn gửi, nhân viên có thể yêu cầu bạn đổi file trước khi báo giá.",
                ],
                cancelText: "Chọn ảnh khác",
                confirmText: "Vẫn dùng ảnh này"
            });
            if (keep) notify("warning", `Đã giữ file ${label} dù độ nét thấp (khoảng ${result.dpi} dpi). Nhân viên sẽ kiểm tra trước khi in.`);
            return keep;
        }
        const notes = [];
        if (result.mild) notes.push(`ảnh ${size} đạt khoảng ${result.dpi} dpi khi in khổ ${sizeText}, có thể hơi mờ khi nhìn gần`);
        if (result.ratioOff) notes.push("tỉ lệ ảnh khác khổ in nên phần thừa có thể bị cắt hoặc để trống");
        if (notes.length) {
            const text = notes.join("; ");
            notify("warning", text.charAt(0).toUpperCase() + text.slice(1) + ". " + (result.mild ? advice : ""), `Lưu ý file ${label}`);
        }
        return true;
    }

    // ---------- Gắn vào ô tải file ----------

    function containerTarget(container) {
        return {
            slug: container.dataset.studioSlug, size: container.dataset.studioSize,
            side: container.dataset.studioSide === "back" ? "back" : "front", name: container.dataset.studioName,
            optionId: Number(container.dataset.studioOption || 0) || null,
            input: container.querySelector("input[type=file]")
        };
    }

    function updateLaunchLabel(input) {
        const container = input.closest(CONTAINERS);
        const button = container && container.querySelector(".studio-launch");
        if (!button) return;
        const designed = input.dataset.studio === "1" && input.files && input.files.length > 0;
        button.textContent = designed ? "Sửa thiết kế mẫu" : "Thiết kế bằng mẫu";
        if (!designed) container.querySelector(".studio-draft-note")?.remove();
    }

    // Gắn bản thiết kế đã làm ở trang chi tiết vào ô tải file của checkout.
    async function attachDraft(container, input) {
        const target = containerTarget(container);
        if (!target.optionId || (input.files && input.files.length)) return;
        const draft = await drafts.get(target.optionId, target.side);
        if (!draft || !draft.file || (input.files && input.files.length)) return;
        try {
            const file = new File([draft.file], draft.fileName, { type: draft.file.type || "image/png" });
            const transfer = new DataTransfer();
            transfer.items.add(file);
            applyingInput = input;
            input.files = transfer.files;
        } catch {
            applyingInput = null;
            return;
        }
        input.dataset.studio = "1";
        input.dataset.studioRights = draft.rights ? "1" : "0";
        input.dispatchEvent(new Event("change", { bubbles: true }));
        applyingInput = null;
        updateLaunchLabel(input);
        if (!container.querySelector(".studio-draft-note")) {
            const note = el("p", "studio-draft-note", "Đã gắn thiết kế bạn làm ở trang sản phẩm. Bấm Sửa thiết kế mẫu nếu muốn chỉnh.");
            container.append(note);
        }
    }

    function attach(container) {
        if (container.dataset.studioReady) return;
        container.dataset.studioReady = "pending";
        loadData().then(data => {
            const product = data.products[container.dataset.studioSlug];
            const spec = product && buildSpec(product, container.dataset.studioSize, false);
            if (!spec || !templatesFor(data, product, spec, container.dataset.studioSide).length) return;
            const input = container.querySelector("input[type=file]");
            if (!input) return;
            const button = el("button", "studio-launch", "Thiết kế bằng mẫu");
            button.type = "button";
            button.setAttribute("aria-haspopup", "dialog");
            button.addEventListener("click", () => {
                openStudio(containerTarget(container)).catch(() => { button.textContent = "Chưa mở được, bấm thử lại"; });
            });
            const anchor = container.querySelector(".checkout-design-file__picker, .cart-upload-choice") || input;
            anchor.insertAdjacentElement("afterend", button);
            input.addEventListener("change", event => {
                if (applyingInput === input || input.dataset.studioReviewed === "1") {
                    delete input.dataset.studioReviewed;
                    return;
                }
                // Khách tự chọn file khác: bỏ đánh dấu file tạo bằng studio.
                delete input.dataset.studio;
                delete input.dataset.studioRights;
                updateLaunchLabel(input);
                const file = input.files && input.files[0];
                if (!file || !/^image\/(png|jpeg)$/.test(file.type)) return;
                // Giỏ hàng tải file ngay khi chọn: giữ lại sự kiện cho tới khi kiểm tra xong độ nét.
                const autoUpload = Boolean(input.form && input.form.classList.contains("cart-upload-form"));
                if (autoUpload) event.stopPropagation();
                const label = container.dataset.studioSide === "back" ? "mặt sau" : "mặt trước";
                reviewOwnFile(file, container.dataset.studioSlug, container.dataset.studioSize, label).then(keep => {
                    if (!keep) {
                        input.value = "";
                        input.click();
                        return;
                    }
                    if (autoUpload && input.isConnected) {
                        input.dataset.studioReviewed = "1";
                        input.dispatchEvent(new Event("change", { bubbles: true }));
                    }
                });
            });
            container.dataset.studioReady = "true";
            attachDraft(container, input).catch(() => undefined);
        }).catch(() => { delete container.dataset.studioReady; });
    }

    // Nút "Bỏ tệp" của checkout xóa file mà không phát sự kiện change. Bỏ tệp cũng xóa bản thiết kế đã lưu.
    document.addEventListener("click", event => {
        const button = event.target instanceof Element ? event.target.closest(".checkout-design-file__remove") : null;
        if (!button) return;
        const container = button.closest(".checkout-design-file");
        const input = container?.querySelector("input[type=file]");
        if (!input) return;
        const wasStudio = input.dataset.studio === "1";
        window.setTimeout(() => {
            if (input.files && input.files.length) return;
            delete input.dataset.studio;
            delete input.dataset.studioRights;
            inputStates.delete(input);
            updateLaunchLabel(input);
            const target = containerTarget(container);
            if (wasStudio && target.optionId) drafts.remove(target.optionId, target.side);
        }, 0);
    });

    // ---------- Trang chi tiết sản phẩm ----------

    let detailController = null;

    // Trang chi tiết: Studio điền thẳng vào ô "Thiết kế của bạn" của form Thêm vào giỏ (frontFile, backFile).
    // File in được tải lên cùng lúc thêm vào giỏ, nên mỗi lần thêm là một dòng giỏ với thiết kế riêng.
    // Bản nháp IndexedDB chỉ dùng cho khách chưa đăng nhập, để khôi phục thiết kế sau bước đăng nhập (designsLost=1).
    function setupDetail(node) {
        loadData().then(data => {
            const product = data.products[node.dataset.studioProduct];
            const select = document.getElementById(node.dataset.studioSelect || "");
            const form = select && select.form;
            const inputs = form
                ? { front: form.querySelector("input[name=frontFile]"), back: form.querySelector("input[name=backFile]") }
                : {};
            if (!product || !select || !inputs.front) return;
            const guest = node.dataset.studioGuest === "true";
            const formStatus = form.querySelector("[data-design-status]");
            const loginNote = form.querySelector(".pd-design-login-note");
            node.hidden = false;
            node.replaceChildren();
            const head = el("div", "pd-studio__head");
            head.append(el("strong", "", "Chưa có file thiết kế?"),
                el("span", "", "Thiết kế ngay bằng mẫu có sẵn. File in được gắn vào ô Thiết kế của bạn ở trên và tải lên khi bạn bấm Thêm vào giỏ hàng. Muốn nhiều thiết kế khác nhau, hãy thêm vào giỏ từng lần."));
            const actions = el("div", "pd-studio__actions");
            const status = el("p", "pd-studio__status");
            status.setAttribute("role", "status");
            status.setAttribute("aria-live", "polite");
            const thumbs = el("div", "pd-studio__thumbs");
            node.append(head, actions, thumbs, status);
            let pending = node.dataset.studioTemplate || "";
            let urls = [];
            const sideName = side => side === "back" ? "mặt sau" : "mặt trước";
            // Sự kiện quan trọng: toast nổi để khách thấy ngay, kèm một dòng trạng thái ngắn ngay dưới ô file.
            const announce = (text, warn, title) => {
                status.textContent = text;
                status.classList.toggle("is-warning", Boolean(warn));
                if (formStatus) {
                    formStatus.textContent = text;
                    formStatus.classList.add("is-studio-notice");
                    formStatus.classList.toggle("is-warning", Boolean(warn));
                }
                notify(warn ? "warning" : "success", text, title);
            };
            const designed = input => Boolean(input && input.dataset.studio === "1" && input.files && input.files.length);

            const selected = () => {
                const option = select.selectedOptions[0];
                const optionId = Number(select.value || 0);
                if (!option || !optionId) return null;
                return { optionId, size: option.dataset.size || "", sides: Number(option.dataset.sides || 1) };
            };

            const askOption = () => {
                status.textContent = pending && data.templates[pending]
                    ? `Chọn quy cách in để bắt đầu với mẫu ${data.templates[pending].name}.`
                    : "Chọn quy cách in để bắt đầu thiết kế.";
            };

            const launch = (side, templateId) => {
                const current = selected();
                if (!current) {
                    if (templateId) pending = templateId;
                    askOption();
                    select.focus();
                    return;
                }
                if (side === "back" && current.sides !== 2) side = "front";
                openStudio({
                    slug: node.dataset.studioProduct, size: current.size, side, name: node.dataset.studioName,
                    optionId: guest ? current.optionId : null, input: inputs[side], templateId,
                    onApplied: () => {
                        refresh();
                        notify("success", `Đã gắn thiết kế ${sideName(side)} vào ô Thiết kế của bạn. Bấm Thêm vào giỏ hàng để tải lên.`, "Đã tạo file in");
                    }
                }).then(opened => {
                    if (!opened) status.textContent = "Quy cách này chưa có mẫu thiết kế phù hợp.";
                }).catch(() => { status.textContent = "Chưa mở được Ichigo Studio. Vui lòng thử lại."; });
            };

            function clearStudioFile(input) {
                input.value = "";
                delete input.dataset.studio;
                delete input.dataset.studioRights;
                delete input.dataset.studioSize;
                inputStates.delete(input);
                input.dispatchEvent(new Event("change", { bubbles: true }));
            }

            function refresh() {
                urls.forEach(url => URL.revokeObjectURL(url));
                urls = [];
                actions.replaceChildren();
                thumbs.replaceChildren();
                status.classList.remove("is-warning");
                const current = selected();
                if (!current) { askOption(); return; }
                const spec = buildSpec(product, current.size, false);
                if (!spec || !templatesFor(data, product, spec, "front").length) {
                    status.textContent = "Quy cách này chưa có mẫu thiết kế, bạn có thể chọn file riêng ở ô Thiết kế của bạn.";
                    return;
                }
                const sides = current.sides === 2 ? ["front", "back"] : ["front"];
                const done = [];
                for (const side of sides) {
                    const has = designed(inputs[side]);
                    const label = sides.length === 1
                        ? (has ? "Sửa thiết kế mẫu" : "Thiết kế bằng mẫu")
                        : (has ? `Sửa thiết kế ${sideName(side)}` : `Thiết kế ${sideName(side)} bằng mẫu`);
                    const button = el("button", "studio-launch", label);
                    button.type = "button";
                    button.setAttribute("aria-haspopup", "dialog");
                    button.addEventListener("click", () => launch(side, null));
                    actions.append(button);
                    if (has) {
                        const url = URL.createObjectURL(inputs[side].files[0]);
                        urls.push(url);
                        const figure = el("figure", "pd-studio__thumb");
                        const image = el("img");
                        image.src = url;
                        image.alt = `Thiết kế ${sideName(side)} đã gắn`;
                        figure.append(image, el("figcaption", "", sides.length === 1 ? "Đã gắn" : `Đã gắn ${sideName(side)}`));
                        thumbs.append(figure);
                        done.push(sideName(side));
                    }
                }
                status.textContent = done.length
                    ? `Đã gắn thiết kế ${done.join(" và ")}. Bấm Thêm vào giỏ hàng để tải lên cùng sản phẩm.`
                    : "";
                if (pending) {
                    const templateId = pending;
                    pending = "";
                    const url = new URL(window.location.href);
                    if (url.searchParams.has("mau")) {
                        url.searchParams.delete("mau");
                        window.history.replaceState(null, "", url.pathname + url.search + url.hash);
                    }
                    launch("front", templateId);
                }
            }

            // Khách tự chọn file khác: file đó không còn là thiết kế mẫu, và được kiểm tra độ nét theo khổ in.
            for (const [side, input] of Object.entries(inputs)) {
                if (!input) continue;
                input.addEventListener("change", () => {
                    if (applyingInput === input) return;
                    formStatus?.classList.remove("is-studio-notice", "is-warning");
                    if (!(input.files && input.files.length) || input.dataset.studio === "1") {
                        delete input.dataset.studio;
                        delete input.dataset.studioRights;
                        delete input.dataset.studioSize;
                        inputStates.delete(input);
                    }
                    refresh();
                    const current = selected();
                    const file = input.files && input.files[0];
                    if (!current || !file) return;
                    reviewOwnFile(file, node.dataset.studioProduct, current.size, sideName(side)).then(keep => {
                        if (keep) return;
                        input.value = "";
                        input.dispatchEvent(new Event("change", { bubbles: true }));
                        input.click();
                    });
                });
            }

            // Đổi sang quy cách khác khổ thì file in đã xuất không còn đúng kích thước, phải bỏ.
            select.addEventListener("change", () => {
                const current = selected();
                let cleared = false;
                for (const side of ["front", "back"]) {
                    const input = inputs[side];
                    if (!designed(input)) continue;
                    if (!current || input.dataset.studioSize !== current.size || (side === "back" && current.sides !== 2)) {
                        clearStudioFile(input);
                        cleared = true;
                    }
                }
                refresh();
                if (cleared) announce("Đã bỏ thiết kế mẫu vì quy cách mới có khổ in khác. Bấm Thiết kế bằng mẫu để làm lại theo khổ mới.", true);
            });

            // Sau khi đăng nhập (designsLost=1): khôi phục thiết kế mẫu đã làm khi chưa đăng nhập, rồi xóa bản nháp.
            async function restoreAfterLogin() {
                const current = selected();
                if (!current || new URLSearchParams(window.location.search).get("designsLost") !== "1") return;
                const restored = [];
                for (const side of current.sides === 2 ? ["front", "back"] : ["front"]) {
                    const input = inputs[side];
                    const draft = await drafts.get(current.optionId, side);
                    if (!input || !draft || !draft.file || (input.files && input.files.length)) continue;
                    try {
                        const transfer = new DataTransfer();
                        transfer.items.add(new File([draft.file], draft.fileName, { type: draft.file.type || "image/png" }));
                        applyingInput = input;
                        input.files = transfer.files;
                    } catch {
                        applyingInput = null;
                        continue;
                    }
                    input.dataset.studio = "1";
                    input.dataset.studioRights = draft.rights ? "1" : "0";
                    input.dataset.studioSize = String(draft.size || current.size);
                    if (draft.state) inputStates.set(input, await deserializeState(draft.state));
                    input.dispatchEvent(new Event("change", { bubbles: true }));
                    applyingInput = null;
                    drafts.remove(current.optionId, side);
                    restored.push(sideName(side));
                }
                refresh();
                if (restored.length) {
                    if (loginNote) loginNote.hidden = true;
                    announce(`Đã khôi phục thiết kế ${restored.join(" và ")} bạn làm trước khi đăng nhập. Bấm Thêm vào giỏ hàng để tải lên.`, false);
                    form.scrollIntoView({ behavior: "smooth", block: "center" });
                }
            }

            detailController = { launch: templateId => launch("front", templateId) };
            refresh();
            restoreAfterLogin().catch(() => undefined);
        }).catch(() => undefined);
    }

    // ---------- Bộ sưu tập mẫu trên trang chi tiết sản phẩm ----------

    function renderGallery(node) {
        loadData().then(async data => {
            const product = data.products[node.dataset.studioGallery];
            if (!product) return;
            const spec = buildSpec(product, node.dataset.studioSize, false);
            if (!spec) return;
            const list = templatesFor(data, product, spec, "front");
            if (!list.length) return;
            await Promise.all([loadFonts(data), loadSamples(data)]);
            const grid = el("div", "studio-gallery__grid");
            for (const entry of list) {
                const button = el("button", "studio-gallery__item");
                button.type = "button";
                button.setAttribute("aria-label", `Thiết kế với mẫu ${entry.template.name}`);
                const canvas = el("canvas", "studio-gallery__canvas");
                const totalW = spec.W + spec.bleed * 2;
                const totalH = spec.H + spec.bleed * 2;
                const k = Math.min(320 / totalW, 220 / totalH);
                canvas.width = Math.round(totalW * k);
                canvas.height = Math.round(totalH * k);
                const preview = newState();
                Object.assign(preview, defaultsFor(entry.template));
                renderDesign(canvas.getContext("2d"), data, preview, entry.template, spec, k,
                    { placeholder: true, guides: false, sample: true, sampleSeed: hashText(entry.id) });
                button.append(canvas, el("span", "studio-gallery__name", entry.template.name));
                button.addEventListener("click", () => {
                    if (detailController) detailController.launch(entry.id);
                });
                grid.append(button);
            }
            node.append(grid);
            node.hidden = false;
        }).catch(() => undefined);
    }

    // ---------- Trang Studio ----------

    function setupStudioPage(root) {
        loadData().then(async data => {
            await Promise.all([loadFonts(data), loadSamples(data)]);
            let available = [];
            try { available = JSON.parse(root.dataset.studioProducts || "[]"); } catch { available = []; }
            const links = new Map(available.filter(item => data.products[item.slug]).map(item => [item.slug, item]));
            const total = root.querySelector("[data-studio-total]");
            if (total) total.textContent = String(Object.keys(data.templates).length);
            const chips = root.querySelector("[data-studio-styles]");
            const productFilter = root.querySelector("[data-studio-filter-product]");
            const grid = root.querySelector("[data-studio-grid]");
            const count = root.querySelector("[data-studio-count]");
            const collection = root.querySelector("#studio-collection");
            const params = new URLSearchParams(window.location.search);
            const filter = { style: params.get("phong-cach") || "", product: params.get("san-pham") || "" };
            const styleName = id => (data.styles.find(style => style.id === id) || {}).name || "";
            const darkStyles = new Set(["y3k", "concert", "classic"]);

            const chipButton = (id, label) => {
                const button = el("button", "studio-chip", label);
                button.type = "button";
                button.dataset.style = id;
                button.addEventListener("click", () => { filter.style = id; update(); });
                return button;
            };
            chips.replaceChildren(chipButton("", "Tất cả"), ...data.styles.map(style => chipButton(style.id, style.name)));
            const all = el("option", "", "Tất cả sản phẩm");
            all.value = "";
            productFilter.replaceChildren(all, ...[...links.values()].map(item => {
                const option = el("option", "", item.name);
                option.value = item.slug;
                return option;
            }));
            productFilter.addEventListener("change", () => { filter.product = productFilter.value; update(); });
            root.querySelectorAll("[data-studio-pick-style]").forEach(tile => tile.addEventListener("click", event => {
                event.preventDefault();
                filter.style = tile.dataset.studioPickStyle;
                update();
                collection?.scrollIntoView({ behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth" });
            }));

            const renderQueue = new IntersectionObserver(entries => {
                for (const entry of entries) {
                    if (!entry.isIntersecting) continue;
                    renderQueue.unobserve(entry.target);
                    entry.target.studioRender?.();
                }
            }, { rootMargin: "400px" });

            function productsFor(templateId) {
                return [...links.keys()].filter(slugValue => {
                    const product = data.products[slugValue];
                    if (!product.templates.includes(templateId)) return false;
                    const spec = buildSpec(product, product.defaultSize, false);
                    return spec && layoutFor(data.templates[templateId], spec);
                });
            }

            const CANVAS = { wide: [1000, 470], tall: [520, 980], square: [640, 640], feature: [980, 980] };

            function card(templateId, template, productSlug, supported, index) {
                const product = data.products[productSlug];
                const spec = buildSpec(product, product.defaultSize, false);
                const orientation = orientationOf(spec);
                let shape = orientation === "landscape" ? "wide" : orientation === "portrait" ? "tall" : "square";
                if (index % 7 === 0 && shape !== "wide") shape = "feature";
                const article = el("article", `studio-card studio-card--${shape}`);
                article.dataset.style = template.style || "";
                if (darkStyles.has(template.style)) article.classList.add("is-dark");

                const media = el("div", "studio-card__media");
                const mockup = el("canvas", "studio-card__mockup");
                [mockup.width, mockup.height] = CANVAS[shape];
                mockup.setAttribute("role", "img");
                mockup.setAttribute("aria-label", `Mẫu ${template.name} trên ${product.name}`);
                const print = el("canvas", "studio-card__print");
                print.setAttribute("aria-hidden", "true");
                media.append(mockup, print);
                media.studioRender = () => {
                    const preview = newState();
                    Object.assign(preview, defaultsFor(template));
                    const seed = index + 1;
                    renderMockup(mockup, data, preview, template, spec,
                        { caption: false, background: false, sample: true, sampleSeed: seed, scale: shape === "wide" ? 1.12 : 1.02 });
                    const totalW = spec.W + spec.bleed * 2;
                    const totalH = spec.H + spec.bleed * 2;
                    const k = Math.min(mockup.width * 0.8 / totalW, mockup.height * 0.8 / totalH);
                    print.width = Math.round(totalW * k);
                    print.height = Math.round(totalH * k);
                    renderDesign(print.getContext("2d"), data, preview, template, spec, k,
                        { placeholder: true, guides: false, sample: true, sampleSeed: seed });
                };
                renderQueue.observe(media);

                const number = el("span", "studio-card__no", String(index + 1).padStart(2, "0"));
                const info = el("div", "studio-card__info");
                const names = supported.map(slugValue => links.get(slugValue).name);
                const meta = names.length > 2 ? `${names.slice(0, 2).join(", ")} và ${names.length - 2} sản phẩm khác` : names.join(", ");
                info.append(el("h3", "", template.name), el("p", "studio-card__meta", meta));
                article.append(el("span", "studio-card__tag", styleName(template.style)));
                const actions = el("div", "studio-card__actions");
                if (filter.product || supported.length === 1) {
                    const linkTarget = links.get(filter.product || supported[0]);
                    const link = el("a", "studio-card__cta", "Dùng mẫu này");
                    link.href = `${linkTarget.url}?mau=${encodeURIComponent(templateId)}`;
                    link.setAttribute("aria-label", `Dùng mẫu ${template.name} cho ${linkTarget.name}`);
                    actions.append(link);
                } else {
                    const details = el("details", "studio-card__choose");
                    const summary = el("summary", "studio-card__cta", "Dùng mẫu này");
                    const list = el("div", "studio-card__products");
                    list.append(el("span", "", "In mẫu này lên"));
                    for (const slugValue of supported) {
                        const item = links.get(slugValue);
                        const link = el("a", "", item.name);
                        link.href = `${item.url}?mau=${encodeURIComponent(templateId)}`;
                        list.append(link);
                    }
                    details.append(summary, list);
                    actions.append(details);
                }
                const foot = el("div", "studio-card__foot");
                foot.append(info, actions);
                article.append(media, number, foot);
                return article;
            }

            function update() {
                chips.querySelectorAll(".studio-chip").forEach(button =>
                    button.setAttribute("aria-pressed", String(button.dataset.style === filter.style)));
                root.querySelectorAll("[data-studio-pick-style]").forEach(tile =>
                    tile.classList.toggle("is-active", tile.dataset.studioPickStyle === filter.style));
                if (!links.has(filter.product)) filter.product = "";
                productFilter.value = filter.product;
                const query = new URLSearchParams();
                if (filter.style) query.set("phong-cach", filter.style);
                if (filter.product) query.set("san-pham", filter.product);
                const search = query.toString();
                window.history.replaceState(null, "", window.location.pathname + (search ? "?" + search : "") + window.location.hash);
                grid.replaceChildren();
                let shown = 0;
                for (const [templateId, template] of Object.entries(data.templates)) {
                    if (filter.style && template.style !== filter.style) continue;
                    const supported = productsFor(templateId);
                    if (!supported.length) continue;
                    if (filter.product && !supported.includes(filter.product)) continue;
                    const display = filter.product || (supported.includes(template.showcase) ? template.showcase : supported[0]);
                    grid.append(card(templateId, template, display, supported, shown));
                    shown++;
                }
                count.textContent = shown ? `${shown} mẫu${filter.style ? " " + styleName(filter.style) : ""}` : "Chưa có mẫu phù hợp với bộ lọc này.";
            }

            update();
            root.classList.add("is-ready");
        }).catch(() => {
            const grid = root.querySelector("[data-studio-grid]");
            if (grid) grid.textContent = "Chưa tải được bộ sưu tập mẫu. Vui lòng tải lại trang.";
        });
    }

    function scan(root) {
        root.querySelectorAll(CONTAINERS).forEach(attach);
        root.querySelectorAll("[data-studio-gallery]").forEach(node => {
            if (node.dataset.studioGalleryReady) return;
            node.dataset.studioGalleryReady = "true";
            renderGallery(node);
        });
        root.querySelectorAll("[data-studio-product]").forEach(node => {
            if (node.dataset.studioDetailReady) return;
            node.dataset.studioDetailReady = "true";
            setupDetail(node);
        });
        root.querySelectorAll("[data-studio-page]").forEach(node => {
            if (node.dataset.studioPageReady) return;
            node.dataset.studioPageReady = "true";
            setupStudioPage(node);
        });
    }

    function start() {
        scan(document);
        drafts.cleanup();
        new MutationObserver(mutations => {
            for (const mutation of mutations) {
                for (const node of mutation.addedNodes) {
                    if (!(node instanceof Element)) continue;
                    if (node.matches(CONTAINERS)) attach(node);
                    scan(node);
                }
            }
        }).observe(document.body, { childList: true, subtree: true });
    }

    window.IchigoStudio = {
        wasDesigned: input => input.dataset.studio === "1",
        confirmedRights: input => input.dataset.studioRights === "1",
        // Bản nháp theo quy cách và mặt in: drafts.get(optionId, "front" | "back") trả { file, fileName, rights, size, state, ... }.
        drafts: { get: drafts.get, remove: drafts.remove }
    };

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", start);
    else start();
})();
