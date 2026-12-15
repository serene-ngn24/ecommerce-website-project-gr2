# Security & Testing – luồng đặt in

Phạm vi tài liệu này là luồng đặt in từ lúc khách gửi yêu cầu đến khi nhận hàng tận tay: giỏ hàng, gửi yêu cầu, kiểm duyệt thiết kế, báo giá, thanh toán VNPay Sandbox, gom đợt pre-order, chặng Hàn Quốc về TP.HCM, giao hàng hoặc nhận tại cửa hàng, thông báo và email. Bảo mật của đăng nhập, đăng ký và cơ chế phân quyền Identity thuộc phần khác nên không được sửa ở đây; tài liệu này chỉ kiểm tra cách luồng đặt in dùng các cơ chế đó.

Kiểm thử chạy ngày 15/12/2026 trên nhánh `main`, đợt 1 tại commit `6ad42d2` (VNPay Sandbox của Minh Phát), đợt 2 (GD7-03) tại commit `cbd0185` cộng các thay đổi chưa commit của lượt GD7-03, .NET 10, SQLite cục bộ, Kestrel `http://localhost:5074`, trình duyệt Chromium trong ứng dụng Claude, Gmail SMTP thật và VNPay Sandbox thật. Người thực hiện: Nguyễn Văn Trường, có Claude hỗ trợ thao tác trình duyệt và sửa mã.

## 1. Phân tích rủi ro bảo mật

| Tài sản | Mối đe dọa | Mức | Nơi xảy ra trong luồng |
| --- | --- | --- | --- |
| Đơn, địa chỉ, số điện thoại, email của khách | Khách khác đọc hoặc sửa bằng cách đổi mã trong URL (IDOR) | Cao | Chi tiết đơn, thanh toán, đổi giao hàng, hủy đơn, tải file thiết kế |
| Trạng thái thanh toán | Giả kết quả VNPay để đơn thành "Đã thanh toán" mà không trả tiền | Cao | `payments/vnpay/ipn`, `Customer/Orders/VnPayReturn` |
| Số tiền báo giá | Báo giá sai (0 ₫, âm, tràn số), áp voucher không hợp lệ | Cao | Admin/Quotes, ApplyVoucher |
| Thao tác của khách và nhân viên | Trang khác gửi form thay người dùng (CSRF) | Trung bình | Mọi form POST |
| Nội dung người dùng nhập | Chèn mã HTML/JS vào tên, địa chỉ, ghi chú, lý do (XSS) | Trung bình | Trang khách, trang nhân viên, email |
| File CSV xuất cho xưởng | Ô bắt đầu bằng `=` chạy công thức khi mở bằng Excel | Trung bình | Xuất CSV đợt pre-order |
| Bí mật cấu hình | Lộ Hash Secret VNPay, mật khẩu SMTP, token GHN trong repo | Cao | `appsettings*.json`, lịch sử Git |
| Mã nhận hàng | Người khác nhận hộ bằng mã đoán được | Trung bình | ConfirmPickup |
| Tính toàn vẹn khi thao tác đồng thời | Hai người xử lý cùng đơn hoặc cùng đợt, gửi lặp | Trung bình | AcceptQuote, AddToBatch, đợt pre-order |
| Mã giảm giá không công khai, mã nhận hàng | Dò mã bằng cách gửi liên tục (brute force) | Trung bình | VoucherPreview, ApplyVoucher, ConfirmPickup |
| Phí và thuế trên báo giá | Phí vận chuyển quốc tế âm hoặc quá lớn; tổng không khớp các thành phần | Cao | Lập báo giá, chấp nhận báo giá, gom đợt |
| Trình duyệt của khách | Script lạ chạy nếu một chỗ nào đó lọt mã HTML; form bị chuyển hướng sang trang khác | Trung bình | Mọi trang |

## 2. Biện pháp bảo mật

### 2.1. Authentication và Authorization

Luồng đặt in dựa trên Identity cookie có sẵn. Mỗi controller khai báo vai trò: `Customer` cho Area Customer, `Staff,Admin` cho Area Staff, `Admin` cho báo giá và cấu hình. Mọi truy vấn của khách lọc theo `UserId` lấy từ claim, không lấy từ form, nên đơn của người khác trả 404 thay vì 403 để không tiết lộ đơn có tồn tại. File thiết kế tải qua `DesignFilesController` có kiểm tra chủ đơn hoặc vai trò nhân viên. Endpoint IPN của VNPay là `AllowAnonymous` vì VNPay gọi từ máy chủ, nhưng mọi yêu cầu phải qua kiểm tra chữ ký HMAC-SHA512, mã merchant và số tiền trước khi ghi.

