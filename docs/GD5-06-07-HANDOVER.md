# GD5-06 / GD5-07 — Bàn giao tích hợp (09/12/2026)

> **Ghi chú tích hợp 11/12/2026:** Các phần ghi trước Prompt 06.2 là lịch sử feature branch. Xem mục cập nhật cuối tài liệu và GD5-06-07-INTEGRATION-REPORT.md để biết contract hiện hành.
**Chủ phần việc:** Vĩnh Trí. **Nhánh:** `feature/GD5-06-07`. **Phạm vi:** F14, F15, phần ước tính vận chuyển của F18 và BR01. Design Baseline V12 của Cart, Checkout và Confirmation đã được người dùng duyệt. Source và migration là đề xuất trên nhánh, chưa được nhóm duyệt tích hợp hoặc công bố GitHub.

**Trạng thái:** GD5-06 và GD5-07 `CONDITIONAL READY` để review riêng; `BLOCKED` nghiệm thu end-to-end bởi GD5-03/04/05/08/09/17 và chính sách shipping production. Checkout tạo yêu cầu đặt in `PendingReview`, không tạo Quote/Payment, không tiêu hao voucher và không đánh dấu đã thanh toán. Tổng trước báo giá chỉ là tham khảo; F18 về tổng cuối theo báo giá đã xác nhận còn thiếu.

## Kiến trúc và HTTP contract

| Thành phần | Source chính | Hợp đồng |
| --- | --- | --- |
| Cart | `Controllers/CartController.cs`, `Services/CartService.cs`, `ViewModels/CartViewModels.cs`, `Views/Cart/Index.cshtml`, `wwwroot/js/module/cart-ajax.js`, `wwwroot/css/cart.css`, `ViewComponents/CartBadgeViewComponent.cs` | Truy vấn theo `UserId` của principal Customer; badge là tổng `Quantity`. Giá và ưu đãi từ `ProductCatalog`; mỗi Add tạo `CartItem` riêng. |
| Checkout | `Controllers/CheckoutController.cs`, `Services/OrderService.cs`, `ViewModels/CheckoutViewModels.cs`, `Views/Checkout/*`, `wwwroot/js/module/{checkout,confirmation}.js`, `wwwroot/css/checkout.css` | Token Data Protection gắn `UserId` và fingerprint giỏ/file/giá/phí. Final POST kiểm tra lại server, ghi trong transaction, Post/Redirect/Get tới Confirmation. |
| Địa chỉ/phí | `Services/LegacyVietnamProvinces.cs`, `Services/ShippingRegionResolver.cs`, `ShippingFees` | Danh mục **63 tỉnh/thành lịch sử năm 2024**; địa chỉ gộp, ward tùy chọn. Phí từ `ShippingFees.IsActive`, không lấy số tiền client. |
| Database | `Models/Order.cs`, `Data/V22ModelConfiguration.cs`, migration `20261208071142_AddCheckoutSnapshots*`, `AppDbContextModelSnapshot.cs` | Ba cột Orders mới, CHECK constraints và snapshot nullable cho đơn cũ. |

| Route | Input/điều kiện | Output thực tế |
| --- | --- | --- |
| `GET /Cart` | Customer đã xác thực | Razor Cart từ DB; guest 401, sai role 403. |
| `POST /Cart/Add` | `ProductOptionId`, `Quantity`, `CustomerNote` tùy chọn, anti-forgery | Tạo một CartItem, redirect Cart; ID mới trong `CartChangeResult.CartItemId` và `TempData["NewCartItemId"]`. **Không có JSON Add contract.** |
| `GET /Cart/State` | Customer | JSON `items`, `subtotal`, `totalQuantity`, `count`, `canCheckout`. |
| `POST /Cart/UpdateQuantity`, `/Cart/Remove` | `CartItemId`, `ConcurrencyToken`, quantity nếu cập nhật, anti-forgery | AJAX (`X-Requested-With: XMLHttpRequest`) trả `{ok,message,state}` hoặc 409 và snapshot; form thường redirect. |
| `GET /Checkout` | Customer có giỏ | Form và token đã ký; giỏ trống redirect Cart. |
| `POST /Checkout/EstimateShipping` | `province`, `address`, `ward` tùy chọn, anti-forgery | JSON `status`, `code`, `name`, `locality`, `fee` khi resolver được cấu hình. |
| `POST /Checkout` | Contact, tỉnh/địa chỉ, vùng, voucher đề nghị, token, anti-forgery | Kiểm tra lại giỏ/file/giá/vùng/phí; thành công redirect Confirmation. Client `UserId`, giá, phí và status giả bị bỏ qua. |
| `GET /Checkout/Confirmation/{id}` | Customer là chủ Order | Order thực; ID khác chủ trả 404, refresh không tạo đơn mới. |

