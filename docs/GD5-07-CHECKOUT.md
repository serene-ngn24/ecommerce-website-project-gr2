# GD5-07 — Database extension và checkout

> **Ghi chú tích hợp 11/12/2026:** Các phần ghi trước Prompt 06.2 là lịch sử feature branch. Xem mục cập nhật cuối tài liệu và GD5-06-07-INTEGRATION-REPORT.md để biết contract hiện hành.
**Prompt 03 UI/UX:** `ShippingRegionResolver` dùng cấu hình `Shipping:AddressRules` để nhận diện mã vùng TP.HCM; `ShippingFees` vẫn quyết định phí. Production thiếu mapping được duyệt nên giữ dropdown hiện tại. Host `CheckoutChecks --preview` có hai vùng phí test và giao diện tự ước tính qua `/Checkout/EstimateShipping`. POST resolve lại, không tin vùng/phí client. Confirmation dạng ticket lấy dòng từ revision V01 và phí snapshot, không dựng tổng lịch sử từ giá catalog hiện tại. Xem [Design Baseline V5](GD5-06-07-UIUX-REVIEW.md).

**Phạm vi:** F15, phần phí và tổng dự kiến của F18, BR01; nhánh `feature/GD5-06-07`. Đây là đề xuất tích hợp của Vĩnh Trí, chưa phải schema được cả nhóm phê duyệt. Checkout chỉ gửi yêu cầu đặt in. Báo giá chính thức và thanh toán thuộc GD5-08/09.

**Cập nhật implementation hiện tại:** `QuotationService` và Admin/Staff `/Admin/Quotes` tạo, gửi và tạo revision Quote chỉ từ latest design revision đã duyệt. Quote đầu lấy mã vùng/phí từ Order snapshot, bao gồm phí 0; thiếu snapshot thì bị chặn, không fallback. Mỗi phiên bản Quote lưu địa chỉ giao hàng riêng. Revision không đổi địa chỉ giữ phí Quote trước; thay địa chỉ thì resolve vùng và phí active mới, không sửa Order snapshot. Migration `20261208120000_AddQuoteDeliveryAddressSnapshots` thêm cột address snapshot nullable để bảo toàn Quote lịch sử. Chỉ kiểm thử trên SQLite tạm; không tự áp migration lên database dùng chung/production. Luồng duyệt thiết kế của Staff chưa có.

## Luồng và code

`GET /Checkout` yêu cầu principal có role `Customer` và `NameIdentifier` là `ApplicationUser.Id`. `OrderService` đọc lại `CartService`, giá quy cách hiện hành qua `ProductCatalog`, metadata file và các dòng `ShippingFees.IsActive`. Form chỉ gửi địa chỉ, mã vùng, voucher đề nghị và token được Data Protection ký, gắn với `UserId` cùng fingerprint giỏ, giá, file và bảng phí. Giá, phí, trạng thái đơn, UserId gửi thêm từ client đều bị bỏ qua.

`POST /Checkout` có anti-forgery, DataAnnotations và xác minh lại trên server. Thay đổi giỏ, file, giá hoặc bảng phí so với GET trả lỗi để khách xem lại. Trong một SQLite transaction, service kiểm tra token và quyền sở hữu, tạo `Order` PendingReview với mã `ICH-yyyyMMdd-xxx` theo Asia/Bangkok, địa chỉ và phí snapshot, các `OrderItems`, `OrderItemRevisions` số 1 (V01), bản ghi `DesignFiles` chính thức, `OrderStatusHistory`, rồi xóa đúng CartItems đã chuyển. Transaction rollback nếu bước nào lỗi. Thành công dùng Post/Redirect/Get tới `/Checkout/Confirmation/{id}`; trang xác nhận lọc theo chủ đơn. Không tạo Quote, Payment, mức giảm voucher hay thanh toán.

Mỗi CartItem phải có file mặt trước; quy cách hai mặt cần cả mặt sau. File hiện hành là phiên bản lớn nhất theo từng mặt. Service kiểm tra `UploadedByUserId`, rồi sao chép metadata của file hiện hành sang revision V01 với cùng `StorageKey`, tên, MIME, kích thước, hash, người upload và thời điểm upload. Bản ghi tạm trên CartItem bị cascade xóa cùng CartItem; file vật lý không bị xóa. Các phiên bản tạm cũ không được đưa vào revision, theo quy tắc file hiện hành trong thiết kế DB. Khi GD5-04 tích hợp, cần xác minh StorageKey thực sự tồn tại trong kho file và chính sách dọn file cũ.

