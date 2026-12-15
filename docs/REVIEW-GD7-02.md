# GD7-02 – Rà soát độc lập luồng đặt in và kết quả khắc phục

**Nhóm 2 UEH · Phát triển ứng dụng Thương mại điện tử · Ngày 15/12/2026**
**Người thực hiện:** Nguyễn Văn Trường, có Claude hỗ trợ rà soát mã, thao tác trình duyệt và sửa lỗi.
**Nền mã:** `main` tại `6ad42d2` (VNPay Sandbox) cộng các thay đổi của lượt này. **Đầu vào:** báo cáo GD7-01 (12 phát hiện P6-01 đến P6-12), mã nguồn, `docs/REQUIREMENTS.md`, `docs/TEST_PLAN.md`, `docs/TEST_RESULTS.md`.

Lượt này áp dụng prompt đánh giá độc lập của giảng viên cho phạm vi **từ đặt hàng đến khi khách nhận hàng**, kèm kiểm thử bảo mật theo `SECURITY-TESTING.md`. Khác GD7-01 (rà soát tĩnh), mọi kết luận "Đã xác nhận" dưới đây có bằng chứng chạy thật trên trình duyệt, VNPay Sandbox và Gmail SMTP. Đăng nhập, đăng ký và phân quyền Identity nằm ngoài phạm vi sửa.

**Quy ước.** *Đã xác nhận*: tái hiện được hoặc có bằng chứng chạy thật. *Cần kiểm tra thêm*: suy ra từ mã, chưa chạy. *Đã khắc phục*: đã sửa và chạy lại đạt. *Đã sửa, chưa chạy lại*: có thay đổi mã nhưng chưa có lượt kiểm lại.

## 1. Yêu cầu chưa được đáp ứng

| Mã | Yêu cầu | Tình trạng trước | Bằng chứng | Hiện tại |
| --- | --- | --- | --- | --- |
| P6-03 | F26 tạo, mở đợt pre-order | Đã xác nhận thiếu | Chỉ có đợt trong dữ liệu demo | **Đã khắc phục**: tạo PO-202701-B/C/D, kiểm tra mã sai, trùng, hạn sai |
| P6-05 | F25 tra cứu giao dịch theo đơn cho nhân viên | Đã xác nhận thiếu | Không có màn hình | **Đã khắc phục**: bảng "Giao dịch thanh toán" có mã cổng, trạng thái, đối soát |
| P6-09 | BR10 email khi thanh toán và khi gom đợt | Đã xác nhận thiếu | Không có lời gọi gửi mail | **Đã khắc phục**: email 3 và 4 của ICH-20261215-002 đã đến hộp thư thật |
| P6-04 | F10 gửi đánh giá từ giao diện | Đã xác nhận thiếu | GD7-01 | Ngoài phạm vi lượt này (sau khi nhận hàng); chưa xử lý |
| P6-11 | README, tài liệu lệch mã | Đã xác nhận | GD7-01 | Chưa xử lý; `docs/VNPAY-SANDBOX.md` đã cập nhật |

## 2. Chức năng chỉ có giao diện hoặc chưa đủ xử lý nghiệp vụ

| Mã | Phát hiện | Mức · Xác minh | Bằng chứng | Kết quả |
| --- | --- | --- | --- | --- |
| R-01 | Khung "Việc tiếp theo" hiện nút "Tạo vận đơn" khi chưa kết nối GHN, bấm không có gì để tạo | Thấp · Đã xác nhận | Trang đơn ICH-20261215-001 khi không có `Ghn__Token` | Đã sửa, chưa chạy lại: hướng dẫn ghi nhận bàn giao bằng ô tiến độ |
| R-02 | API tra cứu VNPay (querydr) luôn trả 99 | Trung bình · Đã xác nhận | Cột ghi chú F25: "Tra cứu VNPay chưa được: mã 99"; cùng kết quả với merchant `DPBPW7I6` và `83QB6YMZ` | Còn mở, phía VNPay; luồng thanh toán không phụ thuộc |
| R-03 | Lỗi gửi email im lặng | Trung bình · Đã xác nhận | Log `SmtpException` ở bước đăng nhập Gmail, khách không nhận email nào của ICH-20261215-001 | Nguyên nhân cấu hình đã xử lý (bật xác minh 2 bước); cảnh báo cho admin còn mở |