Cart AJAX xếp update tuần tự và lấy lại `/Cart/State` khi conflict hoặc mất response; badge, subtotal và link Checkout theo server. Khi `canCheckout=false`, link bị chặn click; server vẫn tự kiểm đủ file/option tại final POST. Form POST tiếp tục hoạt động khi không có JS.

## Database và transaction

Migration `20261208071142_AddCheckoutSnapshots` chỉ thêm vào **Orders**:

| Cột | Model / SQLite | Ràng buộc |
| --- | --- | --- |
| `ShippingRegionCodeSnapshot` | `string?` / `TEXT NULL` | Cùng NULL với phí ở đơn cũ; đơn mới lấy `ShippingFees.RegionCode`, không rỗng. |
| `ShippingFeeAmountSnapshot` | `long?` / `INTEGER NULL` | Cùng NULL với vùng ở đơn cũ; đơn mới lấy `ShippingFees.FeeAmount`, không âm. |
| `RequestedVoucherCode` | `string?` / `TEXT NULL`, max 128 | Khi có: trim, uppercase, dài 1–128; chỉ là đề nghị của khách. |

CHECK `CK_Orders_CheckoutShippingSnapshot` buộc hai snapshot cùng NULL hoặc cùng hợp lệ; CHECK `CK_Orders_RequestedVoucherCode` kiểm tra mã. Unique `OrderCode` và `(UserId, CheckoutToken)` chống ghi trùng. Migration DB mới/cũ, Order lịch sử, model snapshot và `PRAGMA foreign_key_check` đã PASS trên SQLite thử; **không** migrate DB nhóm. Nhóm cần review migration, backup và kiểm trên bản sao staging trước khi áp dụng.

Checkout ghi `Order` PendingReview, `OrderItems`, revision V01 với giá tham khảo snapshot, metadata `DesignFiles` bản hiện hành với cùng `StorageKey`, và `OrderStatusHistory`. Chỉ sau khi ghi đủ trong transaction mới xóa CartItems đã chuyển. File vật lý do GD5-04 quản lý; fixture chứng minh metadata. Confirmation đọc phí snapshot nhưng không dựng tổng lịch sử từ giá catalog hiện tại.

## Hợp đồng tích hợp theo module