Unique `(UserId, CheckoutToken)` và `OrderCode` trong DB là chốt chống ghi trùng. Cùng token thành công trả đơn cũ cho đúng chủ, không đụng giỏ mới. Cùng token với địa chỉ khác trả conflict. Hai token trên cùng giỏ được SQLite transaction tuần tự hóa; request sau gặp giỏ rỗng hoặc fingerprint đã đổi. Lỗi busy/locked/unique có tối đa ba lượt xử lý lại, ghi log; không retry vô hạn. Tối đa 999 mã/ngày theo format ba chữ số hiện hành.

## GD4-02 — Schema và migration

Migration `20261208071142_AddCheckoutSnapshots` chỉ thêm vào `Orders`:

| Cột | SQLite / C# | Quy tắc |
| --- | --- | --- |
| `ShippingRegionCodeSnapshot` | `TEXT` / `string?` | Mã vùng tại checkout; cùng NULL hoặc cùng có giá trị với phí. |
| `ShippingFeeAmountSnapshot` | `INTEGER` / `long?` | Đơn vị đồng, không âm; đọc từ `ShippingFees.FeeAmount`. |
| `RequestedVoucherCode` | `TEXT` / `string?`, tối đa 128 | Mã khách đề nghị; trim và uppercase; có thể NULL. |

Ba cột nullable để đơn lịch sử không có thông tin đáng tin cậy giữ NULL; không backfill phí 0. CHECK constraint buộc vùng và phí cùng có giá trị, phí không âm, mã voucher uppercase và độ dài hợp lệ. `OrderService` luôn ghi hai snapshot cho đơn mới. EF model, migration và DBML đã đồng bộ. Người dùng đã xuất lại `docs/images/erd.png` từ DBML hiện hành; ảnh đã được kiểm trực quan và bảng Orders thể hiện đủ ba cột mới. PNG này thuộc danh sách stage đề xuất, chưa được stage.

Đã thử migration trên SQLite file mới và file ở migration `20261207190355_AddProductOptionPromotions` có một Order cũ. Dữ liệu cũ còn nguyên, ba cột mới NULL, `PRAGMA foreign_key_check` sạch, EF `HasPendingModelChanges()` false. Không chạy migration trên DB nhóm. Nếu thành viên khác thêm migration đồng thời, rebase/điều chỉnh thứ tự migration và sinh lại migration mới sau khi nhóm thống nhất; không sửa hoặc xóa migration đã áp dụng trên DB dùng chung. Kiểm tra lại snapshot, CHECK và migration trên bản sao DB trước khi áp dụng chung.

## Giá, phí và voucher

Tiền hàng ở giỏ và checkout là **tham khảo**, gồm giá ưu đãi theo quy cách còn hiệu lực do `CartService` lấy từ `ProductCatalog`. Phí được đọc lại từ vùng đang hoạt động trong `ShippingFees`; tổng dự kiến bằng tiền hàng tham khảo cộng phí, **trước voucher chính thức**. JS chỉ cập nhật giao diện khi đổi vùng; server luôn tính lại. Revision V01 lưu `ReferenceUnitPriceSnapshot` theo schema, không coi tổng dự kiến là báo giá chính thức.

`RequestedVoucherCode` chỉ ghi ý định của khách. Checkout không tạo `VoucherId`, không ghi `Quote.VoucherCodeSnapshot`, không trừ tiền, không giữ hay tiêu hao lượt. Khi lập Quote, `QuotationService` kiểm tra lại mã qua `QuoteVouchers` và lưu mức giảm/tổng trên đúng revision. Quote đầu lấy `ShippingFeeAmountSnapshot` trên Order; revision chỉ tính lại khi địa chỉ thay đổi, còn địa chỉ không đổi thì giữ phí Quote trước. F18 về **tổng cuối** dùng công thức của Quote đã gửi/xác nhận.

## Hợp đồng tích hợp