### 2.2. Validation và xử lý dữ liệu đầu vào

Dữ liệu được kiểm tra ở máy chủ, không dựa vào JavaScript. Số điện thoại phải bắt đầu bằng 0 hoặc +84 và có 10 đến 11 chữ số; lý do từ chối thiết kế bắt buộc; đơn giá báo giá phải từ 1.000 ₫ đến 100.000.000 ₫ (lượt này bổ sung, trước đó nhận 0 ₫); mã đợt pre-order chỉ gồm chữ in hoa, số và gạch nối, không trùng, hạn nhận đơn phải sau ngày mở; mã nhận hàng đúng 6 chữ số. Chuyển trạng thái chỉ đi theo bước kế tiếp hợp lệ (`OrderProgressService.NextStatus`), nên không thể nhảy từ "Đã về kho" sang "Hoàn thành". Đơn hàng và đợt dùng `ConcurrencyToken`, nên thao tác dựa trên dữ liệu cũ bị từ chối.

### 2.3. XSS, SQL Injection, CSRF, IDOR và bảo vệ secret

**XSS.** Razor mã hóa HTML mặc định; luồng đặt in không dùng `Html.Raw` với dữ liệu người dùng. Email mã hóa tên, mã đơn, ghi chú bằng `HtmlEncoder` trước khi ghép vào nội dung HTML. JavaScript dựng thẻ bằng `textContent`, không chèn chuỗi người dùng vào `innerHTML`.

**SQL Injection.** Truy vấn qua EF Core LINQ có tham số. Câu SQL viết tay duy nhất trong phạm vi (`OrderNotifications.MarkReadAsync`) dùng `ExecuteSqlInterpolatedAsync`, giá trị được truyền dưới dạng tham số.

**CSRF.** Mọi controller có form dùng `[ValidateAntiForgeryToken]` hoặc `[AutoValidateAntiforgeryToken]`. Chỉ endpoint IPN của VNPay bỏ kiểm tra vì máy chủ cổng thanh toán gọi vào; thay bằng chữ ký. Mã tích hợp MoMo không có giao diện cho khách đã được gỡ trong GD7-03 để không còn endpoint nhận kết quả thanh toán thừa.

**IDOR.** Khách: truy vấn kèm `UserId`. Nhân viên: giới hạn bằng vai trò. Đã kiểm thử ở mục 6.

**Giả mạo thanh toán.** Kết quả VNPay (IPN và trang quay về) chỉ được ghi khi chữ ký đúng, mã merchant khớp, số tiền khớp giao dịch đã lưu; ghi theo kiểu lũy đẳng nên gọi lặp không áp tiền hai lần. Tiền về sau khi đơn đã được thanh toán bằng lần khác được đánh dấu "Cần đối soát" thay vì cộng thêm.

**CSV injection.** `PreOrderBatchService.AppendCsv` thêm dấu `'` trước ô bắt đầu bằng `= + - @` và mã hóa dấu ngoặc kép.

**Secret.** Hash Secret VNPay, mật khẩu ứng dụng Gmail và token GHN chỉ nạp qua biến môi trường (`VnPay__HashSecret`, `Email__Password`, `Ghn__Token`), nhập bằng `Read-Host -AsSecureString` nên không hiện trên màn hình. `appsettings.json` chỉ có giá trị không bí mật; lịch sử Git không chứa Hash Secret.

**Giới hạn tần suất (GD7-03).** `AddRateLimiter` đếm theo tài khoản (khách vãng lai theo IP) trong cửa sổ 1 phút: kiểm tra và áp mã giảm giá 15 lần, thêm vào giỏ và gửi yêu cầu đặt in 20 lần, nhân viên nhập mã nhận hàng 10 lần. Vượt giới hạn trả 429 kèm câu tiếng Việt. Mã nhận hàng sinh bằng `RandomNumberGenerator` và so sánh bằng `FixedTimeEquals`.

**Toàn vẹn số tiền (GD7-03).** Báo giá có thêm phí vận chuyển Hàn Quốc → Việt Nam và thông quan (0 đến 50.000.000 ₫) và mức thuế GTGT lúc lập (8% đến hết 31/12/2026 theo Nghị quyết 204/2025/QH15, 10% từ 01/01/2027). Ràng buộc `CK_Quotes_Amounts` trong SQLite bắt `TotalAmount = Subtotal − DiscountAmount + ImportFeeAmount + ShippingFeeAmount`; cùng công thức được kiểm lại khi khách chấp nhận báo giá và khi gom đợt, nên một báo giá bị sửa tay trong cơ sở dữ liệu không đi tiếp được. Giá đã gồm thuế; phần thuế hiển thị được tính lại từ tổng và mức thuế đã lưu. Từ GD7-04, phần quốc tế được lưu thành cước và thuế nhập khẩu; mỗi phần cũng giới hạn 0 đến 50.000.000 ₫ và tổng hai phần là `ImportFeeAmount`.

