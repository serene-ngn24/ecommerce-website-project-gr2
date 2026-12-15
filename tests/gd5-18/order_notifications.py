"""GD5-18 end-to-end checks against the real MVC app and a fresh temporary SQLite file."""

import os
from pathlib import Path
import socket
import sqlite3
import subprocess
import tempfile
import time
from datetime import datetime, timedelta, timezone
from urllib.error import URLError
from urllib.request import urlopen
from uuid import uuid4

from playwright.sync_api import expect, sync_playwright

PROJECT = Path(__file__).resolve().parents[2] / "src" / "IchigoPrinting"
NOTIFICATIONS = "/Customer/OrderNotifications"
COUNT = f"{NOTIFICATIONS}/UnreadCount"
MARK = f"{NOTIFICATIONS}/MarkRead"
XHR = {"X-Requested-With": "XMLHttpRequest"}
BELL = "[data-order-notification-count-url]"
TOKEN = 'input[name="__RequestVerificationToken"]'
CODE_A = "F38-A <b>thử</b>"
CODE_B = "F38-B"
STAFF_NOTE = "GD5-18: ghi chú nội bộ của ca thử"


def run_dotnet(env, *args):
    result = subprocess.run(
        ["dotnet", *args], cwd=PROJECT, env=env, capture_output=True,
        text=True, encoding="utf-8", errors="replace", timeout=180,
    )
    if result.returncode:
        raise AssertionError(f"dotnet {' '.join(args)}\n{result.stdout}\n{result.stderr}")


def timestamp(value):
    return value.strftime("%Y-%m-%d %H:%M:%S.%f")


def add_order(db, user_id, code, status, changed_at, legacy=False):
    # legacy=True: schema at AddQuoteDeliveryAddressSnapshots, before the delivery columns existed.
    columns = "" if legacy else "DeliveryMethod, ShippingFeeIsEstimate, "
    values = "" if legacy else "0, 0, "
    return db.execute(
        f"""INSERT INTO Orders
           (OrderCode, UserId, CheckoutToken, RecipientName, PhoneNumber, Email, ProvinceOrCity, Ward,
            AddressLine, {columns}Status, CreatedAt, ConcurrencyToken)
           VALUES (?, ?, ?, 'Khách thử F38', '0900000000', 'f38@example.invalid', 'Thử', 'Thử',
                   'Thử', {values}?, ?, ?)""",
        (code, user_id, uuid4().hex, status, changed_at, uuid4().hex),
    ).lastrowid


def add_history(db, order_id, previous, status, changed_at, note=None):
    return db.execute(
        """INSERT INTO OrderStatusHistory (OrderId, PreviousStatus, NewStatus, ChangedAt, Note)
           VALUES (?, ?, ?, ?, ?)""",
        (order_id, previous, status, changed_at, note),
    ).lastrowid


def migrate_with_existing_history(db_path, env):
    run_dotnet(env, "ef", "database", "update", "AddQuoteDeliveryAddressSnapshots", "--no-build")
    now = timestamp(datetime.now(timezone.utc))
    with sqlite3.connect(db_path) as db:
        db.execute("PRAGMA foreign_keys=ON")
        db.execute(
            """INSERT INTO AspNetUsers
                 (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
               VALUES ('f38-preexisting-user', 0, 0, 0, 0, 0)"""
        )
        order_id = add_order(db, "f38-preexisting-user", "F38-BEFORE-MIGRATION", 0, now, legacy=True)
        history_id = add_history(db, order_id, None, 0, now)
    run_dotnet(env, "ef", "database", "update", "--no-build")
    with sqlite3.connect(db_path) as db:
        assert db.execute("SELECT OrderId, ChangedAt FROM OrderStatusHistory WHERE Id=?",
                          (history_id,)).fetchone() == (order_id, now)
        assert db.execute("SELECT COUNT(*) FROM OrderNotificationReads").fetchone() == (0,)
        assert db.execute("PRAGMA foreign_key_check").fetchall() == []
    print("PASS migration preserves existing order history and starts with no read records", flush=True)


def form_post(page, action, fields, form_selector, *, csrf=True):
    values = dict(fields)
    if csrf:
        values["__RequestVerificationToken"] = page.locator(f"{form_selector} {TOKEN}").first.input_value()
    return page.request.post(action, form=values, max_redirects=0, headers=XHR)


def sign_in(page, email, password):
    page.goto("/Account/Login", wait_until="domcontentloaded")
    response = form_post(page, "/Account/Login", {"Email": email, "Password": password}, ".auth-form")
    assert response.status == 302, (email, response.status)