| Phụ thuộc | Trạng thái / đầu vào | Đầu ra, quyền dữ liệu và điểm ghép | Cần xác minh |
| --- | --- | --- | --- |
| **GD5-03 Product Details** | UI Details chưa ghép trên nhánh. Gửi `ProductOptionId`, `Quantity`, `CustomerNote`, anti-forgery tới `/Cart/Add`; server kiểm option và giá. | Cart sở hữu CartItem; service trả `CartItemId`, HTTP redirect và TempData giữ ID. Cung cấp `Products/Details/{id}` để gợi ý Cart mở được. | Add từ Details và giá/option sau ghép. Nếu upload cần ID JSON, thống nhất contract mới trước khi sửa. |
| **GD5-04 Design Upload** | File vật lý chưa có trong host thử. Gắn `DesignFiles.CartItemId`, kiểm `CartItems.UserId` và `UploadedByUserId`; Front bắt buộc, Back khi `PrintSides == 2`. | GD5-04 sở hữu kho file/StorageKey. Checkout kiểm metadata và sao file hiện hành sang `OrderItemRevisionId` V01, giữ StorageKey. | Upload/tải file thật, MIME/size/hash, file tồn tại, quyền chủ file, version, dọn file tạm và rollback. |
| **GD5-05 Identity** | Ứng dụng chính mới đăng ký IdentityCore, chưa có default Customer auth/challenge scheme trên nhánh. | Cart/Checkout dùng `ClaimTypes.NameIdentifier` của Customer làm `ApplicationUser.Id`; mọi Cart/Order query lọc theo ID này. Test login/reset chỉ trong hai project `tests/`. | Đăng nhập/đăng xuất thật, role, CSRF và ownership sau ghép. |
| **GD5-08 Review & Quote** | Staff flow chưa ghép. Nhận PendingReview, OrderItems, V01, DesignFiles, `OrderStatusHistory`, snapshot vùng/phí, `RequestedVoucherCode`. | Staff/Quote sở hữu báo giá; đọc snapshot phí mặc định và kiểm voucher tại lúc lập Quote. Tính lại phí nếu địa chỉ đổi là chính sách nhóm phải chốt. | Review file thật, Quote chính thức, khách xác nhận giá/file. |
| **GD5-09 Payment** | Không có Payment ở Checkout. | Chỉ tạo giao dịch từ Quote chính thức đã xác nhận sau kiểm duyệt thiết kế. Ước tính Checkout không phải số tiền phải trả. | Sandbox/thanh toán, kết quả và trạng thái thật. |
| **GD5-17 Voucher** | `RequestedVoucherCode` lưu uppercase trong Order, chưa áp dụng hay giữ lượt. | GD5-08/09 và dịch vụ Voucher sở hữu validation/usage ở báo giá/payment. | Điều kiện, hạn mức, vòng đời giữ/tiêu hao và snapshot giảm chính thức. |

### Shipping production

Production hiện **không** có `Shipping:AddressRules` trong `appsettings.json`; Checkout dùng lựa chọn vùng thủ công từ `ShippingFees` đang hoạt động. `ShippingRegionResolver` đọc mảng rule gồm `Code`, `Locality`, `Clues`; khi có rule, Checkout chuyển sang tự động và final POST tự resolve lại. Resolver hiện chỉ nhận địa chỉ TP.HCM lịch sử; tỉnh khác trả `outside`. Không bật tự động trước khi nhóm duyệt mapping, chính sách địa chỉ ngoài phạm vi và bảng phí production; đây không phải tính phí toàn quốc.

Fixture **TEST DATA ONLY:** Quận 1 → `LOCAL_TEST` 88.000đ; Quận 7/10/Bình Chánh và các địa phương thử khác → `SECOND_TEST` 30.000đ. Rule chỉ khởi tạo trong `tests/IchigoPrinting.CheckoutChecks/Program.cs`, không nằm trong appsettings production. Để kích hoạt, nhóm phải cấp rule `Code` trùng vùng `ShippingFees.IsActive`, `Locality` và `Clues` không mơ hồ; thử Q1/Q10, địa chỉ thiếu/xung đột, ngoài TP.HCM và final POST trên DB staging.

## Traceability theo `REQUIREMENTS.md`