**Tầng HTTP.** Content-Security-Policy (GD7-03): chỉ chạy script của website, chỉ tải font Google, ảnh từ website, `data:` và `blob:`; form chỉ gửi về website và cổng VNPay; cấm nhúng trang vào website khác. Website không có script viết trong trang nên chính sách không phải nới. Ngoài môi trường Development bật HSTS và trang lỗi tiếng Việt không lộ chi tiết kỹ thuật. `UseForwardedHeaders` chỉ tin proxy loopback để giữ đúng HTTPS khi chạy sau tunnel hoặc hosting; mọi phản hồi có `X-Frame-Options: SAMEORIGIN` chống clickjacking, `X-Content-Type-Options: nosniff` và `Referrer-Policy: strict-origin-when-cross-origin` để mã đơn, mã giao dịch không lọt sang trang khác qua Referer.

## 3. Kế hoạch kiểm thử

| Nhóm | Cách làm | Dữ liệu |
| --- | --- | --- |
| Chức năng xuyên suốt | Thao tác trên trình duyệt với 3 phiên tách biệt: khách (`localhost`), nhân viên (`127.0.0.1`), khách B (`[::1]`) | Tài khoản demo, khách B tạo mới, đơn tạo mới trong lượt |
| Dữ liệu biên | Gửi form với giá trị rỗng, âm, 0, chữ, quá lớn, sai định dạng | Form báo giá, từ chối thiết kế, đợt, giao hàng, mã nhận hàng |
| Thanh toán | VNPay Sandbox thật, thẻ test NCB, OTP test; hủy trên cổng; tạo lại giao dịch | Merchant `DPBPW7I6` và merchant `83QB6YMZ` đăng ký mới |
| Email | Gmail SMTP thật tới hộp thư thật của thành viên nhóm | Đơn ICH-20261215-002 |
| Bảo mật | Gửi yêu cầu trái phép bằng `fetch` từ phiên không có quyền | Đơn và file của khách A, phiên khách B, khách vãng lai |
| Responsive | Đo tràn ngang ở 375 px trên các trang đơn | Trang chi tiết, danh sách, thanh toán, giỏ, checkout |

Tiêu chí đạt: kết quả hiển thị và dữ liệu lưu trong SQLite đúng mong đợi; yêu cầu trái phép không đọc hoặc đổi được dữ liệu.

## 4. Kết quả kiểm thử chức năng và dữ liệu biên

| Mã | Ca kiểm thử | Mong đợi | Kết quả |
| --- | --- | --- | --- |
| SEC-F01 | Từ chối thiết kế để trống lý do | Bị chặn, báo lỗi | Đạt |
| SEC-F02 | Đơn giá báo giá −1 và "abc" | Bị chặn | Đạt |
| SEC-F03 | Đơn giá báo giá 0 ₫ | Bị chặn | **Không đạt lần đầu** (gửi được báo giá 0 ₫); đã sửa, giới hạn 1.000 đến 100.000.000 ₫ |
| SEC-F04 | Mã giảm giá không tồn tại / ICHIGO10 hợp lệ | Báo lỗi / giảm 30.000 ₫ (tối đa 10%) | Đạt, tổng còn 521.900 ₫ |
| SEC-F05 | Khách bấm xác nhận báo giá hai lần | Lần hai bị chặn, không trùng dữ liệu | Đạt |
| SEC-F06 | Số điện thoại "abc" khi đổi giao hàng | Bị chặn | Đạt |
| SEC-F07 | Tạo đợt: mã có dấu cách, mã trùng, hạn trước ngày mở | Ba lần đều bị chặn | Đạt |
| SEC-F08 | Thêm đơn chưa thanh toán vào đợt | Không đơn nào được thêm | Đạt |
| SEC-F09 | Thêm vào đợt bằng token cũ | Báo dữ liệu đã thay đổi | Đạt |
| SEC-F10 | Cập nhật cả đợt sang "Đã về kho" khi đơn đang "Đã xếp đợt" | 0 đơn được cập nhật | Đạt |
| SEC-F11 | Chuyển "Đã về kho" thẳng sang "Hoàn thành" | Bị chặn | Đạt |
| SEC-F12 | Mã nhận hàng sai "000000" và "12ab56" | Bị chặn | Đạt; mã đúng hoàn tất đơn |
| SEC-F13 | Xuất CSV đợt đã đóng | Đúng mã đơn, báo giá khóa, số lượng, đơn giá, file thiết kế | Đạt |
| SEC-F14 | Phí vận chuyển quốc tế −1.000 ₫ (gửi thẳng lên máy chủ, bỏ qua ô nhập) | Bị chặn, báo "phải từ 0 ₫ đến 50.000.000 ₫" | Đạt |
| SEC-F15 | Phí vận chuyển quốc tế 99.999.999.999 ₫ | Bị chặn | Đạt |
| SEC-F16 | Báo giá ICH-20261215-004: 10 huy hiệu × 35.000 ₫, mã GIAM50K, phí quốc tế 45.000 ₫, phí GHN 20.900 ₫ được hỗ trợ toàn bộ | Tổng 345.000 ₫, thuế GTGT 8% đã gồm 25.556 ₫, giống nhau ở trang lập báo giá, trang nhân viên, trang khách, trang thanh toán | Đạt; số VNPay trừ đúng 345.000 ₫ |