| Module | Contract | Tình trạng |
| --- | --- | --- |
| GD5-03 Product Details | `POST /Cart/Add` với `ProductOptionId`, `Quantity`, `CustomerNote`, anti-forgery; server lấy UserId. Tạo CartItem trước upload. `Products/Details/{id}` cần có để liên kết gợi ý mở được. | Cart endpoint hoạt động; UI chi tiết còn chờ tích hợp. |
| GD5-04 Upload Design | Gắn `DesignFiles.CartItemId`; xác minh chủ CartItem và `UploadedByUserId`; mặt Front luôn bắt buộc, Back khi `PrintSides == 2`. File hiện hành được sao metadata sang V01 trước xóa cart. | Checkout kiểm tra và chuyển metadata; upload/kho file thật còn chờ. |
| GD5-05 Identity | Principal Customer đã xác thực, `ClaimTypes.NameIdentifier` là `ApplicationUser.Id`; cần route đăng nhập/challenge thật khi ghép. | Guard checkout hoạt động; đăng nhập production chưa tích hợp đầy đủ. Test login chỉ trong project `tests/`. |
| GD5-08 Review & Quote | Đọc Order, OrderItems, latest approved revisions, DesignFiles, Order shipping snapshot, RequestedVoucherCode. Admin/Staff lập/gửi Quote; mỗi revision lưu địa chỉ/phí độc lập. | Luồng tạo/gửi Quote có trong `Areas/Admin/Quotes`; quy trình duyệt thiết kế và phí production vẫn cần xác nhận. |
| GD5-09 Payment | Chỉ thanh toán theo Quote chính thức đã được khách xác nhận, sau duyệt thiết kế. | Customer accept/payment đọc cùng QuoteId và TotalAmount của phiên bản đó; thanh toán vẫn là mô phỏng. |
| GD5-17 Voucher | RequestedVoucherCode chưa phải voucher được áp dụng; checkout không tiêu hao lượt. | Quote kiểm tra/lưu voucher trên chính revision; accept/payment recheck theo Quote đã gửi/xác nhận. |

## Chạy kiểm thử và preview độc lập

Từ thư mục gốc repo trong PowerShell:

```powershell
dotnet build .\src\IchigoPrinting\IchigoPrinting.csproj -c Release --no-restore
dotnet run --project .\tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj -c Release -p:OutputPath=bin/CheckoutChecksPreview/ -p:CustomAfterMicrosoftCommonTargets= --no-restore -- --preview
```

Chương trình chạy các ca kiểm thử trên SQLite file tạm riêng, sau đó in `Preview Customer A/B` với cổng thực tế và giữ host chạy. Mở URL Customer A được in ra, thử giỏ, tăng/giảm số lượng, gợi ý, checkout, đổi vùng, nhập voucher và gửi yêu cầu. Route `/test-login/{id}` chỉ tồn tại trong host kiểm thử; ứng dụng chính không có bypass. Fixture dùng metadata thiết kế hợp lệ trong DB thử, chưa chứng minh file vật lý của GD5-04. Nhấn Ctrl+C để dừng. Dùng output riêng vì tiến trình CartChecks cũ đã được báo cáo còn chạy và có thể khóa file output mặc định. Kết quả chi tiết ở [TEST_RESULTS.md](TEST_RESULTS.md).

### Reset giỏ phục vụ review UI/UX

Chỉ host `CheckoutChecks` có `GET /test-preview/reset/{scenario}`. Đăng nhập fixture Customer A qua URL `Preview Customer A` trước; các URL reset yêu cầu cookie này, trả 403 nếu thiếu hoặc là Customer B. Mỗi lần mở URL, host thay **chỉ giỏ Customer A** trong transaction SQLite thử rồi chuyển về `/Cart`; đơn đã tạo vẫn còn nên có thể checkout nhiều lượt. Không dùng các URL này trên ứng dụng production.

| Scenario | URL theo host | Kết quả |
| --- | --- | --- |
| Giỏ trống | `/test-preview/reset/empty` | Không có CartItem. |
| Một sản phẩm | `/test-preview/reset/single` | Một Slogan, file Front hợp lệ. |
| Nhiều sản phẩm | `/test-preview/reset/multiple` | Ba dòng: Slogan, Uchiwa một mặt, Uchiwa hai mặt; bốn metadata file đúng mặt. |
| Thiếu thiết kế | `/test-preview/reset/missing-design` | Một Slogan thiếu Front, checkout bị chặn. |

Fixture chỉ chứa metadata file trong SQLite thử. URL và cổng đầy đủ được in khi chạy `--preview`; thay thế cổng nếu khởi động lại host.

### Prompt 03.1 — địa chỉ và vùng giao hàng

