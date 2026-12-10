# GD5-06/07 — UI/UX Review, Design Baseline V5

## Phạm vi và quyết định

Prompt 03 do Vĩnh Trí thực hiện trên `feature/GD5-06-07`. Feedback người dùng tập trung vào mật độ thông tin giỏ, cập nhật không reload, phí giao hàng tự động và confirmation dạng phiếu ngang. Cart, Checkout, Confirmation dùng màu Ichigo `#991F37`, `#7A1829`, blush `#F8E9EC`, surface sáng và Roboto hiện có. Không sửa catalog, header/footer ngoài badge hiện hữu.

Cart giữ danh sách yêu cầu đặt in thay vì gallery. Dòng sản phẩm có thông tin sản phẩm, file theo mặt in và phiên bản thực, số lượng và thành tiền. Ở bề rộng hẹp, cột tự chuyển thành bố cục hai hàng. Tên file dài được bẻ dòng; không có URL tải file vì GD5-04 chưa cung cấp endpoint quyền sở hữu. Dòng thiếu mặt Front hoặc Back hiển thị cảnh báo; `OrderService.GetCartBlockersAsync` là chốt chặn server. Empty Cart không hiển thị summary. Gợi ý giữ logic tối đa 4 sản phẩm của `CartService`, trên mobile dùng hai cột từ 360px nếu có đủ chỗ.

Cart JS dùng `POST /Cart/UpdateQuantity` và `/Cart/Remove` với antiforgery, cookie Customer và `ConcurrencyToken`. `GET /Cart/State` trả snapshot từ `CartService`: số lượng, giá và thành tiền từng dòng, subtotal, badge và token mới. Một queue tuần tự đồng bộ nhiều thao tác; bấm nhanh cùng dòng được gộp thành giá trị cuối. Phản hồi server cập nhật DOM tại chỗ; khi conflict hoặc lỗi mạng, client đọc lại trạng thái và markup server. Form POST cũ còn là fallback. Xóa dòng có file cá nhân hóa cần xác nhận bằng dialog. Không xóa file vật lý, không có Undo giả. Khi giỏ rỗng hoặc gợi ý thay đổi, client tải markup hiện hành từ `/Cart` và thay vùng tương ứng mà không tải lại document.

Checkout giữ một form, nhóm Liên hệ, Địa chỉ và Bổ sung. Validation của server giữ dữ liệu đã nhập; JS focus trường lỗi. Summary có thumbnail, quy cách, tiền hàng tham khảo, phí và tổng trước voucher. `RequestedVoucherCode` chỉ lưu đề nghị. CTA không hàm ý thanh toán. Việc gửi bị khóa tại UI khi đang xử lý, trong khi token/idempotency server vẫn là lớp bảo vệ chính.

## Shipping tự động và chính sách

`ShippingRegionResolver` chuẩn hóa dấu, chữ hoa/thường, khoảng trắng và cách viết `Q1`, `Q.1`, `Quận 1`; kiểm tra ranh giới từ để tránh nhận nhầm Quận 10. Resolver chỉ chọn mã vùng theo `Shipping:AddressRules` của môi trường. `ShippingFees` đang hoạt động vẫn là nguồn phí duy nhất. Khi có cấu hình, `POST /Checkout/EstimateShipping` dùng quyền Customer và CSRF để trả trạng thái `incomplete`, `outside`, `unknown` hoặc `resolved`. JS debounce 650ms, hủy request cũ, xóa phí/tổng ngay khi địa chỉ đổi. POST checkout resolve lại địa chỉ trên server, bỏ qua mã vùng và phí do client gửi, kiểm tra fingerprint giỏ/bảng phí, lưu snapshot trong transaction. Không suy ra phường/xã hoặc số nhà. Chỉ hỗ trợ khu vực TP.HCM được cấu hình; đây là phân vùng theo địa chỉ, không phải phép tính khoảng cách.

Nếu `Shipping:AddressRules` chưa được nhóm xác nhận, production tiếp tục hiển thị lựa chọn vùng hiện hữu. Không đưa mapping test hoặc giá test vào appsettings production. Cần nhóm duyệt bản đồ khu vực và chính sách xử lý địa chỉ ngoài phạm vi trước khi bật giao diện tự động production.