## 5. Kiểm thử luồng nghiệp vụ xuyên suốt

| Mã | Hành trình | Kết quả |
| --- | --- | --- |
| E2E-01 | **Giao tận nơi**, ICH-20261215-001: khách thiết kế bằng Studio, gửi yêu cầu (phí GHN 31.900 ₫, hỗ trợ 30.000 ₫), nhân viên từ chối thiết kế, khách gửi bản mới, nhân viên duyệt, báo giá, khách áp mã ICHIGO10, xác nhận, thanh toán VNPay, gom đợt PO-202701-B, chốt đợt, sản xuất, vận chuyển về Việt Nam, về kho, nhân viên đổi địa chỉ sau thanh toán (phí đã chốt giữ nguyên), đang giao, hoàn thành | Đạt; lịch sử 15 bản ghi đúng thứ tự, chuông thông báo của khách đủ từng bước |
| E2E-02 | **Nhận tại cửa hàng**, ICH-20261214-003: hủy giao dịch trên cổng VNPay (giao dịch "Thất bại", thanh toán lại ngay được), thanh toán thành công, gom đợt PO-202701-C, chặng Hàn Quốc, sẵn sàng nhận, nhập mã 6 số | Đạt |
| E2E-03 | **Nhận tại cửa hàng có email thật**, ICH-20261215-002 với merchant VNPay mới, chạy trên `localhost` không tunnel: nhân viên nhập mã nhận hàng 246479 mà khách đọc từ email để hoàn tất. Hộp thư khách nhận đủ 9 email (đặt hàng, báo giá, đã thanh toán, đã xếp đợt, sản xuất, vận chuyển về Việt Nam, về kho, sẵn sàng nhận kèm mã, hoàn thành) | Đạt; không thiếu, không trùng email |
| E2E-04 | Thanh toán ICH-DEMO-B003 trên `localhost` bằng merchant mới | Đạt; đơn "Đã thanh toán", có mã giao dịch VNPay |
| E2E-05 | Trang nhân viên: khung "Việc tiếp theo" theo từng trạng thái, bảng "Giao dịch thanh toán" (F25), tạo và mở đợt (F26) | Đạt |
| E2E-06 | **Giao tận nơi qua GHN, giao diện mới (GD7-03)**, ICH-20261215-004: thêm vào giỏ ngay trên trang sản phẩm (không chuyển trang), tải thiết kế, chọn mã GIAM50K từ danh sách mã đang có, gửi yêu cầu; nhân viên duyệt thiết kế ngay trong khung "Việc cần làm" có ảnh xem trước, lập báo giá có phí quốc tế, gửi và được đưa về đúng trang đơn; khách xác nhận qua hộp xác nhận của website, thanh toán VNPay Sandbox (mã VNPay 15769769); gom đợt PO-202612, đóng đợt, sản xuất, vận chuyển về Việt Nam, về kho; tạo vận đơn trên môi trường thử của GHN, nhận mã LYPAP8; trang khách hiện mã vận đơn và nút theo dõi | Đạt; email biên nhận và email vận đơn chờ kiểm tra hộp thư |
| E2E-07 | **Giao tận nơi, phí nhập khẩu theo hàng**, ICH-20261215-007: 4 Acrylic Keychain, mã GIAM50K, giao Phường Bến Thành. Gợi ý cước 8.000 ₫; thuế 0 ₫ khi có C/O mẫu VK, 34.000 ₫ khi không có (tổng 333.000 ₫ so với 367.000 ₫). Báo giá V1: 300.000 - 50.000 + 8.000 = 258.000 ₫, đã gồm VAT 8% (19.111 ₫). Thanh toán VNPay Sandbox mã 00, giao dịch 15770738, đơn sang "Đã thanh toán". Gom đợt PO-KT-1215, qua các chặng Hàn Quốc và về kho; tạo vận đơn GHN lỗi do cấu hình kho của môi trường đang chạy (cùng mã chạy được ở đơn 004 và 005) nên bước giao ghi nhận thủ công, rồi "Hoàn thành". Hộp thư khách nhận đủ 9 email (đã nhận yêu cầu, báo giá, thanh toán kèm biên nhận, xếp đợt, sản xuất, vận chuyển về Việt Nam, về kho, đang giao, hoàn thành) | Đạt |