| ID | Yêu cầu chính thức | Vị trí | Test / bằng chứng | Trạng thái | Phụ thuộc / việc còn lại |
| --- | --- | --- | --- | --- | --- |
| F14 | Giỏ lưu sản phẩm, quy cách, thiết kế, số lượng; sửa/xóa | Cart service/controller/Razor/JS | CartChecks 37/37, ảnh Cart | PARTIAL | Upload GD5-04, Add từ GD5-03, Identity GD5-05 cần ghép. |
| F15 | Contact/địa chỉ hợp lệ tạo yêu cầu có mã, chờ xử lý/báo giá, chưa trả tiền | OrderService, Checkout controller/views | CheckoutChecks 70/70, preview 113/113, ảnh Confirmation | PARTIAL | Customer và file thật, review/quote cần ghép. |
| F18 | Phí, voucher, tổng cuối đúng báo giá đã xác nhận | OrderService, resolver, Checkout UI | Test phí preview/snapshot, ảnh ước tính | PARTIAL | Chỉ phí/tổng **dự kiến**; Quote/voucher/payment GD5-08/09/17 và phí production chưa nghiệm thu. |
| BR01 | Checkout gửi yêu cầu; Staff duyệt file/lập Quote; khách xác nhận trước trả tiền | OrderService tạo PendingReview/V01, không Quote/Payment | Test đếm Quote/Payment bằng 0; ảnh Confirmation | PARTIAL | Các bước sau Checkout thuộc GD5-08/09. |
| BR07 | Khách chỉ xem Cart/Order của mình | Controller/service lọc `UserId` | HTTP guest/foreign owner/ID giả | PARTIAL | Identity thật GD5-05. |
| F12 / design gate | File theo mặt in hợp lệ liên kết đúng yêu cầu | `GetCartBlockersAsync`, `DesignFiles` V01 | Test thiếu Front/Back, sai chủ, StorageKey metadata | PARTIAL | Upload/file vật lý GD5-04. |
| F32 / shipping | Phí theo vùng và lưu vào đơn | `ShippingFees`, resolver, snapshot Order | 22 locality, Q1/Q10, phí tắt/thiếu, historical snapshot | PARTIAL | Mapping và phí production cần duyệt. |
| Order integrity | Một yêu cầu tạo một Order, rollback và chống gửi trùng | OrderService, unique indexes, transaction | Trigger rollback, concurrent token/code, FK check | PASS trên SQLite thử | Chạy lại sau ghép trên staging. |
| Confirmation | Đúng Order, trạng thái và owner | Controller Confirmation, Razor/JS | HTTP owner/refresh, ảnh desktop/mobile | PARTIAL | Identity và file thật chưa xác minh. |

## Evidence index

Ảnh là Chrome trên host SQLite fixture với dữ liệu tổng hợp. Những trạng thái không có ảnh được dẫn tới assertion thực chạy; không dựng ảnh thay thế.

| File | Yêu cầu / tình huống | Kết quả | Môi trường |
| --- | --- | --- | --- |
| `evidence/prompt031-evidence/cart-1366.png` | F14, giỏ nhiều dòng và file một/hai mặt | Layout desktop bốn cột, tên file theo mặt | Chrome preview Prompt 03.1 |
| `evidence/prompt031-evidence/cart-390.png` | F14 responsive | Cart mobile không tràn ngang | Chrome preview Prompt 03.1 |
| `evidence/prompt031-evidence/province-selector-390.png` | F15 selector 63 địa phương | Danh sách/tìm kiếm trên mobile | Chrome preview Prompt 03.1 |
| `evidence/prompt031-evidence/checkout-resolved-1366.png` | F18 ước tính Q1 | Phí fixture 88.000đ | Chrome preview Prompt 03.1 |
| `evidence/prompt031-evidence/checkout-missing-district-1366.png` | F15 địa chỉ thiếu quận | Phí cũ không còn hợp lệ | Chrome preview Prompt 03.1 |
| `evidence/prompt04-evidence/cart-checkout-reenabled-1366.png` | F14, P04-01 | Link Checkout mở lại sau trạng thái khóa | Chrome preview Prompt 04 |
| `evidence/prompt04-evidence/checkout-shipping-recovered-1366.png` | F18 network retry | Phí fixture Q10 30.000đ sau recovery | Chrome preview Prompt 04 |
| `evidence/prompt04-evidence/confirmation-1366.png` | F15/BR01 desktop | Order thực PendingReview, CTA trong 1366×768 | Chrome preview Prompt 04 |
| `evidence/prompt031-evidence/confirmation-390.png` | Confirmation mobile | Ticket/CTA cuộn tự nhiên, không tràn ngang | Chrome preview Prompt 03.1 |
| `TEST_RESULTS.md` mục Prompt 05 | Build/test/FK; empty/single/multiple/missing-design | Cart 37/37, Checkout 70/70, preview 113/113; fixture HTTP đã thử | .NET 10 + SQLite thử |