Host `CheckoutChecks --preview` dùng SQLite file riêng. Cấu hình thử ánh xạ Quận 1 → `LOCAL_TEST`, Quận 7/Bình Chánh → `SECOND_TEST`. Tại lượt test này `LOCAL_TEST` có phí **88.000đ** do kiểm tra thay đổi bảng phí trước preview, `SECOND_TEST` **30.000đ**. Đây là fixture, không phải chính sách Ichigo. Mẫu hợp lệ gồm `Nguyễn Huệ, Quận 1`, `Nguyễn Huệ, Q1`, `Nguyen Hue, Quan 1`, `Nguyễn Thị Thập, Quận 7`, `Quốc lộ 50, Bình Chánh`, với tỉnh/thành `TP. Hồ Chí Minh`. `Hà Nội` trả `outside`. Để gửi yêu cầu vẫn cần họ tên, điện thoại, email, tỉnh/thành, phường/xã và địa chỉ chi tiết theo validation hiện hành.

## Confirmation

Ticket ngang dùng mã, trạng thái và ngày thật từ Order; danh sách sản phẩm từ `OrderItemRevisions` V01 thuộc đúng Order/Customer, phí từ `ShippingFeeAmountSnapshot`. `ReferenceUnitPriceSnapshot` chưa phải snapshot giá ưu đãi đang áp dụng nên ticket không bịa tiền hàng hoặc tổng lịch sử; ghi rõ báo giá chờ kiểm duyệt. Timeline chỉ đánh dấu “Đã gửi”. Nút copy dùng clipboard khi trình duyệt cho phép, nếu bị chặn sẽ chọn mã để người dùng sao chép thủ công. Animation có reduced-motion fallback. Không thêm route theo dõi đơn giả.

## Kiểm tra và giới hạn

Release build 0 lỗi, 0 cảnh báo. CartChecks 34/34 PASS; CheckoutChecks baseline 58/58 PASS trước khi thêm hai assertion AJAX và sáu assertion resolver preview. Browser preview đã kiểm tra bấm cộng nhanh không reload, badge và tổng từ server, vùng thử A/B, đổi địa chỉ vô hiệu phí cũ, Confirmation từ Order thật. Các viewport 1920, 1440, 1366, 1024, 768, 390, 375, 320px không có horizontal overflow trong Cart/Checkout/Confirmation. Chưa kiểm thử đầy đủ zoom, mất mạng, hai tab đồng thời và thao tác drag/touch thực tế; các nhánh server concurrency vẫn được CheckoutChecks kiểm tra độc lập.

GD5-03/04/05/08/09/17 còn là phụ thuộc tích hợp. File vật lý GD5-04, đăng nhập Customer production, báo giá/voucher chính thức và thanh toán chưa được xác nhận end-to-end. `/Products` mobile có bộ lọc cao và card một cột lớn, thuộc thành viên phụ trách Products. Đề xuất filter compact/collapsible và lưới hai cột khi đủ rộng; không sửa Products trong prompt này.

Preview test chạy bằng `dotnet run --project .\tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj -c Release -p:OutputPath=bin/CheckoutPrompt03Preview/ -p:CustomAfterMicrosoftCommonTargets= --no-restore -- --preview`. Cổng được in lúc khởi chạy. Đăng nhập `/test-login/customer-a`, reset giỏ qua `/test-preview/reset/{empty|single|multiple|missing-design}`, mở `/Checkout` và gửi đơn để tạo Confirmation. Test login và reset chỉ nằm trong project kiểm thử.

## Design Baseline V12 — Prompt 03.1 (08/12/2026)