Chọn đúng một trong 63 tỉnh/thành thuộc mô hình địa chỉ lịch sử năm 2024; danh mục đối chiếu [Công báo 25/3/2024, Phụ lục I trang 72–73](https://congbao.chinhphu.vn/tai-ve-van-ban-so-04-vbhn-bgtvt-41472-49296?format=pdf#page=38). Đây là danh mục tương thích địa chỉ cũ, không phải đơn vị hành chính hiện hành. `LegacyVietnamProvinces` là dữ liệu local và validation server; không mặc định TP.HCM. Phường/xã không còn là trường bắt buộc; khách có thể ghi trong `AddressLine`. `Order.Ward` lưu rỗng khi không cung cấp để tương thích schema lịch sử `NOT NULL`, dữ liệu cũ giữ nguyên.

Preview tự động nhận 22 địa phương/alias TP.HCM từ cấu hình chỉ ở test host. `LOCAL_TEST` = 88.000đ (Quận 1), `SECOND_TEST` = 30.000đ (những địa phương fixture còn lại, gồm Quận 7/10 và Bình Chánh); cả hai phí đọc từ `ShippingFees` SQLite thử. Đây là mức fixture, không biểu diễn khoảng cách hay giá vận chuyển được nhóm duyệt. Quận 2/9 cũ được nhận dạng dưới TP Thủ Đức. Nếu địa chỉ thiếu/quá mơ hồ, xung đột khu vực hoặc tỉnh ngoài phạm vi, UI không hiện phí cũ hoặc tổng hoàn chỉnh. Final POST tính lại vùng/phí và giữ snapshot. Khi production chưa có `Shipping:AddressRules`, lựa chọn vùng thủ công đang có vẫn là fallback; cần nhóm phê duyệt mapping và bảng phí trước khi bật tự động.

### Prompt 04 — Hồi quy checkout

CheckoutChecks thường 70/70 PASS; preview đạt 112 assertion trước khi host chờ review. Các assertion mới xác minh từng địa phương preview, Q1/Q10/11/12, fee thiếu hoặc tắt, final POST bỏ qua region hint giả, địa chỉ thiếu hoặc mâu thuẫn không tạo Order/không xóa Cart, CSRF sai, email/note sai và điện thoại `+84`. Chrome headless kiểm tra đổi địa chỉ xóa phí cũ ngay, mất mạng rồi retry, phản hồi Q1 đến chậm không ghi đè Q10 mới hơn, selector tỉnh bằng bàn phím, Confirmation có ảnh sản phẩm, danh sách dài mở rộng, CTA 1366×768 và các nhánh Clipboard mô phỏng. Fixture và chính sách phí không được đưa vào production trước khi nhóm duyệt. Kết quả/giới hạn tại [TEST_RESULTS.md](TEST_RESULTS.md).


## Tình trạng sau tích hợp Prompt 06.2

Các route /Checkout trong mô tả lịch sử phía trên đã đổi: Customer/CheckoutController là canonical GET /Customer/Checkout, POST /Customer/Checkout/Submit, POST /Customer/Checkout/EstimateShipping và GET /Customer/Checkout/Success/{id}. GET /Checkout cũ chỉ redirect; POST cũ không còn. OrderService sử dụng Identity, Cart DB và file vật lý thật, kiểm tra hash trước khi tạo Order. Khi chưa có Shipping:AddressRules được duyệt, checkout bị chặn; không còn lựa chọn vùng thủ công làm fallback. Preview độc lập dùng LOCAL_DEMO/20.000đ. CheckoutChecks hiện 73/73 PASS, preview-once 116/116 PASS trên Debug. Giá là giá hiện hành do server tính; voucher tại Checkout chỉ ghi requested code, báo giá chính thức thuộc luồng Quote. Xem báo cáo tích hợp và DATABASE-HANDOVER.md.


### Prompt 06.3 — preview 22 địa phương
`appsettings.Development.json` khai báo 22 AddressRules theo địa giới TP.HCM cũ. Tất cả chỉ map tới `HCMC_PREVIEW`; `ShippingFees` trên DB preview chứa region này với phí thử 20.000đ, tên hiển thị trung tính. Không có rule production trong `appsettings.json`. Alias có dấu/không dấu, Q10/Q.10, Huyện và TP. Thủ Đức do resolver chuẩn hóa; địa chỉ thiếu hoặc mâu thuẫn không được tính phí. Đây không phải chính sách giá được nhóm phê duyệt.