`docs/prompt03-evidence/cart-390.png` và `docs/prompt031-evidence/confirmation-1366.png` còn trong working tree nhưng không thuộc tập ảnh đề xuất stage vì trùng tình huống. `docs/images/erd.png` đã được thay bằng PNG người dùng xuất từ DBML hiện hành; kiểm trực quan bảng Orders có đủ `ShippingRegionCodeSnapshot`, `ShippingFeeAmountSnapshot`, `RequestedVoucherCode`. File 860.910 byte, SHA-256 `FA140A6CED6F1670113024ACDFC5415B9576B994F3EB7EBCE9FD48D6C17CB45C`.

Prompt 05 còn kiểm hai tab Chrome cùng sửa Cart: quantity từ 2 thành 3 trên server và cả hai tab, một tab báo conflict rồi tự đồng bộ; Checkout submit khóa khi địa chỉ thiếu quận và mở lại khi phí Q10 được resolve. Kết quả trong `TEST_RESULTS.md`; không có ảnh riêng cho tương tác động này. Browser zoom 125/150/200%, touch thật và quyền Clipboard OS thật vẫn `NOT VERIFIED`.

## Chạy lại trên máy thành viên

Từ gốc repository, cần .NET SDK **10**. Ứng dụng chính có `appsettings.json` trỏ `Data Source=ichigo.db;Foreign Keys=True`; không dùng file DB thật để chạy fixture. Test tự tạo SQLite riêng và dọn khi hoàn tất. `bin/`, `obj/` bị Git ignore.

```powershell
dotnet restore src/IchigoPrinting/IchigoPrinting.csproj
dotnet build src/IchigoPrinting/IchigoPrinting.csproj -c Release --no-restore
dotnet build tests/IchigoPrinting.CartChecks/IchigoPrinting.CartChecks.csproj -c Release -o tests/IchigoPrinting.CartChecks/bin/HandoverCart
dotnet tests/IchigoPrinting.CartChecks/bin/HandoverCart/IchigoPrinting.CartChecks.Runner.dll
dotnet build tests/IchigoPrinting.CheckoutChecks/IchigoPrinting.CheckoutChecks.csproj -c Release -o tests/IchigoPrinting.CheckoutChecks/bin/HandoverCheckout
dotnet tests/IchigoPrinting.CheckoutChecks/bin/HandoverCheckout/IchigoPrinting.CheckoutChecks.dll
dotnet tests/IchigoPrinting.CheckoutChecks/bin/HandoverCheckout/IchigoPrinting.CheckoutChecks.dll --preview --preview-once
dotnet tests/IchigoPrinting.CheckoutChecks/bin/HandoverCheckout/IchigoPrinting.CheckoutChecks.dll --preview
```

Lệnh cuối giữ host loopback và in URL thật. Mở `Preview Customer A`, rồi dùng `/test-preview/reset/empty`, `/single`, `/multiple`, `/missing-design` trên cùng cổng. `Preview Customer B` thử ownership. Ctrl+C để dừng host xem giao diện; dùng `--preview --preview-once` để chạy cả FK check cuối và dọn SQLite tự động. Không đưa test host hoặc fixture vào deployment. Migration trên DB nhóm chỉ sau group review và backup/bản sao staging; không tự chạy `database update` lên `ichigo.db` dùng chung.

SDK kiểm tra tại checkpoint: `dotnet --version` = **10.0.404**, `dotnet ef --version` = **10.0.15**. Khi nhóm đã duyệt migration và có **bản sao SQLite staging** riêng, xác nhận đường dẫn bản sao rồi mới chạy từ gốc repo:

```powershell
$reviewDb = '<absolute-path-to-approved-staging-copy.db>'
dotnet ef database update 20261208071142_AddCheckoutSnapshots --project src/IchigoPrinting/IchigoPrinting.csproj --startup-project src/IchigoPrinting/IchigoPrinting.csproj --context AppDbContext --connection "Data Source=$reviewDb;Foreign Keys=True"
```