def unread(page, query=""):
    response = page.request.get(COUNT + query, headers=XHR, max_redirects=0)
    assert response.status == 200 and "no-store" in response.headers["cache-control"]
    return response.json()["unreadCount"]


def list_ids(page):
    return page.locator('.order-notification input[name="historyId"]').evaluate_all(
        "elements => elements.map(input => Number(input.value))"
    )


def exercise(browser, base_url, db_path, password):
    pages = {}
    for name in ("guest", "a", "b", "staff", "admin"):
        context = browser.new_context(base_url=base_url)
        context.route("https://fonts.googleapis.com/**", lambda route: route.abort())
        pages[name] = context.new_page()

    guest, customer_a, customer_b, staff, admin = (pages[key] for key in pages)
    screenshot_dir = os.getenv("ICHIGO_F38_SCREENSHOT_DIR")

    def capture_evidence(filename):
        if screenshot_dir:
            path = Path(screenshot_dir) / filename
            path.parent.mkdir(parents=True, exist_ok=True)
            customer_a.screenshot(path=path, animations="disabled")

    guest.goto("/", wait_until="domcontentloaded")
    expect(guest.locator(BELL)).to_have_count(0)
    for endpoint in (NOTIFICATIONS, COUNT):
        assert guest.request.get(endpoint, headers=XHR, max_redirects=0).status == 401
    assert guest.request.post(MARK, form={"historyId": 1}, headers=XHR, max_redirects=0).status == 401
    print("PASS guest cannot see the bell or access notification actions", flush=True)

    sign_in(customer_a, "customer@demo.ichigo.test", password)
    sign_in(staff, "staff@demo.ichigo.test", password)
    sign_in(admin, "admin@demo.ichigo.test", password)
    for back_office in (staff, admin):
        back_office.goto("/", wait_until="domcontentloaded")
        expect(back_office.locator(BELL)).to_have_count(0)
        for endpoint in (NOTIFICATIONS, COUNT):
            assert back_office.request.get(endpoint, headers=XHR, max_redirects=0).status == 403
        assert back_office.request.post(MARK, form={"historyId": 1}, headers=XHR, max_redirects=0).status == 403
    print("PASS Staff and Admin cannot see the bell or access notification actions", flush=True)

    email_b = "f38-customer-b@example.invalid"
    customer_b.goto("/Account/Register", wait_until="domcontentloaded")
    registration = form_post(customer_b, "/Account/Register", {
        "FullName": "Khách thử B", "Email": email_b, "Password": password, "ConfirmPassword": password,
    }, ".auth-form")
    assert registration.status == 302
    customer_b.goto(NOTIFICATIONS, wait_until="domcontentloaded")
    expect(customer_b.get_by_text("Bạn chưa có thông báo đơn hàng.")).to_be_visible()
    assert unread(customer_b) == 0
    expect(customer_b.locator(".order-notification-badge")).to_be_hidden()

    db = sqlite3.connect(db_path)
    db.execute("PRAGMA foreign_keys=ON")
    now = datetime.now(timezone.utc) - timedelta(seconds=2)
    stamp = timestamp(now)
    user_a, = db.execute("SELECT Id FROM AspNetUsers WHERE Email=?", ("customer@demo.ichigo.test",)).fetchone()
    user_b, = db.execute("SELECT Id FROM AspNetUsers WHERE Email=?", (email_b,)).fetchone()
    with db:
        order_a = add_order(db, user_a, CODE_A, 6, stamp)
        order_b = add_order(db, user_b, CODE_B, 0, stamp)
        current_a = add_history(db, order_a, 5, 6, stamp)
        same_status = add_history(db, order_a, 6, 6, stamp, STAFF_NOTE)
        history_b = add_history(db, order_b, None, 0, stamp)
        older = timestamp(now - timedelta(days=1))
        for index in range(21):
            add_history(db, order_a, index % 2, (index + 1) % 2, older)

    expected_a = [row[0] for row in db.execute(
        """SELECT history.Id FROM OrderStatusHistory AS history JOIN Orders ON Orders.Id=history.OrderId
           WHERE Orders.UserId=? AND (history.PreviousStatus IS NULL OR history.PreviousStatus<>history.NewStatus)
           ORDER BY history.ChangedAt DESC, history.Id DESC""", (user_a,)
    )]
    all_history = db.execute("SELECT COUNT(*) FROM OrderStatusHistory").fetchone()
    customer_a.clock.install()
    customer_a.goto(NOTIFICATIONS + f"?userId={user_b}", wait_until="domcontentloaded")
    customer_b.goto(NOTIFICATIONS + f"?userId={user_a}", wait_until="domcontentloaded")
    assert list_ids(customer_a) == expected_a[:20]
    assert list_ids(customer_b) == [history_b]
    assert unread(customer_a, f"?userId={user_b}") == len(expected_a)
    assert unread(customer_b, f"?userId={user_a}") == 1
    expect(customer_a.get_by_text(CODE_A, exact=False).first).to_be_visible()
    assert customer_a.locator(".order-notification__details b").count() == 0
    assert customer_a.get_by_text(STAFF_NOTE).count() == 0
    expect(customer_a.get_by_role("link", name=f"Đơn {CODE_A}").first).to_have_attribute(
        "href", f"/Customer/Orders/Details/{order_a}"
    )
    customer_a.get_by_role("link", name="Trang sau").click()
    assert list_ids(customer_a) == expected_a[20:]
    customer_a.get_by_role("link", name="Trang trước").click()
    assert list_ids(customer_a) == expected_a[:20]
    assert db.execute("SELECT COUNT(*) FROM OrderNotificationReads").fetchone() == (0,)
    assert db.execute("SELECT COUNT(*) FROM OrderStatusHistory").fetchone() == all_history
    print("PASS A/B isolation, claim ownership, pagination, date/ID ordering, encoding and read-only GET", flush=True)

    assert form_post(customer_b, MARK, {"historyId": current_a, "userId": user_a}, ".order-notification form").status == 404
    assert form_post(customer_a, MARK, {"historyId": same_status}, ".order-notification form").status == 404
    assert form_post(customer_a, MARK, {"historyId": current_a}, ".order-notification form", csrf=False).status == 400
    assert db.execute("SELECT COUNT(*) FROM OrderNotificationReads").fetchone() == (0,)
    print("PASS foreign history, unchanged status and missing CSRF are rejected", flush=True)

    for width in (375, 768, 1440):
        customer_a.set_viewport_size({"width": width, "height": 920})
        metrics = customer_a.evaluate("""() => {
            const bell = document.querySelector('[data-order-notification-count-url]');
            const row = document.querySelector('.order-notification');
            const button = row.querySelector('button');
            return { client: document.documentElement.clientWidth, scroll: document.documentElement.scrollWidth,
                bellLeft: bell.getBoundingClientRect().left, bellRight: bell.getBoundingClientRect().right,
                direction: getComputedStyle(row).flexDirection, buttonHeight: button.getBoundingClientRect().height };
        }""")
        assert metrics["client"] == metrics["scroll"] == width, metrics
        assert 0 <= metrics["bellLeft"] < metrics["bellRight"] <= width, metrics
        assert metrics["direction"] == ("column" if width == 375 else "row"), metrics
        assert metrics["buttonHeight"] >= 44, metrics
    customer_a.locator(BELL).focus()
    customer_a.keyboard.press("Enter")
    expect(customer_a.get_by_role("heading", name="Thông báo đơn hàng")).to_be_visible()
    print("PASS responsive 375/768/1440 and keyboard access through the bell", flush=True)
    capture_evidence("01-truoc-cap-nhat-f28.png")

    # Run the real F28 POST while the customer tab is hidden.
    staff.goto(f"/Staff/Orders/Details/{order_a}", wait_until="domcontentloaded")
    customer_a.bring_to_front()
    customer_a.evaluate("""() => {
        Object.defineProperty(document, 'hidden', { configurable: true, value: true });
        document.dispatchEvent(new Event('visibilitychange'));
    }""")
    poll_requests = []
    customer_a.on("request", lambda request: poll_requests.append(request.url) if request.url.endswith(COUNT) else None)
    progress = form_post(staff, f"/Staff/Orders/UpdateProgress/{order_a}", {
        "newStatus": "InTransitToVietnam", "note": STAFF_NOTE,
    }, 'form[action*="/UpdateProgress"]')
    assert progress.status == 302
    new_history, = db.execute(
        "SELECT Id FROM OrderStatusHistory WHERE OrderId=? AND PreviousStatus=6 AND NewStatus=11", (order_a,)
    ).fetchone()
    customer_a.clock.fast_forward(30_000)
    assert not poll_requests
    with customer_a.expect_response(lambda response: response.url.endswith(COUNT)):
        customer_a.evaluate("""() => {
            Object.defineProperty(document, 'hidden', { configurable: true, value: false });
            document.dispatchEvent(new Event('visibilitychange'));
        }""")
    expect(customer_a.locator(".order-notification-badge")).to_have_text(str(len(expected_a) + 1))
    with customer_a.expect_response(lambda response: response.url.endswith(COUNT)):
        customer_a.clock.fast_forward(30_000)
    assert unread(customer_b) == 1
    customer_a.locator(BELL).click()
    assert list_ids(customer_a)[0] == new_history
    expect(customer_a.locator(".order-notification").first).to_contain_text("Đang vận chuyển về Việt Nam")
    assert customer_a.get_by_text(STAFF_NOTE).count() == 0
    capture_evidence("02-thong-bao-dang-giao.png")
    print("PASS F28 creates one notification; visible-tab polling updates the badge", flush=True)

    # Submit two requests for the same unread history row, using the same authenticated page.
    results = customer_a.locator(".order-notification form").first.evaluate("""async form => {
        const send = () => fetch(form.action, { method: 'POST', body: new FormData(form) })
            .then(response => response.status);
        return Promise.all([send(), send()]);
    }""")
    assert results == [200, 200], results
    receipt = db.execute(
        "SELECT UserId, ReadAt FROM OrderNotificationReads WHERE OrderStatusHistoryId=?", (new_history,)
    ).fetchall()
    assert len(receipt) == 1 and receipt[0][0] == user_a and receipt[0][1]
    customer_a.reload(wait_until="domcontentloaded")
    assert unread(customer_a) == len(expected_a)
    assert new_history not in list_ids(customer_a)
    first_unread = customer_a.locator(".order-notification--unread").first
    first_unread.get_by_role("button", name="Đánh dấu đã đọc", exact=False).click()
    assert unread(customer_a) == len(expected_a) - 1
    assert form_post(customer_a, "/Account/Logout", {}, "[data-cart-antiforgery]").status == 302
    assert customer_a.request.get(COUNT, headers=XHR, max_redirects=0).status == 401
    sign_in(customer_a, "customer@demo.ichigo.test", password)
    customer_a.goto(NOTIFICATIONS, wait_until="domcontentloaded")
    expect(customer_a.locator(".order-notification").first.locator("form")).to_have_count(0)
    assert unread(customer_a) == len(expected_a) - 1
    assert db.execute("SELECT UserId, ReadAt FROM OrderNotificationReads WHERE OrderStatusHistoryId=?",
                      (new_history,)).fetchall() == receipt
    assert db.execute("SELECT COUNT(*) FROM OrderStatusHistory").fetchone()[0] == all_history[0] + 1
    assert db.execute("PRAGMA foreign_key_check").fetchall() == []
    db.close()
    capture_evidence("03-da-doc-sau-dang-nhap-lai.png")
    print("PASS POST is idempotent and read state persists after logout and login", flush=True)


