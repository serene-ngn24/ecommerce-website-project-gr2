# GD5-06 / GD5-07 — Báo cáo tích hợp Prompt 06.2

Ngày 11/12/2026. Worktree cô lập: D:\IchigoPrinting\integration-GD5-06-07. Nhánh integration/GD5-06-07 xuất phát từ origin/main f43c65616968756b8724b2afa85b89b4980c686e và gộp feature/GD5-06-07 23b664f65dc5c87f7069f2c0be49db3b54e792b3. Worktree feature gốc và thay đổi chưa commit tại đó được giữ nguyên. Không push, PR hoặc merge main.

## Checkpoints A–J và quyết định

| Giai đoạn | Kết quả |
| --- | --- |
| A Git | Fetch origin; tạo worktree riêng từ main; merge feature với 8 conflict, giải quyết theo contract hiện hành của main và giao diện Cart/Checkout V12. |
| B Database | Giữ sáu migration hiện có, bao gồm AddCheckoutSnapshots và ba migration Chat; không viết lại lịch sử. DB mới, bản sao lịch sử main và bản sao lịch sử feature đều migrate đủ 6, FK check rỗng, quick_check ok, model không còn thay đổi pending. |
| C Identity/Cart | Dùng Identity thật của main, CartItems lọc theo UserId; guest về Login, role sai bị chặn; badge và Cart AJAX theo snapshot DB. |
| D Product Details | Form chi tiết sản phẩm POST option/quantity với anti-forgery tới Cart/Add; bỏ cart localStorage cũ trên trang Details. |
| E Upload | CartDesignService và DesignStorage ghi PNG/JPG/PDF ngoài wwwroot, giới hạn 20 MiB/file và 120 MiB cho toàn bộ file Cart hiện hành; kiểm chữ ký, size, hash, ownership và token. File download kiểm quyền. |
| F Checkout | Customer Area là canonical; root GET /Checkout redirect. OrderService kiểm Cart, Identity, file vật lý và hash; một transaction tạo Order/Items/V01/DesignFiles/History rồi xóa CartItems; token chống submit lại. |
| G Giá/phí/voucher | Giá hiện hành từ server; phí từ ShippingFees và AddressRules. Thiếu rule được duyệt thì chặn checkout. Voucher chỉ lưu RequestedVoucherCode, chưa giảm giá ở Checkout. |
| H UI | Giữ layout, Blog/Chat và Customer Area của main; đưa Cart/Checkout/Confirmation V12 vào MVC thật. CSS/JS đã đồng bộ route. |
| I Test | Build Release 0 lỗi, 1 NU1902; Cart 52/52, Checkout 73/73, preview-once 116/116 trên Debug; HTTP Identity và Chrome headless thực chạy. |
| J Handover | Cập nhật DBML, tài liệu Cart/Checkout/Design/Test/AI và báo cáo này; DATABASE-HANDOVER.md, ảnh browser và preview 5297. ERD PNG còn cần xuất lại sau khi DBML có Chat. |

## Conflict resolution và thay đổi chính

Tám conflict nằm tại AI_USAGE_LOG, TEST_RESULTS, CartController, CheckoutViewModels, Cart Index, _Layout, checkout.css và checkout.js. Giữ nội dung tài liệu hai phía; giữ layout, Chat/Blog, auth và các route main. Chọn UI V12 cho Cart/Checkout, giữ đơn hàng/Quote/Payment main. Di chuyển Checkout feature vào Customer Area; root Checkout chỉ chuyển hướng GET. Xóa CustomerCheckout tạm của main vì OrderService là luồng tạo Order chính thức. Product Details gửi POST thay vì lưu Cart vào trình duyệt. Những file mới: DesignStorage, CartDesignService, DesignFilesController, DB handover, báo cáo này và evidence Chrome. File cũ của main liên quan Products, Chat, Blog, Staff/Admin, Quote/Voucher/Payment được giữ trong history tích hợp.

## Migration và dữ liệu lịch sử