Không dùng giá trị mặc định `ichigo.db` cho lệnh này. Sau update, kiểm `PRAGMA foreign_key_check`, Order lịch sử, ba snapshot và lịch sử migration trên bản sao; chỉ triển khai DB dùng chung theo quy trình backup/review của nhóm. Lệnh `dotnet ef database update --help` trên máy checkpoint xác nhận hỗ trợ `--connection`.

**Clean workspace:** chưa xác minh. Các lệnh trên đã chạy trong working tree hiện tại chứa file untracked cần thiết; cả hai build Release biên dịch file `*.cs` mới theo mặc định của `.csproj`. Không coi đó là kiểm thử trên máy sạch.

**Source cleanup:** Không xóa source, migration, ảnh bằng chứng hoặc file của thành viên khác. Đã xóa đúng bốn output build tạm có thể tái tạo: `tests/IchigoPrinting.CheckoutChecks/bin/Prompt04Checkout`, `tests/IchigoPrinting.CartChecks/bin/Prompt04Cart`, `tests/IchigoPrinting.CartChecks/bin/Prompt05Cart`, `src/IchigoPrinting/bin/Prompt05Release` (tổng 269.353.549 byte). Output `tests/IchigoPrinting.CheckoutChecks/bin/Prompt05Checkout` đang chạy preview cuối nên giữ local, Git ignore. Không tìm thấy đường dẫn tuyệt đối, credential hoặc rule shipping fixture trong source production mới. Prototype `wwwroot/js/module/cart.js` vẫn được giữ nguyên vì còn phục vụ giao diện HTML mẫu; chỉ khác line ending ở working tree, không stage.

## Đề xuất Git handover — chưa thực thi

Đã chạy `git fetch origin` ngày 09/12/2026. Local chỉ có `main` và `feature/GD5-06-07`; remote có `main` và `responsive-layout`, không có `dev`. Feature HEAD và merge-base với `origin/main` là `c8f8ed7`; `origin/main` hiện là `a59b354`, thêm `03c6e2e` (live chat), `ea5d791` (blog) và `a59b354` (customer journey). **PR target cần nhóm xác nhận**. Không merge/rebase/reset/stage/commit/push trong audit này.

**Rủi ro tích hợp:** HIGH ở hai file mới trùng đường dẫn `Controllers/CartController.cs`, `Views/Cart/Index.cshtml`: remote dùng giỏ localStorage, nhánh này dùng Cart DB; cần thống nhất hợp đồng Add và giữ trải nghiệm chung trước khi ghép. HIGH ở `AppDbContextModelSnapshot.cs` vì remote có ba migration Chat mới, nhánh này có migration Checkout; cần hợp nhất model rồi review thứ tự migration và thử trên bản sao DB. HIGH ở `_Layout.cshtml`/`cart.css`: giữ thay đổi Blog/Chat/customer journey của remote và badge, Checkout, Design Baseline V12 của nhánh. MEDIUM ở `Program.cs` (DI/route) và Product Details remote (Add hiện theo localStorage, chưa khớp `/Cart/Add`); LOW ở `AI_USAGE_LOG.md` và `TEST_RESULTS.md` (nội dung cả hai phía cần giữ). `AppDbContext.cs` chỉ remote đổi; `Order.cs`, DBML và ERD chỉ nhánh này đổi. Không được chép đè thay đổi thành viên khác. Push nhánh riêng để review có thể tiến hành sau phê duyệt; merge vào main cần giải quyết các điểm này.

### Danh mục file đề xuất stage