## 3. Mô hình dữ liệu và tính nhất quán

| Mã | Phát hiện | Mức · Xác minh | Bằng chứng | Kết quả |
| --- | --- | --- | --- | --- |
| P6-01 | Giao dịch VNPay hết hạn chặn hủy đơn | Cao · Đã xác nhận bằng mã | `CustomerOrders.CancelAsync` chặn mọi Pending | Đã sửa, chưa chạy lại |
| R-04 | Báo giá chấp nhận đơn giá 0 ₫ | Cao · Đã xác nhận | Báo giá v1 0 ₫ đã gửi cho khách ở ICH-20261215-001 | Đã sửa: 1.000 đến 100.000.000 ₫ |
| R-05 | Đơn đứng "Chờ thanh toán" khi IPN trỏ máy khác | Cao · Đã xác nhận | Giao dịch "Đang chờ xác minh" sau khi VNPay báo thành công | **Đã khắc phục**: ghi nhận từ trang quay về có chữ ký |
| R-06 | Tiền về sau khi đơn đã trả bằng giao dịch khác | Cao · Cần kiểm tra thêm | Logic `ApplyVerifiedAsync` đánh dấu "Cần đối soát"; chưa tái hiện được vì querydr lỗi | Giữ nguyên thiết kế |
| R-07 | Ghi chú lịch sử lặp mã vận đơn | Thấp · Đã xác nhận | Bước Hoàn thành của ICH-20261215-001 | Đã sửa, chưa chạy lại |
| R-08 | Mã giao dịch có dấu gạch nối, trái định dạng chữ số của VNPay | Thấp · Đã xác nhận | Tài liệu VNPay ghi `vnp_TxnRef` Alphanumeric | Đã sửa cho giao dịch mới |

## 4. Trường hợp lỗi và tình huống biên chưa được kiểm thử

Đã bổ sung và chạy 13 ca dữ liệu biên (SEC-F01 đến SEC-F13 trong `docs/SECURITY-TESTING.md`). Còn chưa chạy: callback IPN thật từ VNPay (máy kiểm thử không có địa chỉ công khai ổn định), tạo vận đơn GHN thật, hai người cùng đổi địa chỉ và xác nhận báo giá đồng thời (P6-08), tạo vận đơn GHN lặp (P6-07), hai bộ test tự động sau khi cập nhật (P6-06).

## 5. Rủi ro bảo mật và quyền truy cập