Migrations: InitialCreate, AddProductOptionPromotions, AddCheckoutSnapshots, AddLiveChat, AddChatMessageImages, AddChatProductOptionContext. DB main lịch sử còn hai Orders, một ChatMessage và hai Quotes; các cột shipping mới nullable ở Order cũ. DB feature lịch sử còn Order với region LOCAL_DEMO, fee 20.000, voucher ICHIGO10, CartItem và DesignFile. Mọi DB thử có 6 dòng __EFMigrationsHistory, PRAGMA foreign_key_check không trả dòng, PRAGMA quick_check = ok. EF has-pending-model-changes báo không có thay đổi. Migration AddCheckoutSnapshots có thao tác SQLite table rebuild không transactional hoàn toàn; cần backup, thử trên bản sao staging và kế hoạch phục hồi trước DB dùng chung.

## E2E thật và bằng chứng database

Preview MVC http://127.0.0.1:5297/ dùng Identity thật, DB D:\IchigoPrinting\integration-GD5-06-07.runtime\fresh.db và kho file D:\IchigoPrinting\integration-GD5-06-07.runtime\uploads. Fee LOCAL_DEMO/20.000đ chỉ thuộc preview. Guest Add từ Product Details được đưa tới Login; sau login Customer thêm CartItem, upload file thật, checkout và xem Orders. Order ICH-20261211-001 PendingReview có ShippingFeeAmountSnapshot=20000, RequestedVoucherCode=ICHIGO10; CartItem đã xóa; revision DesignFile cùng StorageKey/hash SHA-256 với file vật lý còn tồn tại. Account FullName/Phone không bị checkout tự sửa. Customer B không đọc được Confirmation, Order Details hoặc file Customer A (404); Cart riêng và không thể ghi POST thiếu anti-forgery (400). Staff/Admin không được vào Cart (403). Nhập lại URL thành công không tạo Order thứ hai. Browser tạo tiếp order ICH-20261211-002 qua luồng tương tự.

Regression main trên preview: Home, Products, Product Details, Blog, About, Chat state, Customer Orders, Staff ChatInbox và Admin Products trả phản hồi theo role. Luồng demo Quote/voucher/payment simulation của main được chạy trên DB preview: Quote 1 accepted, voucher ICHIGO10 giảm 30.000đ, Payment simulation 350.000đ; Quote 2 giữ nguyên. Đây không phải thanh toán gateway thật.

## Kiểm thử âm, concurrency và giao diện

CartChecks 52/52 gồm 37 assertion cũ và 15 assertion upload/quyền mới: extension, signature, size, 120 MiB, owner, stale token, replace/delete, hash và download. CheckoutChecks 73/73 gồm 70 cũ và 3 assertion file vật lý; preview-once 116/116. Fixture cũ dùng metadata được đổi sang file thật cho kiểm HTTP. Test Release CheckoutChecks chưa chạy vì process thử cũ khóa DLL; Debug đã chạy đủ. Build ứng dụng Release thành công. Cảnh báo NU1902 từ Identity EF Core 10.0.15 của main cần nhóm xử lý dependency theo lịch riêng.

Chrome 158 headless trên MVC thật chụp 11 ảnh tại prompt062-evidence: Product Details; Cart thiếu/có file (1366, 768, 390); Checkout fee (1366, 768, 390); Confirmation (1366, 390); Orders. Không thấy exception Console, Network loading failure hoặc tràn ngang tại ba viewport. Touch emulation không thay thiết bị thật. Giao diện V12 cơ bản được giữ; native file picker theo ngôn ngữ browser và widget Chat cố định của main có thể chồng phần nội dung trong ảnh full page. Chưa nghiệm thu visual trên thiết bị thật hoặc zoom cao.

## Giới hạn, gate và quyết định nhóm

