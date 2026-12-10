# GD5-06 — Giỏ hàng database

> **Ghi chú tích hợp 11/12/2026:** Các phần ghi trước Prompt 06.2 là lịch sử feature branch. Xem mục cập nhật cuối tài liệu và GD5-06-07-INTEGRATION-REPORT.md để biết contract hiện hành.
**Prompt 03 UI/UX:** Dòng giỏ chuyển sang lưới sản phẩm/file/số lượng/thành tiền. `GET /Cart/State` và các POST có `X-Requested-With: XMLHttpRequest` trả snapshot server để JS cập nhật từng dòng, tổng và badge không reload. Request được xếp hàng tuần tự; conflict đồng bộ lại từ server. Form POST vẫn hoạt động khi không có JS. Xem [Design Baseline V5](GD5-06-07-UIUX-REVIEW.md).

## Luồng và hợp đồng tích hợp

`POST /Cart/Add` nhận `ProductOptionId`, `Quantity` và `CustomerNote`; `UserId` lấy từ principal Customer trên server. Mỗi lần thêm tạo một `CartItem` riêng, kể cả khi cùng quy cách. Service trả về `CartItemId` để GD5-04 gắn `DesignFiles.CartItemId` sau khi dòng giỏ đã tồn tại. Form và service GD5-04 phải kiểm tra chủ sở hữu dòng giỏ và file trước khi lưu; GD5-06 không nhận tên file hoặc `StorageKey` từ trình duyệt. Không có upload giả trong ứng dụng chính.

`GET /Cart` đọc dòng giỏ và metadata file theo tài khoản hiện tại. `POST /Cart/UpdateQuantity` và `POST /Cart/Remove` nhận `CartItemId`, `ConcurrencyToken` cùng anti-forgery token. Service lọc theo `UserId`, trả NotFound cho ID không thuộc khách và Conflict khi token đã cũ. Khi xóa dòng, cascade chỉ xóa metadata file tạm; không xóa file vật lý. GD5-04 quản lý việc dọn file không còn tham chiếu.

GD5-03 có thể dùng form `asp-controller="Cart" asp-action="Add" method="post"` với ba trường trên và anti-forgery token. Dòng giỏ được tạo trước khi upload; nếu GD5-04 chọn quy trình upload trước, nhóm cần thống nhất một hợp đồng khác phù hợp ràng buộc `DesignFiles` chỉ thuộc một `CartItem` hoặc `OrderItemRevision`. GD5-03 cung cấp `Products/Details/{id}`; gợi ý tự hiện liên kết khi action MVC `Details` có mặt. Trước đó giao diện chỉ hiện thông báo, không dẫn tới route chưa tồn tại.

GD5-05 cung cấp đăng nhập và role Customer. Ứng dụng chính hiện trả 401 cho khách chưa xác thực tại `/Cart`, 403 cho principal đã xác thực không có role Customer. Host thử dưới `tests/` có xác thực fixture riêng và không được đưa vào cấu hình production. GD5-07 hiện dùng `CartItems` và `ConcurrencyToken` để tạo yêu cầu trong transaction; nút tiếp tục trên giỏ dẫn tới route checkout khi giỏ có dòng hợp lệ và đủ mặt file bắt buộc. Server còn kiểm tra quyền file, giỏ, giá và phí khi gửi. Xem [GD5-07-CHECKOUT.md](GD5-07-CHECKOUT.md).

## Giá và gợi ý

Giá lấy từ `ProductCatalog.GetOptionPricesAsync(productId, cancellationToken)` cho từng `ProductOptionId`. Giá hiện hành gồm ưu đãi quy cách còn hiệu lực; giá và tổng gửi từ client bị bỏ qua. Giỏ chỉ hiển thị số tiền tham khảo, không áp voucher hoặc tạo báo giá.

Badge dùng **tổng `Quantity`** của các dòng thuộc Customer hiện tại vì tài liệu chưa định nghĩa quy tắc khác. Khách chưa đăng nhập thấy badge rỗng. Gợi ý dựa trên slug danh mục thật: `slogan` ↔ `quat`, thêm `anh-in`; ảnh in kết hợp phụ kiện mica/huy hiệu. Truy vấn loại mọi `ProductId` đã có trong giỏ, sản phẩm/danh mục/quy cách không hoạt động, xếp theo số quan hệ bổ trợ rồi ProductId, tối đa bốn kết quả. Nếu không còn ứng viên, hiện empty state. Đây là F14, không gồm F39.

## Chạy kiểm tra và xem giao diện trên DB thử

Từ thư mục gốc repository:

```powershell
dotnet restore .\src\IchigoPrinting\IchigoPrinting.csproj
dotnet build .\src\IchigoPrinting\IchigoPrinting.csproj -c Release --no-restore
dotnet run --project .\tests\IchigoPrinting.CartChecks\IchigoPrinting.CartChecks.csproj -c Release -p:OutputPath=bin/CartChecksLocal/
```

