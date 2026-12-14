(() => {
    const root = document.querySelector("[data-live-chat]");
    if (!root) return;

    const find = name => root.querySelector("[data-chat-" + name + "]");
    const staff = root.dataset.liveChat === "staff";
    const api = root.dataset.api;
    const history = find("messages");
    const input = find("input");
    const fileInput = find("file");
    const panel = find("panel");
    const feedback = find("feedback");
    const time = new Intl.DateTimeFormat("vi-VN", {
        timeZone: "Asia/Ho_Chi_Minh", day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit"
    });
    let session, token, thread, selected, pending;
    let product = { slug: root.dataset.initialProduct || "", name: root.dataset.initialName || "" };
    let cursor = 0;
    let lastCustomer = 0;
    let shown = staff;
    let busy = false;
    let syncing = false;
    let queued = false;
    let identityCheck = true;
    let restarting = false;
    let opener;
    let lastSync = 0;
    let filter = "open";
    let inboxItems = [];

    const connection = window.signalR
        ? new window.signalR.HubConnectionBuilder().withUrl(root.dataset.hub)
            .withAutomaticReconnect([0, 1000, 3000, 6000, 10000]).build()
        : null;
    const showStatus = message => { find("connection").textContent = message; };
    const notice = message => {
        feedback.hidden = !message;
        feedback.textContent = message || "";
    };
    const labelFor = item => item.isGuest ? "Khách vãng lai #" + item.id : (item.customerName || "Khách có tài khoản") + " #" + item.id;
    const describeProduct = (name, option) => option ? name + " (" + option + ")" : name;

    // Staff replies the customer has already seen, kept per browser so the launch button can show new replies.
    const seenKey = "ichigo-chat-seen";
    let seen = 0;
    let watching = !staff;
    try { seen = Number(window.localStorage.getItem(seenKey)) || 0; } catch { }
    function markSeen(id) {
        if (id <= seen) return;
        seen = id;
        try { window.localStorage.setItem(seenKey, String(id)); } catch { }
    }
    function showBadge(count) {
        const badge = find("badge");
        if (!badge) return;
        badge.hidden = !count;
        badge.textContent = count > 9 ? "9+" : String(count || "");
        find("open").setAttribute("aria-label", count ? "Chat với nhân viên, " + count + " tin nhắn mới" : "Chat với nhân viên");
    }
    async function checkUnread() {
        if (staff || shown || !watching || document.visibilityState !== "visible") return;
        try {
            const result = await request("/unread?after=" + seen);
            watching = result.hasConversation;
            showBadge(result.count);
        } catch { }
    }

    async function request(path, method = "GET", payload) {
        const multipart = payload instanceof FormData;
        const headers = method === "POST" ? {
            RequestVerificationToken: token,
            "X-Chat-Session": session,
            ...(payload && !multipart ? { "Content-Type": "application/json" } : {})
        } : {};
        const response = await fetch(api + path, {
            method, headers, cache: "no-store", credentials: "same-origin",
            signal: AbortSignal.timeout(multipart ? 25000 : 12000),
            body: multipart ? payload : payload ? JSON.stringify(payload) : undefined
        });
        const data = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
        if (!response.ok || !data) {
            const error = new Error(data?.error || (response.status === 413 ? "Ảnh vượt giới hạn 5 MB." : "Chưa kết nối được. Vui lòng thử lại."));
            error.status = response.redirected ? 401 : response.status;
            throw error;
        }
        return data;
    }

    function clearThread() {
        thread = null;
        cursor = 0;
        lastCustomer = 0;
        history.replaceChildren();
        pending = null;
        input.value = "";
        fileInput.value = "";
        notice("");
        if (staff) renderCustomer(undefined);
    }

    // Staff side: who is writing, and their latest orders, so an order question needs no lookup elsewhere.
    function renderCustomer(customer) {
        const card = find("customer");
        if (!card) return;
        card.hidden = customer === undefined;
        if (customer === undefined) return;
        find("customer-name").textContent = customer ? customer.name : "Khách vãng lai";
        find("customer-contact").textContent = customer
            ? [customer.email, customer.phoneNumber].filter(Boolean).join(", ")
            : "chưa đăng nhập, chưa có thông tin liên hệ";
        find("customer-orders").textContent = !customer ? ""
            : customer.orders.length ? "Đơn gần đây: " + customer.orders.map(order => order.orderCode + " (" + order.status + ")").join("; ")
            : "Chưa có đơn hàng.";
    }

    // Customer side: show "Nhân viên đã xem" under the customer's latest message once staff read it.
    function renderSeen() {
        if (staff) return;
        history.querySelector(".chat-seen")?.remove();
        if (!thread || !lastCustomer || thread.readThrough < lastCustomer) return;
        const line = history.querySelector('[data-message-id="' + lastCustomer + '"]');
        if (!line) return;
        const mark = document.createElement("small");
        mark.className = "chat-seen";
        mark.textContent = "Nhân viên đã xem";
        line.append(mark);
    }

    function setSession(next, nextToken) {
        const switched = !!session && session !== next;
        session = next;
        token = nextToken;
        if (switched) {
            clearThread();
            selected = null;
            if (connection) void restartConnection();
        }
        return switched;
    }

    function updateControls() {
        const canSend = !!session && !identityCheck && (!staff || (thread?.assignedToMe && !thread.isResolved));
        input.disabled = !canSend;
        input.readOnly = !!pending;
        const canAttach = canSend && !busy && !pending;
        fileInput.disabled = find("attach").disabled = find("remove").disabled = !canAttach;
        const image = fileInput.files[0];
        find("filename").textContent = image?.name || "";
        find("filename").hidden = find("remove").hidden = !image;
        find("send").disabled = !canSend || busy || !!pending;
        find("send").textContent = busy ? "Đang gửi…" : "Gửi";
        find("retry").hidden = !pending || busy || !canSend;
        history.style.visibility = identityCheck ? "hidden" : "";
        if (!staff) {
            const context = find("context");
            context.hidden = !product.name;
            context.textContent = product.name ? "Đang hỏi về " + describeProduct(product.name, product.optionLabel) : "";
            const empty = find("empty");
            empty.hidden = history.childElementCount !== 0 || identityCheck;
            const state = find("state");
            state.hidden = !thread || identityCheck;
            state.textContent = !thread ? "" : thread.isResolved
                ? "Nhân viên đã đánh dấu câu hỏi này là đã xong. Bạn vẫn có thể nhắn tiếp tại đây."
                : thread.isAssigned ? "Nhân viên đã nhận câu hỏi của bạn và sẽ trả lời tại đây."
                : "Đang chờ nhân viên nhận câu hỏi. Tin nhắn của bạn đã được lưu.";
            return;
        }
        find("claim").hidden = !thread || thread.isAssigned || thread.isResolved || identityCheck;
        find("resolve").hidden = !thread?.assignedToMe || thread.isResolved || identityCheck;
        find("release").hidden = !thread?.assignedToMe || thread.isResolved || identityCheck;
        const context = find("context");
        context.hidden = !thread?.productName || identityCheck;
        context.textContent = thread?.productName ? "Sản phẩm được hỏi: " + describeProduct(thread.productName, thread.productOptionLabel) : "";
        find("assignment").textContent = !thread || identityCheck ? "" : thread.isResolved ? "Đã giải quyết"
            : thread.assignedToMe ? "Bạn đang phụ trách" : thread.isAssigned ? "Nhân viên khác đang phụ trách" : "Chưa có người nhận";
        find("inbox").style.visibility = identityCheck ? "hidden" : "";
        if (!selected || identityCheck) find("title").textContent = "Chọn hội thoại";
    }

    function append(messages) {
        const pinToBottom = history.scrollHeight - history.scrollTop - history.clientHeight < 90;
        for (const message of messages) {
            if (message.id <= cursor) continue;
            const line = document.createElement("li");
            line.className = "chat-line" + (message.fromStaff === staff ? " chat-line--mine" : "");
            line.dataset.messageId = message.id;
            const header = document.createElement("small");
            header.textContent = (message.fromStaff ? "Nhân viên" : staff ? "Khách" : "Bạn") + ", " + time.format(new Date(message.sentAt));
            const body = document.createElement("p");
            body.textContent = message.body;
            if (message.productName) {
                const context = document.createElement("small");
                context.textContent = "Hỏi về " + describeProduct(message.productName, message.productOptionLabel);
                line.append(context);
            }
            line.append(header, body);
            if (message.hasImage) {
                const link = document.createElement("a");
                link.href = api + (staff ? "/Image/" : "/image/") + message.id;
                link.target = "_blank";
                link.rel = "noopener";
                link.className = "chat-message-image";
                link.setAttribute("aria-label", "Mở ảnh đính kèm trong tab mới");
                const photo = document.createElement("img");
                photo.src = link.href;
                photo.alt = "Ảnh đính kèm trong tin nhắn";
                if (pinToBottom) photo.addEventListener("load", () => { history.scrollTop = history.scrollHeight; }, { once: true });
                link.append(photo);
                line.append(link);
            }
            history.append(line);
            cursor = message.id;
            if (!message.fromStaff) lastCustomer = message.id;
            else if (!staff) markSeen(message.id);
        }
        if (pinToBottom || messages.length && history.childElementCount === messages.length)
            history.scrollTop = history.scrollHeight;
    }

    const matches = item => filter === "waiting" ? !item.isResolved && !item.isAssigned
        : filter === "mine" ? item.assignedToMe && !item.isResolved
        : filter === "resolved" ? item.isResolved : !item.isResolved;

    function renderInbox(all) {
        inboxItems = all;
        const counts = { waiting: 0, mine: 0, open: 0 };
        let unread = 0;
        for (const item of all) {
            if (item.isResolved) continue;
            counts.open++;
            if (!item.isAssigned) counts.waiting++;
            if (item.assignedToMe) counts.mine++;
            unread += item.unread;
        }
        for (const [key, value] of Object.entries(counts)) {
            const badge = root.querySelector('[data-count="' + key + '"]');
            if (badge) badge.textContent = value ? "(" + value + ")" : "";
        }
        document.title = (unread ? "(" + unread + ") " : "") + document.title.replace(/^\(\d+\)\s/, "");
        const items = all.filter(matches);
        const list = find("inbox");
        find("inbox-empty").hidden = items.length > 0;
        const existing = new Map([...list.children].map(row => [Number(row.firstElementChild.dataset.threadId), row]));
        for (const item of items) {
            let row = existing.get(item.id);
            if (!row) {
                row = document.createElement("li");
                const button = document.createElement("button");
                button.type = "button";
                button.dataset.threadId = item.id;
                button.append(document.createElement("strong"), document.createElement("small"), document.createElement("small"));
                row.append(button);
            }
            const button = row.firstElementChild;
            button.setAttribute("aria-current", String(item.id === selected));
            const [name, summary, status] = button.children;
            name.textContent = labelFor(item) + (item.unread ? " (" + item.unread + " chưa đọc)" : "");
            name.classList.toggle("chat-unread", item.unread > 0);
            summary.textContent = (item.lastMessage || "").slice(0, 120);
            status.textContent = time.format(new Date(item.updatedAt)) + ", " + (item.isResolved ? "Đã giải quyết"
                : item.assignedToMe ? "Bạn phụ trách" : item.isAssigned ? "Đã có người nhận" : "Chờ nhận");
            list.append(row);
            existing.delete(item.id);
            if (item.id === selected) find("title").textContent = labelFor(item);
        }
        for (const row of existing.values()) row.remove();
    }

    async function syncCustomer() {
        let page;
        do {
            const after = cursor;
            const result = await request("/state?after=" + after);
            page = result.page;
            if (setSession(page.session, result.token) && after) {
                queued = true;
                return;
            }
            thread = page.thread;
            append(page.messages);
        } while (page.hasMore);
        renderSeen();
    }

    async function syncStaff() {
        const list = await request("/List");
        setSession(list.session, list.token);
        renderInbox(list.threads);
        if (!selected) return;
        const id = selected;
        let page;
        do {
            const after = cursor;
            page = await request("/Thread/" + id + "?after=" + after);
            if (selected !== id || page.session !== session) {
                queued = true;
                return;
            }
            thread = page.thread;
            if (after === 0) renderCustomer(page.customer || null);
            append(page.messages);
        } while (page.hasMore);
        if (document.visibilityState === "visible" && lastCustomer > thread.readThrough) {
            await request("/Read/" + id + "?through=" + lastCustomer, "POST");
        }
    }

    async function refresh() {
        if (!shown) return;
        queued = true;
        if (syncing) return;
        syncing = true;
        try {
            while (queued && shown) {
                queued = false;
                if (staff) await syncStaff();
                else await syncCustomer();
                if (!queued) identityCheck = false;
                updateControls();
            }
            lastSync = Date.now();
            void connect();
        } catch (error) {
            if (error.status === 401 || error.status === 403) {
                clearThread();
                session = undefined;
                selected = null;
                identityCheck = true;
                showStatus("Vui lòng tải lại trang để tiếp tục trò chuyện.");
            } else {
                showStatus("Mất kết nối. Tin nhắn mới sẽ hiện khi có mạng trở lại.");
            }
            updateControls();
        } finally {
            syncing = false;
        }
    }

    async function connect() {
        if (!shown || !session || !connection || restarting || connection.state !== "Disconnected") return;
        try {
            await connection.start();
            showStatus(staff ? "Đã kết nối hộp thư" : "Tin nhắn được lưu để nhân viên phản hồi.");
        } catch {
            showStatus("Đang nối lại. Tin mới sẽ được cập nhật khi có mạng.");
        }
    }

    async function restartConnection() {
        if (restarting) return;
        restarting = true;
        try { await connection.stop(); }
        finally { restarting = false; }
        await connect();
    }

    connection?.on("Changed", () => shown ? void refresh() : void checkUnread());
    connection?.onreconnecting(() => showStatus("Đang kết nối lại…"));
    connection?.onreconnected(() => {
        showStatus(staff ? "Đã kết nối hộp thư" : "Tin nhắn được lưu để nhân viên phản hồi.");
        void refresh();
    });
    connection?.onclose(() => {
        if (shown && !restarting) showStatus("Đang kết nối lại để cập nhật tin nhắn.");
    });

    async function send() {
        if (busy || identityCheck || !session || staff && (!thread?.assignedToMe || thread.isResolved)) return;
        const text = input.value.trim();
        const image = fileInput.files[0];
        if (!pending && !text && !image) { notice("Nhập tin nhắn hoặc chọn ảnh."); return; }
        if (!pending) {
            const draft = { clientMessageId: crypto.randomUUID(), text, productSlug: staff ? null : product.slug || null,
                productOptionId: staff ? null : product.optionId || null };
            if (image) {
                pending = new FormData();
                for (const [key, value] of Object.entries(draft)) if (value !== null) pending.append(key, value);
                pending.append("image", image);
            } else {
                pending = draft;
            }
        }
        const sent = pending;
        busy = true;
        updateControls();
        try {
            const action = sent instanceof FormData ? (staff ? "/SendImage/" : "/send-image") : (staff ? "/Send/" : "/send");
            await request(staff ? action + selected : action, "POST", sent);
            if (pending === sent) {
                pending = null;
                input.value = "";
                fileInput.value = "";
                notice(staff ? "Đã gửi câu trả lời." : "Đã gửi. Nhân viên sẽ phản hồi khi có thể.");
            }
            await refresh();
        } catch (error) {
            if (pending === sent) {
                if (error.status && ![429, 500, 502, 503, 504].includes(error.status)) pending = null;
                notice(error.status ? error.message : "Chưa xác nhận tin nhắn đã gửi. Bạn có thể thử gửi lại.");
                if (error.status === 409) void refresh();
            }
        } finally {
            busy = false;
            updateControls();
        }
    }

    function recheckIdentity() {
        if (!shown) return;
        identityCheck = true;
        updateControls();
        void refresh();
    }

    find("form").addEventListener("submit", event => { event.preventDefault(); void send(); });
    input.addEventListener("keydown", event => {
        if (event.key !== "Enter" || event.shiftKey || event.isComposing || event.keyCode === 229) return;
        event.preventDefault();
        void send();
    });
    find("retry").addEventListener("click", () => void send());
    find("attach").addEventListener("click", () => fileInput.click());
    find("remove").addEventListener("click", () => { fileInput.value = ""; notice(""); updateControls(); });
    fileInput.addEventListener("change", () => {
        const image = fileInput.files[0];
        if (image && ((!/\.(jpe?g|png)$/i.test(image.name) && !["image/jpeg", "image/png"].includes(image.type)) || image.size > 5 * 1024 * 1024)) {
            fileInput.value = "";
            notice("Chọn ảnh JPG hoặc PNG, tối đa 5 MB.");
        } else {
            notice("");
        }
        updateControls();
    });
    window.addEventListener("focus", recheckIdentity);
    window.addEventListener("pageshow", recheckIdentity);
    window.addEventListener("online", () => void refresh());
    document.addEventListener("visibilitychange", () => {
        if (document.visibilityState === "visible") recheckIdentity();
        else if (shown) { identityCheck = true; updateControls(); }
    });
    // SignalR pushes every change; polling is the fallback while it is down, plus a slow safety net.
    window.setInterval(() => {
        if (!shown || document.visibilityState !== "visible") return;
        if (connection?.state !== "Connected" || Date.now() - lastSync > 30000) void refresh();
    }, 4500);

    if (staff) {
        find("inbox").addEventListener("click", event => {
            const button = event.target.closest("[data-thread-id]");
            if (!button || busy || selected === Number(button.dataset.threadId)) return;
            if (pending) {
                notice("Hãy thử gửi lại tin đang chờ trước khi đổi hội thoại.");
                return;
            }
            selected = Number(button.dataset.threadId);
            clearThread();
            updateControls();
            void refresh();
        });
        find("filters").addEventListener("click", event => {
            const button = event.target.closest("[data-filter]");
            if (!button) return;
            filter = button.dataset.filter;
            for (const item of find("filters").querySelectorAll("[data-filter]"))
                item.setAttribute("aria-pressed", String(item === button));
            renderInbox(inboxItems);
        });
        const done = { claim: "Bạn đã nhận hội thoại.", resolve: "Đã đánh dấu giải quyết.", release: "Đã trả hội thoại về hàng chờ." };
        for (const action of ["claim", "release", "resolve"]) {
            find(action).addEventListener("click", async () => {
                if (!selected || identityCheck) return;
                notice("");
                try {
                    await request("/" + action + "/" + selected, "POST");
                    notice(done[action]);
                } catch (error) { notice(error.message); }
                await refresh();
            });
        }
        updateControls();
        void refresh();
    } else {
        const updateViewport = () => {
            const viewport = window.visualViewport;
            root.style.setProperty("--chat-height", (viewport?.height || window.innerHeight) + "px");
            root.style.setProperty("--chat-keyboard", Math.max(0, window.innerHeight - (viewport?.height || window.innerHeight) - (viewport?.offsetTop || 0)) + "px");
            if (document.activeElement === input) history.scrollTop = history.scrollHeight;
        };
        function open(button) {
            opener = button;
            shown = true;
            watching = true;
            showBadge(0);
            panel.hidden = false;
            find("open").setAttribute("aria-expanded", "true");
            updateViewport();
            recheckIdentity();
            find("close").focus();
        }
        function close() {
            shown = false;
            if (thread) watching = true;
            panel.hidden = true;
            find("open").setAttribute("aria-expanded", "false");
            opener?.focus();
        }
        find("open").addEventListener("click", () => shown ? close() : open(find("open")));
        find("close").addEventListener("click", close);
        panel.addEventListener("keydown", event => { if (event.key === "Escape") close(); });
        root.addEventListener("click", event => {
            const topic = event.target.closest("[data-chat-topic]");
            if (!topic || input.disabled) return;
            input.value = topic.dataset.chatTopic;
            input.focus();
        });
        document.addEventListener("click", event => {
            const ask = event.target.closest("[data-chat-prefill]");
            if (!ask) return;
            event.preventDefault();
            open(ask);
            if (!input.value.trim()) input.value = ask.dataset.chatPrefill;
            input.focus();
        });
        document.addEventListener("click", event => {
            const button = event.target.closest("[data-chat-product]");
            if (!button) return;
            const option = button.dataset.chatOptionSelect ? document.getElementById(button.dataset.chatOptionSelect) : null;
            product = { slug: button.dataset.chatProduct, name: button.dataset.chatName, optionId: Number(option?.value) || null,
                optionLabel: option?.value ? option.selectedOptions[0].textContent : null };
            open(button);
        });
        window.visualViewport?.addEventListener("resize", updateViewport);
        window.visualViewport?.addEventListener("scroll", updateViewport);
        window.addEventListener("resize", updateViewport);
        window.setInterval(() => void checkUnread(), 30000);
        document.addEventListener("visibilitychange", () => void checkUnread());
        void checkUnread();
    }
})();