## 6. Kiểm thử bảo mật và responsive

| Mã | Ca kiểm thử | Kết quả |
| --- | --- | --- |
| SEC-S01 | Khách vãng lai mở chi tiết đơn | Chuyển tới trang đăng nhập. Đạt |
| SEC-S02 | Khách mở `/Staff/Orders` | Trang "Không có quyền truy cập". Đạt |
| SEC-S03 | Khách B mở chi tiết, trang thanh toán đơn của khách A, tải file thiết kế của A | 404 cả ba. Đạt |
| SEC-S04 | Khách B gửi AcceptQuote, Cancel, ApplyVoucher, StartVnPay, UpdateShipping vào đơn của A (có token hợp lệ của B) | 404 cả năm, đơn của A không đổi. Đạt |
| SEC-S05 | Gửi AcceptQuote và Cancel không có token chống CSRF | 400. Đạt |
| SEC-S06 | Giả IPN VNPay với chữ ký sai | `RspCode 97`, không ghi. Đạt |
| SEC-S07 | Giả trang quay về VNPay với chữ ký sai | 400. Đạt |
| SEC-S08 | Tên người nhận `<img src=x onerror=alert(1)>`, địa chỉ có `<script>` | Hiển thị dạng chữ trên trang khách, trang nhân viên, trang lập báo giá. Đạt |
| SEC-S09 | Bí mật trong repo và lịch sử Git | Không có Hash Secret, mật khẩu SMTP, token GHN. Đạt |
| SEC-S10 | Khách mở và gửi form trang lập báo giá `/Admin/Quotes/Edit/16` | Trang "Không có quyền truy cập", lệnh gửi bị chuyển hướng, báo giá không đổi. Đạt |
| SEC-S11 | Khách B gửi ApplyVoucher, RemoveVoucher, AcceptQuote vào báo giá #15 của khách A, mở chi tiết đơn 16 và trang thanh toán | 404 cả năm. Đạt |
| SEC-S12 | Gửi 17 lần kiểm tra mã giảm giá trong 1 phút | Từ lần thứ 15 trả 429 "Bạn thao tác quá nhanh". Đạt |
| SEC-S13 | Header Content-Security-Policy trên trang đơn; chuyển sang VNPay sau khi bấm thanh toán; ảnh xem trước thiết kế trên trang nhân viên | Có header; cổng VNPay mở bình thường; ảnh hiện. Đạt |
| SEC-S14 | Link theo dõi GHN trong trang khách và email | Mở `tracking.ghn.dev` với mã đã điền sẵn; GHN hỏi thêm 4 số cuối điện thoại nên đã thêm câu hướng dẫn. Đạt |
| SEC-S15 | Nhập sai mã nhận hàng 11 lần trong 0,1 giây trên đơn ICH-DEMO-B003 (nhận tại cửa hàng, "Sẵn sàng nhận") | Lần 1 đến 10 trả 302 và báo "Mã nhận hàng không đúng"; lần 11 trả 429; đơn vẫn ở "Sẵn sàng nhận tại cửa hàng". Đạt |
| RES-01 | Trang chi tiết đơn ở 375 px | **Không đạt lần đầu**: rộng 488 px do tên file thiết kế dài; đã sửa CSS, chưa đo lại |
| RES-02 | Danh sách đơn ở 375 px | Sau khi sửa CSS, thử cuộn ngang `scrollTo(200,0)` vẫn `scrollX=0`; chênh 4 px giữa `scrollWidth` và khung nhìn là do chế độ giả lập. Đạt |
| RES-03 | Thanh toán, thông báo, giỏ, checkout ở 375 px | Không tràn. Đạt |
| RES-06 | Checkout ở 375x812 và 800x600: nút gửi yêu cầu có bị nút chat che không | Nút gửi bấm được khi đưa vào giữa khung nhìn; khi nút sát đáy khung 375 px có chồng lấn 5.333 px² nhưng trang còn cuộn thêm khoảng 280 px nên vẫn thoát được. Đạt |
| RES-07 | Chi tiết đơn nhân viên `/Staff/Orders/Details/23` ở 375 px | Không cuộn ngang cấp trang; bảng rộng 563 px nằm trong khung `.admin-table-wrap` có `overflow-x:auto`. Đạt |
| MAIL-01 | Mất mạng khi hệ thống gửi email "Đơn ICH-20261214-002: Đang giao hàng" | Log `MailWorker`: lần 1 và 2 lỗi "No such host is known" rồi thử lại, lần 3 lỗi thì ghi tệp `.eml` vào `App_Data/MailOutbox` lúc 18:07:16 (nhận: `customer@demo.ichigo.test`). Đạt |
| DASH-01 | Dashboard sau khi thanh toán thành công đơn ICH-20261215-008 (154.000 ₫, Acrylic Keychain x2) | Doanh thu từ 2.713.300 ₫ (10 đơn) lên 2.867.300 ₫ (11 đơn); tổng đơn vẫn 25; "Đã thanh toán" hiện 2 đơn; Acrylic Keychain đã bán 7. Đạt |
| DASH-02 | Dashboard sau khi hủy giữa chừng trên cổng VNPay (mã 24, TransactionStatus 02) | Doanh thu giữ nguyên 2.713.300 ₫ từ 10 đơn; đơn vẫn "Chờ thanh toán"; giao dịch "Đang chờ xác minh" vì tra cứu VNPay trả mã 99. Đạt |