- Cart giữ lưới bốn cột; mỗi mặt in yêu cầu có biểu tượng file, nhãn mặt in trước rồi tên file có thể xuống dòng. Thiếu file có trạng thái riêng; đủ metadata có một dòng `Đủ n/n file thiết kế`. Version và review status chỉ còn trong dữ liệu, không trình bày như trạng thái đã duyệt.
- Checkout dùng selector tìm kiếm 63 tỉnh/thành lịch sử, đối chiếu danh mục trong [Công báo số 431+432 ngày 25/3/2024, Phụ lục I trang 72–73](https://congbao.chinhphu.vn/tai-ve-van-ban-so-04-vbhn-bgtvt-41472-49296?format=pdf#page=38). Mốc tham chiếu là năm 2024, trước thay đổi cơ cấu tỉnh/thành 2025. Đây là mô hình tương thích địa chỉ cũ, không phải cấu trúc hành chính hiện hành. Tên hiển thị được chuẩn hóa một giá trị mỗi địa phương; server từ chối giá trị lạ. Tìm kiếm bỏ dấu, điều hướng phím và nhãn ARIA dùng dữ liệu local.
- Ô `Địa chỉ nhận hàng` gộp số nhà, đường, quận/huyện; phường/xã có thể nằm trong chuỗi nhưng không bắt buộc để ước tính. Trường `Order.Ward` lịch sử vẫn tồn tại, đơn mới không nhập riêng lưu chuỗi rỗng để giữ hợp đồng SQLite `NOT NULL`; `AddressLine` giữ nguyên nội dung khách nhập. Không thêm migration.
- Resolver nhận diện alias địa phương theo ranh giới token, phân biệt Q1 và Q10, báo thiếu quận, địa chỉ chỉ có quận, quận không cấu hình, nhiều quận xung đột và tỉnh ngoài phạm vi. Preview cấu hình rõ 22 địa phương TP.HCM lịch sử, trong đó Quận 2/9 là alias của TP Thủ Đức. Đây chỉ là chính sách fixture: Quận 1 = 88.000đ từ `LOCAL_TEST`; các địa phương còn lại = 30.000đ từ `SECOND_TEST`, đều đọc `ShippingFees` trong SQLite thử. Không suy ra khoảng cách hoặc phí vận chuyển thực tế. Production không có AddressRules thì giữ lựa chọn vùng thủ công; mapping tự động chỉ bật khi nhóm cung cấp cấu hình/phí đã duyệt.
- Confirmation căn giữa icon, heading và câu serif Georgia thường `Cảm ơn bạn đã lựa chọn Ichigo.`; ticket ngang gọn 52:48, mã và nút copy liền kề, ảnh catalog hiện có nếu tìm được, phí snapshot, timeline trạng thái trung thực, danh sách dài mở rộng bằng `details`. CTA Products ở dưới ticket. Ở Chrome 1366×768, CTA của đơn ngắn kết thúc tại y≈568px, sau header chung và trong viewport. Câu cảm ơn không có ornament/tagline.
- Browser đo 8 viewport cho ba trang, không tràn ngang; mobile Confirmation 390×844 có CTA bắt đầu khoảng y≈808px nên cuộn ngắn là bình thường. Không đổi shared header/footer hoặc Products. GD5-03/04/05/08/09/17 vẫn cần tích hợp trước nghiệm thu toàn hệ thống.

### Prompt 04 — Bảo toàn baseline V12

Không đổi layout, typography hay luồng nghiệp vụ đã nghiệm thu. Sửa tương tác link Checkout trong Cart khi snapshot server không cho checkout, đồng thời khai báo favicon bằng logo đã có để loại request 404. Chrome headless đã kiểm tra trạng thái khóa/mở lại và các ảnh minh chứng trong [TEST_RESULTS.md](TEST_RESULTS.md). Zoom trình duyệt và cảm ứng trên thiết bị thật còn cần nghiệm thu thủ công.

### Prompt 05 — giữ Design Baseline V12

Người dùng đã nghiệm thu Cart bốn cột và Design column rút gọn, selector tỉnh tìm kiếm, địa chỉ gộp, ước tính phí trên preview, Order Ticket ngang, câu cảm ơn Georgia Regular, CTA desktop và responsive. Prompt 05 chỉ hoàn thiện kiểm thử/tài liệu; không sửa bố cục, typography hoặc tương tác đã duyệt. Bằng chứng browser đã chọn và giới hạn xác minh nằm trong [handover](GD5-06-07-HANDOVER.md).