def main():
    with tempfile.TemporaryDirectory(prefix="ichigo-gd5-18-") as temp:
        directory = Path(temp)
        db_path = directory / "notifications.sqlite"
        password = "F38!" + uuid4().hex + "aA9"
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", DemoData__Password=password,
                   ConnectionStrings__IchigoPrinting=f"Data Source={db_path};Foreign Keys=True",
                   CatalogImages__Directory=str(directory / "images"))
        env["Logging__LogLevel__Microsoft.EntityFrameworkCore"] = "Warning"
        migrate_with_existing_history(db_path, env)
        run_dotnet(env, "run", "--no-build", "--no-launch-profile", "--", "--seed-demo")

        with socket.socket() as listener:
            listener.bind(("127.0.0.1", 0))
            port = listener.getsockname()[1]
        base_url = f"http://127.0.0.1:{port}"
        assembly = PROJECT / "bin" / "Debug" / "net10.0" / "IchigoPrinting.dll"
        with (directory / "kestrel.log").open("wb") as server_log:
            process = subprocess.Popen(["dotnet", str(assembly), "--urls", base_url], cwd=PROJECT, env=env,
                                       stdout=server_log, stderr=subprocess.STDOUT)
            try:
                deadline = time.monotonic() + 25
                while True:
                    try:
                        with urlopen(base_url, timeout=2) as response:
                            assert response.status == 200
                        break
                    except URLError:
                        if process.poll() is not None or time.monotonic() >= deadline:
                            raise
                        time.sleep(0.2)
                with sync_playwright() as playwright:
                    browser = playwright.chromium.launch(executable_path=os.getenv("ICHIGO_TEST_CHROME"),
                                                         chromium_sandbox=True)
                    try:
                        exercise(browser, base_url, db_path, password)
                    finally:
                        browser.close()
            except Exception:
                print((directory / "kestrel.log").read_text(encoding="utf-8", errors="replace")[-9000:])
                raise
            finally:
                process.terminate()
                process.wait(timeout=10)


if __name__ == "__main__":
    main()