## 7. Lỗi phát hiện và cách khắc phục

| Mã | Lỗi | Bằng chứng | Khắc phục | Kiểm lại |
| --- | --- | --- | --- | --- |
| L01 | Báo giá chấp nhận đơn giá 0 ₫ | Báo giá v1 0 ₫ đã gửi tới khách | Giới hạn 1.000 đến 100.000.000 ₫ ở model, service và ô nhập | Chưa chạy lại |
| L02 | Đơn đứng ở "Chờ thanh toán" sau khi VNPay báo thành công, vì IPN khai báo địa chỉ máy khác | Lịch sử giao dịch "Đang chờ xác minh" | Trang quay về kiểm tra chữ ký, merchant, số tiền rồi ghi nhận | Đạt (E2E-01) |
| L03 | VNPay chỉ chạy khi có tunnel HTTPS công khai | Mã cũ bắt buộc `PublicBaseUrl` HTTPS | Không có thì dùng địa chỉ đang mở (`localhost`) | Đạt (E2E-03, E2E-04) |
| L04 | Phản hồi IPN sai tên trường `rspCode` | JSON camelCase | Trả đúng `RspCode`, `Message` | Đạt (SEC-S06) |
| L05 | Không hủy được đơn khi có giao dịch VNPay đã hết hạn | `CancelAsync` chặn mọi giao dịch Pending | Giao dịch quá hạn chuyển "Hết hạn" trước khi kiểm tra | Chưa chạy lại |
| L06 | Trang quay về VNPay không nói rõ thành công hay chưa | Thông báo chung về IPN | Thông báo theo trạng thái giao dịch đã lưu | Đạt |
| L07 | Không có email khi đã thanh toán và khi gom đợt | Thiếu lời gọi gửi mail | Gửi đúng một email mỗi sự kiện | Đạt (E2E-03) |
| L08 | Nhân viên không tra cứu được giao dịch theo đơn (F25) | Không có màn hình | Bảng "Giao dịch thanh toán" trên trang đơn | Đạt |
| L09 | Không tạo, mở được đợt pre-order (F26) | Chỉ có dữ liệu demo | Form tạo đợt, nút mở đợt nháp | Đạt (SEC-F07) |
| L10 | Khách không thấy thông báo khi nhân viên đổi giao hàng | Chuông chỉ báo khi đổi trạng thái | Thêm loại thông báo này | Đạt |
| L11 | Số tiền lẫn định dạng 55,000 ₫ và 1.900 ₫ | Trang khách | Định dạng vi-VN | Đạt |
| L12 | Trang thanh toán hiện hướng dẫn kỹ thuật cho khách khi tắt VNPay | "nhập TmnCode, HashSecret…" | Thông báo dành cho khách | Đạt |
| L13 | Hộp thư chat nhân viên mất thanh menu | Dùng giao diện trang khách | Dùng khung quản trị | Chưa chạy lại |
| L14 | Khung việc tiếp theo hiện "Tạo vận đơn" khi chưa kết nối GHN | Không có nút tạo | Hướng dẫn ghi nhận bàn giao bằng tay | Chưa chạy lại |
| L15 | Ghi chú lịch sử lặp mã vận đơn ở bước Hoàn thành | Lịch sử E2E-01 | Chỉ ghi khi mã hoặc ngày thay đổi | Chưa chạy lại |
| L16 | Báo giá phiên bản mới không có trong chuông | Lịch sử E2E-01 | Thêm loại thông báo báo giá mới | Chưa chạy lại |
| L17 | Thiếu header chống clickjacking, chưa xử lý HTTPS sau proxy | Rà soát `Program.cs` | Mục 2.3 | Chưa đo header |
| L18 | Email không gửi được và không ai biết | Log `SmtpException` khi đăng nhập Gmail | Bật xác minh 2 bước, tạo mật khẩu ứng dụng | Đạt (E2E-03); cảnh báo cho admin vẫn mở |
| L19 | Nút "Approve", "Reject" tiếng Anh; email ghi "Ghi chú của nhân viên" cho ghi chú hệ thống | Trang nhân viên, email | Việt hóa, phân biệt ghi chú hệ thống | Chưa chạy lại |