- **Ứng dụng:** `Controllers/{CartController,CheckoutController}.cs`; `Services/{CartService,OrderService,LegacyVietnamProvinces,ShippingRegionResolver}.cs`; `ViewModels/{CartViewModels,CheckoutViewModels}.cs`; `ViewComponents/CartBadgeViewComponent.cs`; `Views/{Cart,Checkout,Shared/Components/CartBadge}`; `wwwroot/css/{cart,checkout}.css`; `wwwroot/js/module/{cart-ajax,checkout,confirmation}.js`; `Models/Order.cs`; `Data/V22ModelConfiguration.cs`; `Program.cs`; `Views/Shared/_Layout.cshtml` (đều dưới `src/IchigoPrinting/`).
- **Migration:** `Data/Migrations/20261208071142_AddCheckoutSnapshots.cs`, `.Designer.cs`, `AppDbContextModelSnapshot.cs`.
- **Tests:** cả hai project `tests/IchigoPrinting.CartChecks/` và `tests/IchigoPrinting.CheckoutChecks/`, chỉ `.gitignore`, `.csproj`, `Program.cs`.
- **Tài liệu:** `docs/{DATABASE_DESIGN.md,DATABASE_ERD.dbml,GD5-06-CART.md,GD5-07-CHECKOUT.md,GD5-06-07-UIUX-REVIEW.md,GD5-06-07-HANDOVER.md,TEST_RESULTS.md,AI_USAGE_LOG.md}` và `docs/images/erd.png` đã đối chiếu.
- **Ảnh:** 9 PNG trong bảng evidence ở trên.

**Đề xuất 49 path. Loại khỏi stage:** `bin/`, `obj/`, SQLite temp, Chrome profile/log, `src/IchigoPrinting/wwwroot/js/module/cart.js` (chỉ khác line ending, không khác nội dung). Hai PNG cũ trùng tình huống là **REVIEW**, vẫn giữ ở working tree. Đã fetch và so thay đổi với `origin/main`; PR target vẫn cần nhóm xác nhận.

Sau khi nhóm phê duyệt stage, chạy từ gốc repo bằng các path cụ thể; kiểm `git diff --cached --name-status` trước commit:

```powershell
git add -- src/IchigoPrinting/Controllers/CartController.cs src/IchigoPrinting/Controllers/CheckoutController.cs src/IchigoPrinting/Services/CartService.cs src/IchigoPrinting/Services/OrderService.cs src/IchigoPrinting/Services/LegacyVietnamProvinces.cs src/IchigoPrinting/Services/ShippingRegionResolver.cs src/IchigoPrinting/ViewModels/CartViewModels.cs src/IchigoPrinting/ViewModels/CheckoutViewModels.cs src/IchigoPrinting/ViewComponents/CartBadgeViewComponent.cs
git add -- src/IchigoPrinting/Views/Cart/Index.cshtml src/IchigoPrinting/Views/Checkout/Index.cshtml src/IchigoPrinting/Views/Checkout/Confirmation.cshtml src/IchigoPrinting/Views/Shared/Components/CartBadge/Default.cshtml src/IchigoPrinting/wwwroot/css/cart.css src/IchigoPrinting/wwwroot/css/checkout.css src/IchigoPrinting/wwwroot/js/module/cart-ajax.js src/IchigoPrinting/wwwroot/js/module/checkout.js src/IchigoPrinting/wwwroot/js/module/confirmation.js src/IchigoPrinting/Views/Shared/_Layout.cshtml src/IchigoPrinting/Program.cs
git add -- src/IchigoPrinting/Models/Order.cs src/IchigoPrinting/Data/V22ModelConfiguration.cs src/IchigoPrinting/Data/Migrations/20261208071142_AddCheckoutSnapshots.cs src/IchigoPrinting/Data/Migrations/20261208071142_AddCheckoutSnapshots.Designer.cs src/IchigoPrinting/Data/Migrations/AppDbContextModelSnapshot.cs
git add -- tests/IchigoPrinting.CartChecks/.gitignore tests/IchigoPrinting.CartChecks/IchigoPrinting.CartChecks.csproj tests/IchigoPrinting.CartChecks/Program.cs tests/IchigoPrinting.CheckoutChecks/.gitignore tests/IchigoPrinting.CheckoutChecks/IchigoPrinting.CheckoutChecks.csproj tests/IchigoPrinting.CheckoutChecks/Program.cs
git add -- docs/DATABASE_DESIGN.md docs/DATABASE_ERD.dbml docs/images/erd.png docs/GD5-06-CART.md docs/GD5-07-CHECKOUT.md docs/GD5-06-07-UIUX-REVIEW.md docs/GD5-06-07-HANDOVER.md docs/TEST_RESULTS.md docs/AI_USAGE_LOG.md
git add -- docs/prompt031-evidence/cart-1366.png docs/prompt031-evidence/cart-390.png docs/prompt031-evidence/province-selector-390.png docs/prompt031-evidence/checkout-resolved-1366.png docs/prompt031-evidence/checkout-missing-district-1366.png docs/prompt031-evidence/confirmation-390.png docs/prompt04-evidence/cart-checkout-reenabled-1366.png docs/prompt04-evidence/checkout-shipping-recovered-1366.png docs/prompt04-evidence/confirmation-1366.png
git diff --cached --name-status
git diff --cached --check
```