Đã chạy 9 ca (SEC-S01 đến SEC-S09): khách vãng lai, khách sai vai trò, khách B truy cập 8 đường dẫn của khách A, thiếu token CSRF, giả IPN và giả trang quay về VNPay, chèn HTML vào tên và địa chỉ, rà bí mật trong repo. Tất cả đạt. Bổ sung tầng HTTP: `UseForwardedHeaders` chỉ tin proxy loopback, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy` (đã sửa, chưa đo header). P6-12 (ghi chú tiến độ khách nhìn thấy) xử lý bằng dòng nhắc dưới ô ghi chú của nhân viên.

## 6. Điểm chưa đủ bằng chứng

| Nội dung | Lý do |
| --- | --- |
| Các thay đổi "Đã sửa, chưa chạy lại" ở mục 2, 3 và L13 đến L17, L19 trong `SECURITY-TESTING.md` | Sửa sau lượt chạy; cần chạy lại trên commit nghiệm thu |
| Hiển thị 375 px sau khi sửa CSS | Chưa đo lại |
| `tests/IchigoPrinting.CheckoutChecks`, `tests/gd5-18/order_notifications.py` | Đã cập nhật fixture theo chặng Hàn Quốc, chưa chạy |
| Email cho ICH-20261215-001 và ICH-20261214-003 | Gửi lúc Gmail chưa nhận mật khẩu ứng dụng; chỉ ICH-20261215-002 có bằng chứng email |

## 7. Cải tiến ưu tiên trước nghiệm thu

1. Chạy lại toàn bộ ca "Chưa chạy lại" và hai bộ test tự động trên commit nghiệm thu, ghi SHA vào `TEST_RESULTS.md`.
2. Minh Phát gửi VNPay (hotrovnpay@vnpay.vn) hỏi quyền querydr của merchant; khi có quyền, tra cứu tự chạy không cần sửa mã.
3. Hiện cảnh báo gửi email thất bại cho admin.
4. Thử tạo vận đơn GHN staging với `Ghn__Token`, gồm bấm lặp và ghi DB lỗi (P6-07).
5. Việt hóa các thuật ngữ kỹ thuật còn lại trên trang nhân viên ("BR03", "Paid"), ẩn thông báo do chính khách tạo khỏi chuông của khách.
6. F10 đánh giá sản phẩm và cập nhật README (P6-04, P6-11).

## Phụ lục. Danh sách tệp đã sửa

Thanh toán: `Services/VnPayPaymentService.cs`, `Controllers/VnPayController.cs`, `Infrastructure/VnPayOptions.cs`, `Areas/Customer/Controllers/OrdersController.cs`, `Areas/Customer/Views/Orders/Pay.cshtml`, `Services/CustomerOrders.cs`. Báo giá: `Areas/Admin/ViewModels/QuoteManagement.cs`, `Services/QuotationService.cs`, `Areas/Admin/Views/Quotes/Edit.cshtml`. Nhân viên và đợt: `Areas/Staff/Controllers/OrdersController.cs`, `PreOrderBatchesController.cs`, `Services/PreOrderBatchService.cs`, `Services/StaffWorkflow.cs` (mới), `Services/StaffOrderQueries.cs`, `Areas/Staff/ViewModels/StaffOrderViewModels.cs`, `Areas/Staff/Views/Orders/*`, `Areas/Staff/Views/PreOrderBatches/*`, `Areas/Staff/Views/ChatInbox/Index.cshtml`, `Services/OrderProgressService.cs`. Thông báo và email: `Services/OrderNotifications.cs`, `Services/Mail.cs`, `ViewModels/OrderNotificationViewModels.cs`, `Areas/Customer/Views/OrderNotifications/Index.cshtml`. Giao diện khách: `Areas/Customer/Views/Orders/Details.cshtml`, `Index.cshtml`, `wwwroot/css/orders.css`, `admin-catalog.css`, `staff-preorder.css`. Hạ tầng: `Program.cs`. Kiểm thử: `tests/IchigoPrinting.CheckoutChecks/Program.cs`, `tests/gd5-18/order_notifications.py`.

## Rà soát lần 2 (GD7-03)

Người thực hiện: Nguyễn Văn Trường. Phạm vi: luồng đặt in từ giỏ hàng đến khi khách nhận hàng, và bảo mật của luồng này. Không bao gồm đăng nhập, đăng ký, phân quyền Identity (phần của Diệu Thảo), trang Sản phẩm, danh mục, banner (Gia Khang).

Căn cứ: mã nguồn nhánh `main` tại `cbd0185` cộng các thay đổi GD7-03, `docs/SECURITY-TESTING.md`, `docs/TEST_RESULTS.md`, kiểm thử trên trình duyệt ngày 15/12/2026 (E2E-06). Mỗi nhận xét ghi rõ **[Đã xác nhận]** khi có bằng chứng chạy thực tế hoặc dòng mã cụ thể, **[Cần kiểm tra]** khi mới là suy luận từ mã.

### 1. Yêu cầu chưa được đáp ứng

| Nhận xét | Bằng chứng | Trạng thái |
| --- | --- | --- |
| Báo giá không có phí nhập khẩu và thuế GTGT, nên tổng tiền không phản ánh chi phí thật của mô hình in tại Hàn Quốc | Trang báo giá cũ chỉ có tiền hàng, giảm giá, phí giao | **[Đã xác nhận]**, đã sửa (L20) |
| Email thanh toán không có biên nhận | Email "Đã thanh toán" chỉ báo trạng thái | **[Đã xác nhận]**, đã thêm phần biên nhận; chờ kiểm hộp thư |
| Khách không nhận được link theo dõi vận đơn | Email chỉ có mã | **[Đã xác nhận]**, đã thêm link GHN và email báo sự cố giao hàng |
| Đợt pre-order không sửa, không hủy được (CRUD thiếu U và D) | `PreOrderBatchesController` chỉ có Create, Open, Add, Remove, Close, Export | **[Đã xác nhận]**, đã thêm sửa và hủy đợt rỗng (L28), chưa chạy lại |

### 2. Chức năng chỉ có giao diện hoặc chỉ có backend

| Nhận xét | Bằng chứng | Trạng thái |
| --- | --- | --- |
| MoMo: có endpoint quay về và IPN nhưng không có nút thanh toán MoMo cho khách | `Controllers/MoMoController.cs`, `OrdersController.MoMoReturn`; không view nào gọi tạo giao dịch MoMo | **[Đã xác nhận]**, nhóm quyết định gỡ: đã xóa controller, service, cấu hình và action quay về; VNPay là cổng duy nhất |
| API tra cứu VNPay (querydr) có mã nhưng luôn trả 99 | Log máy chủ, cả hai merchant | **[Đã xác nhận]**. Luồng thanh toán không phụ thuộc API này |
| Báo giá cũ hiện "Vận chuyển ... Đã gồm trong giá" khi phí quốc tế bằng 0 | Đơn ICH-20261215-003 | **[Đã xác nhận]**, hiển thị đúng ý nghĩa, không phải lỗi |

### 3. Mô hình dữ liệu và tính nhất quán

| Nhận xét | Bằng chứng | Trạng thái |
| --- | --- | --- |
| Tổng báo giá được bảo vệ ở cả ứng dụng và cơ sở dữ liệu | `CK_Quotes_Amounts`, `CustomerOrders` (chấp nhận), `PreOrderBatchService.EvaluateAsync` (gom đợt) cùng công thức `Subtotal − Discount + ImportFee + Shipping` | **[Đã xác nhận]** (SEC-F16) |
| Thuế lưu theo báo giá (`VatRatePercent`), không lưu số tiền thuế | Tránh lệch khi khách đổi mã giảm giá; số thuế tính lại từ tổng | Thiết kế có chủ đích |
| Thuế suất tự chuyển 8% → 10% từ 01/01/2027 | `TaxPolicy.VatRatePercent` | **[Cần kiểm tra]** nếu Quốc hội gia hạn mức 8% thì sửa một hằng số |
| Đợt bị hủy không xóa khỏi bảng, chỉ đổi trạng thái | `CancelAsync` | Thiết kế có chủ đích, giữ lịch sử |
| Bộ test `CheckoutChecks` từng không biên dịch sau migration 14/12; Vĩnh Trí đã khôi phục ở `2588883` (183/183 đạt trên `cbd0185`) | `docs/TEST_RESULTS.md`, mục kiểm chứng repository cleanup | **[Đã xác nhận]** 183/183 đạt trên mã GD7-03 sau khi cập nhật 3 ca so chữ theo giao diện mới |

### 4. Trường hợp lỗi và tình huống biên chưa kiểm thử

- GHN báo "giao không thành công" hoặc "hoàn hàng": mã gửi email báo sự cố đã có nhưng môi trường thử của GHN không cho đổi trạng thái vận đơn từ phía shop. **[Cần kiểm tra]**
- Hai nhân viên cùng gửi báo giá cho một đơn cùng lúc: có `ExpectedQuoteId` và khóa duy nhất, chưa thử trên trình duyệt. **[Cần kiểm tra]**
- Đơn nhiều sản phẩm, mỗi sản phẩm hai mặt in, một mặt bị từ chối: đã kiểm ở GD7-02 với một sản phẩm; chưa thử nhiều sản phẩm. **[Cần kiểm tra]**
- Đổi mức thuế khi báo giá được lập trước 01/01/2027 và thanh toán sau ngày đó: theo mã, báo giá giữ 8%. **[Cần kiểm tra]**
- Trang lỗi và HSTS chỉ bật ngoài Development: chưa kiểm trên hosting. **[Cần kiểm tra]**

### 5. Rủi ro bảo mật và quyền truy cập

| Rủi ro | Bằng chứng | Trạng thái |
| --- | --- | --- |
| Khách B thao tác trên báo giá, đơn, thanh toán của khách A | SEC-S03, SEC-S04, SEC-S11: 404 | **[Đã xác nhận]** an toàn |
| Khách mở trang quản trị báo giá | SEC-S10 | **[Đã xác nhận]** bị chặn |
| Dò mã giảm giá riêng tư, dò mã nhận hàng | Trước đây không giới hạn | **[Đã xác nhận]**, đã thêm giới hạn tần suất (SEC-S12) |
| Script lạ chạy trong trang | Trước đây không có CSP | **[Đã xác nhận]**, đã thêm CSP (SEC-S13) |
| Phí âm hoặc quá lớn gửi thẳng lên máy chủ | SEC-F14, SEC-F15 | **[Đã xác nhận]** bị chặn |
| Bí mật trong repo | SEC-S09 | **[Đã xác nhận]** không có |
| Tài khoản thử nghiệm `@demo.ichigo.test` còn trong cơ sở dữ liệu khi lên hosting | `DemoData` chỉ chạy trong Development | **[Cần kiểm tra]** trên cơ sở dữ liệu hosting của Diệu Thảo |

### 6. Điểm chưa đủ bằng chứng

- Email biên nhận thanh toán và email vận đơn của ICH-20261215-004: đã gửi theo log, chờ ảnh chụp hộp thư.
- Các lỗi L24, L28 đến L33 đã sửa trong mã nhưng chưa chạy lại.
- Trang đơn mới của khách ở 375 px đã đo, không tràn sau khi sửa CSS; trang nhân viên chưa đo.
- `CheckoutChecks` 183/183 và `CartChecks` 56/56 đạt trên mã GD7-03; `gd5-18` chưa chạy lại.

### 7. Cải tiến nên ưu tiên trước nghiệm thu

1. Chạy lại các ca "Chưa chạy lại". Hai đợt GD512-DEMO đã được hủy bằng chức năng hủy đợt mới.
2. Chạy lại `gd5-18` trên mã GD7-03.
3. Đo giao diện 375 px các trang đơn mới.
4. Báo Minh Phát việc đã gỡ MoMo; giao dịch MoMo cũ trong cơ sở dữ liệu (nếu có) vẫn hiển thị trong lịch sử.
5. Khách đang nhận thông báo chuông cho chính thao tác của mình (ví dụ khi tự xác nhận báo giá); nên chỉ báo việc do Ichigo làm.

### Phụ lục. Tệp thay đổi trong GD7-03

Báo giá và thuế: `Models/Quote.cs`, `Data/V22ModelConfiguration.cs`, `Data/Migrations/20261215060000_AddQuoteImportFeeAndVat*.cs`, `Data/Migrations/AppDbContextModelSnapshot.cs`, `Services/TaxPolicy.cs`, `Services/QuotationService.cs`, `Services/QuoteVouchers.cs`, `Services/CustomerOrders.cs`, `Services/PreOrderBatchService.cs`, `Areas/Admin/ViewModels/QuoteManagement.cs`, `Areas/Admin/Controllers/QuotesController.cs`, `Areas/Admin/Views/Quotes/Edit.cshtml`, `wwwroot/js/module/quote-editor.js`.

Trang đơn và điều hướng: `Areas/Customer/Views/Orders/Details.cshtml`, `Areas/Customer/Views/Orders/Pay.cshtml`, `Areas/Customer/Controllers/OrdersController.cs`, `Areas/Staff/Views/Orders/Details.cshtml`, `Areas/Staff/ViewModels/StaffOrderViewModels.cs`, `Services/StaffOrderQueries.cs`, `Models/OrderStatusText.cs` (thêm `OrderJourney`), `wwwroot/css/orders.css`, `wwwroot/css/admin-catalog.css`, `wwwroot/js/module/checkout-voucher.js`, `wwwroot/js/module/notify.js`, `wwwroot/js/module/catalog-journey.js`, `Areas/Admin/Views/Shared/_Layout.cshtml`.

Vận đơn và email: `Services/GhnShipping.cs`, `Services/CarrierShipments.cs`, `Services/Mail.cs`, `Views/Shared/_DeliverySummary.cshtml`, `Areas/Staff/Controllers/OrdersController.cs`.

Đợt pre-order: `Areas/Staff/Controllers/PreOrderBatchesController.cs`, `Areas/Staff/Views/PreOrderBatches/Details.cshtml`, `Areas/Staff/Views/PreOrderBatches/Index.cshtml`, `wwwroot/css/staff-preorder.css`.

Bảo mật: `Program.cs`, `Areas/Customer/Controllers/CheckoutController.cs`, `Controllers/CartController.cs`; gỡ MoMo: xóa `Controllers/MoMoController.cs`, `Services/MoMoPaymentService.cs`, `Infrastructure/MoMoOptions.cs`.

Dữ liệu và chính sách: `Data/DemoData.cs`, `Data/PreOrderBatchDemo.cs`, `Views/Policies/Ordering.cshtml`.