| L20 | Báo giá chỉ có tiền hàng, giảm giá, phí giao trong nước; không có phí nhập khẩu và thuế GTGT | Ảnh chụp trang báo giá của khách | Thêm phí vận chuyển quốc tế và thông quan, mức thuế GTGT lưu theo báo giá; migration `AddQuoteImportFeeAndVat`; đồng bộ ở lập báo giá, voucher, chấp nhận, gom đợt, email, trang thanh toán | Đạt (SEC-F14 đến F16) |
| L21 | Thêm vào giỏ tự chuyển sang trang giỏ | Thao tác trên trang sản phẩm | Thêm vào giỏ ngay trên trang, thông báo có nút "Xem giỏ hàng" | Đạt (E2E-06) |
| L22 | Hộp `confirm()` của trình duyệt trên trang khách và nhân viên | Ảnh chụp "localhost:5074 says" | Hộp xác nhận của website, có tiêu đề và câu nói rõ hậu quả | Đạt (gửi báo giá, xác nhận báo giá, cập nhật đợt, tạo vận đơn) |
| L23 | Nhân viên duyệt thiết kế xong bị đưa về đầu trang, phải cuộn tìm việc tiếp theo; lập báo giá xong sang danh sách ở khu vực khác | Phản hồi người dùng | Khung "Việc cần làm bây giờ" chứa thao tác của bước hiện tại; lập báo giá xong quay lại đúng đơn | Đạt (E2E-06) |
| L24 | Khi đơn vừa bị người khác cập nhật, khách thấy trang trắng chỉ có một dòng chữ (409) | Rà soát controller | Quay lại trang đơn kèm thông báo | Chưa chạy lại |
| L25 | Không giới hạn số lần thử mã giảm giá, mã nhận hàng | Rà soát `Program.cs` | Giới hạn tần suất | Đạt (SEC-S12) |
| L26 | Thiếu CSP, HSTS và trang lỗi cho môi trường hosting | Rà soát `Program.cs` | Mục 2.3 | CSP đạt (SEC-S13); HSTS và trang lỗi chỉ bật ngoài Development, chưa kiểm trên hosting |
| L27 | Trang lập báo giá hiện ô lỗi rỗng màu hồng, cột sản phẩm bị ép hẹp | Ảnh chụp ở bề rộng khung quản trị | Sửa CSS | Đạt |
| L28 | Không sửa hay hủy được đợt pre-order; hai đợt kiểm thử GD512-DEMO vẫn mở và hiện cho nhân viên chọn | Trang đơn nhân viên | Thêm sửa tên, mô tả, hạn nhận đơn và hủy đợt rỗng | Đạt (đã hủy GD512-DEMO-01/02) |
| L29 | Hộp xác nhận báo giá nói khách vẫn đổi được địa chỉ, trong khi quy tắc chỉ cho đổi trước khi xác nhận | Ảnh chụp hộp xác nhận | Sửa câu | Chưa chạy lại |
| L30 | Thông báo kiểm tra ô nhập của trình duyệt bằng tiếng Anh ("Please check this box…") | Ảnh chụp trang đợt | Việt hóa toàn site; bỏ ô đánh dấu khi đóng đợt, thay bằng hộp xác nhận | Đạt ("Vui lòng nhập thông tin này.") |
| L31 | Trang theo dõi GHN đòi 4 số cuối điện thoại, khách không biết | SEC-S14 | Thêm hướng dẫn trong email và trang đơn | Chưa chạy lại |
| L32 | Đơn giao tận nơi đã về kho có tiêu đề "Tạo vận đơn hoặc báo khách đến nhận" và hiện cùng lúc form cập nhật thủ công | E2E-06 | Tiêu đề theo cách nhận; form thủ công thu gọn khi đã kết nối GHN | Đạt |
| L33 | Email "đang vận chuyển về Việt Nam" ghi chi phí "đã nằm trong giá sản phẩm" | Rà soát nội dung email | Sửa câu theo báo giá mới | Chưa chạy lại |
| L34 | Ô mã đợt không được trình duyệt kiểm tra định dạng: mẫu `[A-Za-z0-9-]` không hợp lệ với cách Chrome đọc thuộc tính `pattern` nên bị bỏ qua | Nhập "ab c" vẫn qua bước kiểm tra trên trình duyệt (máy chủ vẫn chặn) | Viết lại mẫu, thêm câu hướng dẫn tiếng Việt | Đạt (kiểm mẫu mới bằng trình duyệt) |
| L35 | Gửi email lỗi mạng thì mất thư, không còn dấu vết | MAIL-01 | Thử lại tối đa 3 lần, vẫn lỗi thì ghi tệp `.eml` vào `App_Data/MailOutbox` kèm log | Đạt (MAIL-01) |
| L36 | Báo giá chưa tách cước vận chuyển quốc tế và thuế nhập khẩu theo hàng | E2E-07 | Cước theo khối lượng từng sản phẩm (90.000 ₫/kg, làm tròn lên 1.000 ₫); thuế theo mã HS, 0% khi có C/O mẫu VK, ngược lại thuế MFN; khách xem được từng dòng | Đạt (E2E-07, 6 ca tự động) |

