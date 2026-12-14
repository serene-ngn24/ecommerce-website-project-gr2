# GD7-02 – Rà soát độc lập luồng đặt in và kết quả khắc phục

**Nhóm 2 UEH · Phát triển ứng dụng Thương mại điện tử · Ngày 15/12/2026**
**Người thực hiện:** Nguyễn Văn Trường, có Claude hỗ trợ rà soát mã, thao tác trình duyệt và sửa lỗi.
**Nền mã:** `main` tại `6ad42d2` (VNPay Sandbox) cộng các thay đổi của lượt này. **Đầu vào:** báo cáo GD7-01 (12 phát hiện P6-01 đến P6-12), mã nguồn, `docs/REQUIREMENTS.md`, `docs/TEST_PLAN.md`, `docs/TEST_RESULTS.md`.

Lượt này áp dụng prompt đánh giá độc lập của giảng viên cho phạm vi **từ đặt hàng đến khi khách nhận hàng**, kèm kiểm thử bảo mật theo Chương IV. Khác GD7-01 (rà soát tĩnh), mọi kết luận "Đã xác nhận" dưới đây có bằng chứng chạy thật trên trình duyệt, VNPay Sandbox và Gmail SMTP. Đăng nhập, đăng ký và phân quyền Identity nằm ngoài phạm vi sửa.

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
| Các thay đổi "Đã sửa, chưa chạy lại" ở mục 2, 3 và L13 đến L17, L19 trong Chương IV | Sửa sau lượt chạy; cần chạy lại trên commit nghiệm thu |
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
