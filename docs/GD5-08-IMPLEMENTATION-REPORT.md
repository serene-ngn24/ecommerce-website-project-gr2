# GD5-08 — Báo cáo triển khai và bàn giao

## Trạng thái bàn giao

GD5-08 (F22, F23, F24, F28) đã được kiểm tra trên working tree của nhánh `feature/quotation-management`.

- HEAD: `e9b68547795010f1c79128d87b742f3f96c2e6b9`.
- Build ứng dụng và CheckoutChecks thành công; lần chạy cuối có bật tạo ảnh F24 đạt 178/178 CheckoutChecks (173 kiểm tra chức năng và 5 kiểm tra ảnh).
- Có ảnh minh chứng trong bốn thư mục F22, F23, F24, F28.
- Các thay đổi vẫn ở working tree, chưa commit/merge; báo cáo này không xác nhận đã tích hợp vào nhánh chung.

## Phạm vi và implementation

| F | Chức năng đã triển khai/kiểm tra | Thành phần chính |
|---|---|---|
| **F22 — Staff order processing** | Danh sách đơn, lọc trạng thái, xem chi tiết khách hàng/sản phẩm/design revision/Quote/history; file thiết kế dùng endpoint tải xuống được bảo vệ. | `Areas/Staff/Controllers/OrdersController.cs` (`Index`, `Details`); `Services/StaffOrderQueries.cs`; `Areas/Staff/ViewModels/StaffOrderViewModels.cs`; `Areas/Staff/Views/Orders/` |
| **F23 — Design review** | Staff/Admin duyệt hoặc từ chối file của revision mới nhất; từ chối cần lý do; thiết kế bị từ chối chuyển đơn sang `RevisionRequired` và ghi history; khách hàng tải revision mới lên, các file cũ và kết quả review được giữ lại. | `DesignRevisions.ReviewFileAsync`, `DesignRevisions.ReuploadAsync`; Staff `OrdersController.Review`; Customer `OrdersController` và `Areas/Customer/Views/Orders/Details.cshtml` |
| **F24 — Quotation management** | Staff/Admin tạo báo giá và cập nhật bằng revision mới; kiểm tra design revision trước khi gửi. Khách hàng xem và xác nhận Quote hiện hành; xác nhận chuyển đơn sang `AwaitingPayment`. Các revision cũ được supersede; voucher, Quote, Accept và payment được kiểm tra trong cùng luồng nghiệp vụ hiện có. | `QuotationService.SaveAndSendAsync`; Admin `QuotesController` (`Index`, `Edit`, `Save`); `CustomerOrders.AcceptQuoteAsync`; Customer `OrdersController.AcceptQuote`; `Areas/Customer/Views/Orders/Details.cshtml` |
| **F28 — Production/delivery progress** | Chỉ cho phép transition kế tiếp hợp lệ: `Batched → InProduction → Shipping → Completed`; vào sản xuất cần thỏa điều kiện batch/Quote/payment/design. Cập nhật tracking/dự kiến giao, concurrency token và `OrderStatusHistory` trong transaction. | `OrderProgressService.GetAvailableNextStatusesAsync`, `UpdateStatusAsync`; Staff `OrdersController.UpdateProgress`; `Areas/Staff/Views/Orders/Details.cshtml` |

## Authorization và bảo vệ request

- Staff order endpoints được bảo vệ server-side bằng `[Authorize(Roles = "Staff,Admin")]`.
- Quản lý Quote dùng `[Authorize(Roles = "Admin,Staff")]` và `AutoValidateAntiforgeryToken`; thao tác POST F23/F28 có `ValidateAntiForgeryToken`.
- Customer chỉ xem đơn thuộc tài khoản của mình và xác nhận Quote qua action Customer; kiểm thử HTTP xác nhận Guest/Customer bị từ chối khỏi các endpoint nội bộ tương ứng.
- F24 không nhận shipping fee từ client; dữ liệu gửi lên được kiểm tra tại service. Kiểm thử POST thiếu CSRF, form không hợp lệ và quyền truy cập đã chạy.

## Ảnh minh chứng

Ảnh được chụp từ ứng dụng đang chạy trong test host cô lập với dữ liệu kiểm thử, không phải ảnh minh họa dựng thủ công.

**F22 — `docs/evidence/minh-chung-gd5-08-f22/`**

- [f22-orders-desktop.png](evidence/minh-chung-gd5-08-f22/f22-orders-desktop.png)
- [f22-order-details-desktop.png](evidence/minh-chung-gd5-08-f22/f22-order-details-desktop.png)
- [f22-order-details-mobile.png](evidence/minh-chung-gd5-08-f22/f22-order-details-mobile.png)

**F23 — `docs/evidence/minh-chung-gd5-08-f23/`**