Bộ test tự động chạy lại trên mã GD7-03 (15/12/2026): `CheckoutChecks` 183/183 đạt sau khi cập nhật 3 ca so chữ theo giao diện mới, gồm ca "EF model matches migration snapshot" xác nhận migration thuế khớp mô hình; `CartChecks` 56/56 đạt. `tests/gd5-18` chưa chạy lại.

Chạy lại ngày 15/12/2026 (người thực hiện: Nguyễn Văn Trường): `CheckoutChecks` 189/189 đạt (thêm 6 ca phí vận chuyển và thuế nhập khẩu), `CartChecks` 56/56 đạt, `tests/gd5-18` 8/8 đạt. `gd5-18` ban đầu lỗi do script kiểm thử lỗi thời so với cột giao hàng mới và nhãn trạng thái "Đang vận chuyển về Việt Nam", không phải lỗi website; đã cập nhật script.

## 8. Kết quả rà soát độc lập và vấn đề còn tồn tại

Kết quả rà soát độc lập nằm ở `docs/REVIEW-GD7-02.md`: lần 1 và mục "Rà soát lần 2 (GD7-03)" trong cùng tệp (lần 2, trả lời 7 câu hỏi rà soát và checklist của giảng viên, phân biệt lỗi đã xác nhận với nguy cơ cần kiểm tra thêm). Vấn đề còn tồn tại:

1. **API tra cứu VNPay (querydr) luôn trả mã 99** với cả hai merchant, kể cả yêu cầu sai cố ý; chưa xác định được do sandbox hay do quyền merchant. Luồng thanh toán không phụ thuộc API này; lý do thất bại hiện ở cột ghi chú cho nhân viên.
2. Đã tạo vận đơn trên môi trường thử của GHN (LYPAP8, E2E-06); chưa tạo trên tài khoản GHN thật vì cần hợp đồng và kho lấy hàng thật. Chưa giả lập được trạng thái "giao không thành công" để kiểm email báo sự cố.
3. Giao dịch bỏ dở chặn thanh toán lại tối đa 15 phút (bằng thời hạn liên kết VNPay) khi chưa tra cứu được VNPay.
4. Lỗi gửi email được thử lại 3 lần, nếu vẫn lỗi thì ghi thành tệp `.eml` trong `App_Data/MailOutbox` (MAIL-01) và ghi log; chưa có cảnh báo riêng cho admin.
5. Các ca đánh dấu "Chưa chạy lại" ở mục 7 và `tests/gd5-18` cần chạy trên commit nghiệm thu. `tests/gd5-18` đã chạy lại ngày 15/12/2026: 8/8 đạt.
7. Mức thuế 8% giả định sản phẩm in không thuộc danh mục loại trừ của Nghị định 174/2025/NĐ-CP và Ichigo kê khai theo phương pháp khấu trừ; email thanh toán là biên nhận, không thay hóa đơn GTGT điện tử.
6. Ngoài phạm vi: đăng nhập, đăng ký, khóa tài khoản và phân quyền Identity.