Commit gợi ý: `Implement GD5-06 cart and GD5-07 checkout with isolated verification`. Push **chỉ sau phê duyệt**: `git push -u origin feature/GD5-06-07`. PR title: `GD5-06/07: Cart, checkout request and verification handover`. PR description cần nêu F14/F15, phần F18, BR01, ba cột Order nullable, 37/70/113 test, Design Baseline V12, fixture-only shipping, phụ thuộc GD5-03/04/05/08/09/17 và các ca NOT VERIFIED. Reviewer xác nhận migration, chính sách shipping, auth/upload thật và PR target trước merge.

### PR description đề xuất

```text
Scope: GD5-06 F14 Cart; GD5-07 F15 Checkout request; shipping estimate portion of F18; BR01. Keep accepted Design Baseline V12.

Implementation: DB-backed personalized CartItems, server pricing, owner and CSRF guards, AJAX reconciliation; Checkout PendingReview Order with V01 revisions, design metadata, shipping snapshots, idempotent transaction and owner-scoped Confirmation. Checkout does not create Quote/Payment or apply voucher usage.

Schema for group review: nullable Orders.ShippingRegionCodeSnapshot, ShippingFeeAmountSnapshot, RequestedVoucherCode, with CHECK constraints. Historical orders remain NULL; migration tested on fresh and upgraded isolated SQLite only. Updated ERD PNG has been visually checked against current DBML and is included.

Verification: Release build 0 errors/0 warnings; CartChecks 37/37; CheckoutChecks 70/70; complete preview run 113/113 including final foreign_key_check. Chrome fixture: two tabs reconcile one concurrent Cart update; Checkout disabled state recovers after valid address. Browser zoom, real touch/clipboard and integrated production flow remain unverified.

Dependencies/reviewer actions: GD5-03 Product Details Add contract; GD5-04 physical file upload; GD5-05 Customer Identity; GD5-08 Quote; GD5-09 Payment; GD5-17 voucher at quote/payment. Resolve remote-main localStorage Cart versus DB Cart route/view, shared layout/CSS/DI and Chat versus Checkout model snapshot before merging. Approve migration order, shipping mapping and fee policy before activation. Confirm PR base branch. Do not treat fixture rates Q1 88,000 VND and Q7/Q10/Bình Chánh 30,000 VND as production policy.
```


## Cập nhật handover Prompt 06.2

Nội dung và danh sách stage phía trên là hồ sơ của feature branch trước khi tích hợp. Bản tích hợp hiện ở worktree integration/GD5-06-07, bắt đầu từ origin/main f43c656 rồi gộp feature 23b664f. Checkout canonical đã chuyển sang Customer Area; Identity, Product Details, Chat, Blog, Quote, Voucher, Payment và Admin của main được giữ. Upload file thật và download theo quyền đã bổ sung. Những mô tả 401/403 và đường dẫn /Checkout trong bảng cũ không còn là HTTP contract hiện hành. Kết quả, giới hạn và danh sách thay đổi mới nằm tại GD5-06-07-INTEGRATION-REPORT.md; vị trí DB ở DATABASE-HANDOVER.md. Chưa push/PR/merge main. ERD PNG cần xuất lại vì DBML cuối bổ sung Chat.