- [f23-order-design-pending.png](evidence/minh-chung-gd5-08-f23/f23-order-design-pending.png)
- [f23-order-design-pending-mobile.png](evidence/minh-chung-gd5-08-f23/f23-order-design-pending-mobile.png)
- [f23-approve-design.png](evidence/minh-chung-gd5-08-f23/f23-approve-design.png)
- [f23-reject-design.png](evidence/minh-chung-gd5-08-f23/f23-reject-design.png)
- [f23-revision-required.png](evidence/minh-chung-gd5-08-f23/f23-revision-required.png)
- [f23-customer-reupload.png](evidence/minh-chung-gd5-08-f23/f23-customer-reupload.png)
- [f23-new-revision-pending.png](evidence/minh-chung-gd5-08-f23/f23-new-revision-pending.png)

**F24 — `docs/evidence/minh-chung-gd5-08-f24/`**

- [f24-staff-create-quote.png](evidence/minh-chung-gd5-08-f24/f24-staff-create-quote.png)
- [f24-staff-update-quote.png](evidence/minh-chung-gd5-08-f24/f24-staff-update-quote.png)
- [f24-customer-view-quote.png](evidence/minh-chung-gd5-08-f24/f24-customer-view-quote.png)
- [f24-customer-accept-quote.png](evidence/minh-chung-gd5-08-f24/f24-customer-accept-quote.png)
- [f24-customer-accepted.png](evidence/minh-chung-gd5-08-f24/f24-customer-accepted.png)
- [f24-order-after-accept.png](evidence/minh-chung-gd5-08-f24/f24-order-after-accept.png)

**F28 — `docs/evidence/minh-chung-gd5-08-f28/`**

- [f28-current-status.png](evidence/minh-chung-gd5-08-f28/f28-current-status.png)
- [f28-update-progress.png](evidence/minh-chung-gd5-08-f28/f28-update-progress.png)
- [f28-updated-status.png](evidence/minh-chung-gd5-08-f28/f28-updated-status.png)
- [f28-order-history.png](evidence/minh-chung-gd5-08-f28/f28-order-history.png)
- [f28-mobile.png](evidence/minh-chung-gd5-08-f28/f28-mobile.png)

## Kiểm thử và xác minh

Đã chạy trên working tree hiện tại:

- `dotnet build src\IchigoPrinting\IchigoPrinting.csproj --no-restore` — **PASS**, 0 warning, 0 error.
- `dotnet build tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj --no-restore` — **PASS**, 0 warning, 0 error.
- `dotnet run --no-build --project tests/IchigoPrinting.CheckoutChecks/IchigoPrinting.CheckoutChecks.csproj` — **PASS, 173/173** trên SQLite tạm.
- Lần chạy có bật `ICHIGO_F24_SCREENSHOT_DIR` để chụp ảnh hậu Accept — **PASS, 178/178**; năm assertion bổ sung xác nhận ảnh được tạo.
- Bộ kiểm tra bao gồm migration/model trên SQLite tạm, Quote GHN/non-GHN và revision, voucher/Accept/payment, F22 list/filter/details, F23 approve/reject/reupload, F28 transition/history, authorization/CSRF và luồng checkout liên quan.
- Năm ảnh F24 đã tồn tại trước lần xác minh cuối và được mở kiểm tra trực quan: Staff tạo/cập nhật Quote; Customer xem/xác nhận Quote; Order sau khi Accept. Hai ảnh Customer hiện cùng thể hiện trạng thái Quote Sent với nút xác nhận; ảnh `f24-order-after-accept.png` thể hiện `AwaitingPayment`.
- Bổ sung `f24-customer-accepted.png`: ảnh chụp sau POST Accept thành công trong CheckoutChecks. Ảnh thể hiện Quote `Đã xác nhận`, Order `Chờ thanh toán` (`AwaitingPayment`) và history Customer xác nhận Quote. Không ghi đè năm ảnh F24 cũ.
- Năm ảnh F28 được chụp từ test host trong lần CheckoutChecks đạt 173/173; bộ test xác minh trạng thái, form bước tiếp theo, transition, tracking/dự kiến giao, history và mobile viewport. Ảnh mobile được lưu làm minh chứng; giao diện chi tiết vẫn có nội dung ngang rộng do bảng Quote/F22 hiện hữu, cần review thủ công trên thiết bị trước nghiệm thu UX cuối.

## Database và giới hạn

- Không tạo migration mới trong phần hoàn thiện F22/F23/F24/F28 này và không áp dụng migration lên database dùng chung.
- CheckoutChecks chạy migration trên SQLite tạm; không đọc/ghi database production hoặc database dùng chung.
- Kiểm thử concurrency của provider SQLite chỉ là smoke check theo giới hạn hiện có, không chứng minh tuyệt đối xử lý đồng thời trên production.
- Payment trong test là luồng mô phỏng; chưa xác minh tích hợp cổng thanh toán hoặc dữ liệu production.

## Git và an toàn dữ liệu

- Không checkout/switch, stage, commit, push, merge, reset hoặc áp dụng migration lên database dùng chung.
- File untracked bất thường ở root được giữ nguyên, không chỉnh sửa hoặc đưa vào Git staging.
- Trạng thái cuối vẫn là working tree chưa commit trên `feature/quotation-management`; cần review và merge riêng trước khi xem là đã tích hợp.