| Mức | Trạng thái |
| --- | --- |
| P0 | Không phát hiện blocker P0 trên preview cô lập. |
| P1 | Shipping production chưa có AddressRules/fee được nhóm duyệt; checkout production dừng an toàn. Migration SQLite rebuild cần backup và diễn tập staging. ERD PNG hiện là bản trước Chat, cần xuất lại. |
| P2 | File vật lý cần được sao lưu cùng DB và Data Protection keys; sự cố máy giữa ghi file và DB có thể để orphan file, cần job đối soát theo chính sách lưu trữ nhóm. Giá promotion tại Checkout tính hiện hành và lưu ReferenceUnitPriceSnapshot; không có snapshot lịch sử promotion riêng. |
| NOT VERIFIED | Review/Quote mới cho Order vừa checkout, Mockup 2D trong Product Details, thiết bị thật, production hosting, gateway payment, network interruption trên preview thật, policy giữ/xóa file dài hạn. |
| BLOCKED cho merge | Nhóm chưa phê duyệt shipping mapping/fee, migration rollout và visual review cuối; PR target cũng chưa được chốt. |

Preview sẵn sàng có điều kiện cho người dùng review. Chưa sẵn sàng merge main hoặc triển khai chung. Không lưu DB, upload, credentials hay build output trong Git.


## Cập nhật Prompt 06.2A — Customer Journey

Feedback người dùng sau Prompt 06.2 đã phát hiện P0 trên Cart thật. Chrome gửi `POST /Cart/Remove` khi chọn PNG và bấm Tải lên; DB xóa CartItem, không có request Upload hay file vật lý. Nguyên nhân là delegated submit handler JS coi mọi form trong row ngoài quantity là Remove. Đã sửa đúng nhánh, thêm auto upload multipart và UI trạng thái compact; upload thành công giữ CartItem/option/quantity, thêm DesignFile và mở Checkout khi đủ mặt. Lỗi signature, size, offline giữ dòng và file cũ. Details có picker và stepper; Catalog có quick add, chọn option rõ ràng, stepper theo CartItemId chưa cá nhân hóa. Badge dùng tổng quantity từ server. Checkout/Confirmation V12 và schema giữ nguyên.

Kiểm chứng cô lập: CartChecks 56/56, CheckoutChecks 73/73, preview-once 116/116, browser Chrome 1366/768/390. Browser Checkout đã tạo Order `ICH-20261211-003` PendingReview với 4 OrderItems, 4 revisions, 5 DesignFiles, 1 status history; Cart rỗng, file và SHA-256 khớp. Ảnh tại `docs/evidence/prompt062a-evidence/`. Preview 5297 dùng DB/storage nghiệm thu cũ và đã được restart với build mới; kiểm thử ghi dùng `bug01.db`/`bug01-uploads` riêng. Test browser không thay thế nghiệm thu trên thiết bị thật. `CartAddRegistry` chống lặp trong một process; khi scale nhiều instance cần idempotency bền vững. Các gate shipping production, migration staging, NU1902, ERD PNG sau Chat và Staff quote vẫn còn.


## Prompt 06.3 — final polish và merge gate
Root cause Quận 7/10 trên preview: process 5297 chỉ có một `Shipping:AddressRules` cho Quận 1; resolver source không bị regression. Development config hiện khai báo 22 địa phương, map vào vùng demo trung tính `HCMC_PREVIEW`, phí lấy từ ShippingFees 20.000đ. Production config không có rule. Test preview 144/144 gồm 22 địa phương, alias, địa chỉ thiếu/mâu thuẫn; browser clone kiểm Quận 1/7/10, Gò Vấp, Thủ Đức, Nhà Bè và tạo một Order Quận 7. Confirmation hero sửa đúng copy, 28/20px desktop, 24/18px mobile, tâm hero/ticket lệch 0px ở ba viewport.
Package Identity EF Core 10.0.15 đã nâng tối thiểu lên 10.0.16 theo GHSA-47j5-f64q-w7xc, build Release 0 warning; máy preview vẫn cài ASP.NET Core runtime 10.0.15 nên runtime patch là gate riêng. origin/main vẫn f43c656 sau fetch; xuất hiện nhánh origin/feature/account-auth-roles. DB nhóm, shipping policy production, ERD PNG sau Chat và Staff review/Quote chưa được xác nhận.