Chương trình kiểm tra dùng SQLite **in-memory**, tự áp migration và tạo fixture hai Customer, sản phẩm, ưu đãi, file metadata. Không đọc hay sửa `ichigo.db`. Để mở UI thử, thêm `-- --preview` vào lệnh `dotnet run`; sau khi các ca kiểm tra chạy xong, mở URL `Preview Customer A` hoặc `Preview Customer B` được in ra, rồi nhấn Ctrl+C để dừng. Đường `/test-login/...` chỉ tồn tại trong project kiểm tra. Bản ứng dụng chính cần GD5-05 trước khi kiểm tra giao diện bằng đăng nhập thật.

Kết quả đã chạy và giới hạn nghiệm thu nằm trong [TEST_RESULTS.md](TEST_RESULTS.md). Không có ảnh chụp giao diện trong lượt này; ảnh phải được chụp từ host thử hoặc ứng dụng tích hợp thật khi nhóm cần minh chứng.

### Prompt 03.1 — Design Baseline V12

Cart trình bày file theo từng mặt in bắt buộc, nhãn mặt in là chính và tên file là phụ, cho phép xuống dòng trên mobile. Version và trạng thái review vẫn được lưu trong `DesignFiles` nhưng không còn hiển thị trong Cart. Dòng `Đủ n/n file thiết kế` chỉ xác nhận metadata hiện diện; không xác nhận file vật lý hoặc duyệt thiết kế. Thiếu mặt in vẫn chặn checkout phía server. AJAX số lượng/xóa và giá do server xác định giữ nguyên.

### Prompt 04 — Hồi quy AJAX

`canCheckout` trong snapshot server điều khiển link Checkout. Khi false, JS đặt `aria-disabled` và chặn click để không điều hướng; khi true, JS gỡ thuộc tính và cho điều hướng lại. Lỗi trước đó chỉ gắn `aria-disabled` nên link vẫn chạy. Chrome headless đã xác nhận cả hai chiều trạng thái. Mất mạng hoặc mất response sau khi POST thành công được đồng bộ lại bằng `/Cart/State`; xóa dòng khi update đang chờ vẫn giữ số lượng, subtotal, badge và control theo server. CartChecks 37/37 PASS trên SQLite thử; không dùng DB production. Chi tiết ở [TEST_RESULTS.md](TEST_RESULTS.md).


## Tình trạng sau tích hợp Prompt 06.2

Các đoạn mô tả GD5-04/GD5-05 chưa ghép ở trên là lịch sử của feature branch trước tích hợp. Ứng dụng MVC hiện dùng Identity thật của main. Product Details POST /Cart/Add; khách chưa đăng nhập về trang Login rồi trở lại Details để chủ động Add. Upload thật dùng POST /Cart/Upload, CartDesignService và DesignStorage; PNG/JPG/PDF, tối đa 20 MiB mỗi file và 120 MiB cho toàn bộ file Cart hiện hành. File đặt ngoài wwwroot, tải qua /DesignFiles/Download/{id} sau kiểm tra quyền. Xóa CartItem dọn file không còn tham chiếu sau khi DB ghi thành công. CartChecks hiện 52/52 PASS trên Debug với 15 kiểm tra upload/quyền bổ sung. Xem báo cáo tích hợp để biết giới hạn và evidence.


### Prompt 06.2A — Cart upload và hành trình mua hàng

Bug P0 được tái hiện trên Chrome/Identity/SQLite cô lập: submit form Upload trước đây bị `cart-ajax.js` bắt như form Remove, gửi `POST /Cart/Remove`, xóa CartItem và không tạo DesignFile. Handler hiện phân nhánh rõ Upload, Quantity và Remove. Chọn file trong Cart tự gửi multipart `POST /Cart/Upload`; trạng thái, file, token, badge và quyền Checkout được đồng bộ từ server. Nút Upload riêng chỉ còn là fallback khi tắt JavaScript. Cart một mặt chỉ có Front, hai mặt có Front/Back; lỗi upload không xóa CartItem hay file cũ.

Details nhận file Front/Back tùy option, quantity stepper và `addRequestId`; Add tạo đúng một CartItem rồi gắn file vào dòng đó. Guest về Login rồi Details, cần chọn lại file vì browser không giữ file qua đăng nhập. Catalog dùng Add AJAX và popup chọn option khi có nhiều quy cách; stepper chỉ thao tác CartItemId của dòng chưa có file/ghi chú. Nhiều dòng chưa cá nhân hóa cùng product được dẫn tới Cart để khách chọn rõ. Badge là tổng Quantity từ `GET /Cart/State` hoặc response POST. `CartAddRegistry` ngăn replay trong một tiến trình MVC trong 30 phút, chưa bảo đảm idempotency qua restart hay nhiều instance. Không đổi schema/migration. Test mới: CartChecks 56/56, CheckoutChecks 73/73, preview-once 116/116; Chrome kiểm upload, retry mất mạng, quick add, checkout và dữ liệu SQLite cô lập. Xem TEST_RESULTS.md.
