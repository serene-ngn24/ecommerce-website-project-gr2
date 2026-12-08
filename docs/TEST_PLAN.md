# Kế hoạch kiểm thử MVC

## Blog và ảnh đính kèm trong chat

| Phần | Thao tác | Kết quả mong đợi |
| --- | --- | --- |
| Nhập Blog | Nhập ZIP hai lần khi đã có bài chỉnh sửa cùng slug. | Đủ năm bài, bài đã chỉnh giữ nguyên. |
| Xem trước Blog | Mở `/Blog/preview` và đủ năm bài trên desktop và mobile. Bấm mục lục và liên kết bài liên quan. | Mỗi bài có một H1, SEO title và description riêng, ảnh bìa và hai ảnh thân bài có nguồn. Mục lục tới đúng đề mục, bảng cuộn trong khung và liên kết nguồn được giữ. |
| Bài nháp | Mở bài ở `/Blog/{slug}` và mở slug lạ. Thử lại chế độ xem trước trên host Production. | Bài nháp và slug lạ trả 404. Host Production không mở đường dẫn xem trước. |
| Gửi và đọc ảnh | Khách gửi JPEG, Staff trả PNG. Tải lại trang và mở một ảnh ở phiên khác. | Hai bên thấy ảnh khi có tin mới và vẫn thấy sau khi tải lại. Phiên khách khác không đọc được ảnh. |
| Kiểm tra file và gửi lại | Gửi file giả JPG, file lớn hơn 5 MB và hai lần gửi cùng mã tin. | File không hợp lệ bị từ chối. Hai lần gửi cùng mã chỉ lưu một tin và một ảnh. |

## Chat live với nhân viên

**Môi trường.** MVC .NET 10 Release, SQLite thử riêng trên cổng 5105. Host thử với cookie ASP.NET Core Identity trên cổng 5106 dùng cùng controller, service, view và hub. Mở từng vai trong profile khác nhau. Khách vào `http://localhost:5106/Products`. Staff vào `http://localhost:5106/Staff/ChatInbox` và đăng nhập bằng tài khoản demo. Dữ liệu đặt in và tài khoản là dữ liệu thử.

| Ca | Vai trò và thao tác trên trình duyệt | Kết quả mong đợi |
| --- | --- | --- |
| CHAT-01 | Khách vãng lai vào `/Products`, bấm Hỏi về sản phẩm ở Fabric Slogan, gửi câu hỏi. | Tin lưu trong SQLite trước khi báo gửi thành công. Hộp thư thấy hội thoại, một tin chưa đọc và ngữ cảnh Fabric Slogan. |
| CHAT-02 | Customer đăng nhập, gửi một câu hỏi, tải lại rồi mở khung chat. | Hiện đúng lịch sử của tài khoản. |
| CHAT-03 | Staff đã mở hộp thư nhận hội thoại rồi trả lời. Khách giữ nguyên trang. | Cả hai phía nhận thay đổi qua SignalR và thấy tin từ SQLite, không cần tải lại. |
| CHAT-04 | Dùng hai profile khách vãng lai và gửi vào hai hội thoại. | Hai ID hội thoại khác nhau. Khách nào chỉ thấy nội dung của mình. |
| CHAT-05 | Customer truy cập trực tiếp `/Staff/ChatInbox`. | HTTP 403 và không nhận được dữ liệu hộp thư. |
| CHAT-06 | Hai Staff cùng bấm Nhận xử lý trên hội thoại chưa được nhận. | Một HTTP 200, một HTTP 409. Chỉ một Staff có quyền gửi phản hồi và cả hai biết kết quả. |
| CHAT-07 | Khách tải lại trang rồi mở chat. | Câu hỏi và phản hồi cũ vẫn hiện. |
| CHAT-08 | Giả lập mất mạng ở phía khách. Staff gửi thêm tin. Khôi phục mạng ở phía khách. | Tin bị lỡ được tải bù theo thứ tự từ SQLite. |
| CHAT-09 | Gửi đồng thời hai POST có cùng mã tin do client sinh trong một phiên hợp lệ. | SQLite chỉ lưu một dòng. Hai phản hồi dùng cùng ID tin. |
| CHAT-10 | Staff đánh dấu đã giải quyết. Khách gửi thêm sau đó. | Hội thoại trở lại hàng chờ, xuất hiện tin mới và có thể nhận lại. |
| CHAT-11 | Cùng trình duyệt chuyển từ khách vãng lai sang tài khoản, đổi Customer rồi đăng xuất. | Mỗi danh tính chỉ thấy lịch sử thuộc mình. Phiên khách cũ hết khả năng truy cập bằng cookie hiện tại. |
| CHAT-12 | Mở chat ở chiều rộng 390 px. Focus ô nhập và thu khung nhìn theo bàn phím mô phỏng. | Ô nhập, nút Gửi và nút Đóng nằm trong vùng nhìn thấy và thao tác được. |
| CHAT-13 | Khởi động lại host với cùng SQLite và khóa Data Protection. Dùng lại phiên khách cũ. | Lịch sử vẫn đọc được sau khi tiến trình đổi. |

Kiểm tra bảo vệ ở mức HTTP cho cookie khách, token anti-forgery, giới hạn 1.000 ký tự và 12 tin mỗi phút. Lượt nghiệm thu trên ứng dụng chính dùng tài khoản GD5-05 và trang chi tiết MVC khi GD5-03 tích hợp.

Các ca chat và các ca theo mã công việc dưới đây bổ sung cho kế hoạch chung GD6-01. Chạy trên MVC với cơ sở dữ liệu kiểm thử. Ghi người chạy, phiên bản, kết quả thực tế và minh chứng vào `TEST_RESULTS.md` sau khi chạy từng ca.

## GD5-16 — Đánh giá sản phẩm

Chuẩn bị hai tài khoản Customer A và B. Dùng các dòng đơn riêng biệt của A và B trong đơn `Completed` và một dòng của A trong đơn `Shipping`. Các dòng dùng cho ca gửi mới đều chưa có đánh giá. Đăng nhập bằng Customer A và gửi yêu cầu qua MVC với phiên hợp lệ. Các ca cần thử điều kiện bị chặn trên giao diện phải gửi được yêu cầu đến máy chủ.

| Mã ca | Điều kiện và thao tác | Kết quả mong đợi |
| --- | --- | --- |
| GD5-16-TC01 | A gửi điểm lần lượt 1, 3 và 5 cho ba dòng khác nhau thuộc đơn `Completed` của mình. | Mỗi yêu cầu hợp lệ lưu đúng một bản ghi cho dòng tương ứng. Đánh giá hiển thị ở đúng sản phẩm trên trang chi tiết. |
| GD5-16-TC02 | A gửi điểm 4 cho một dòng trong đơn `Completed` của B. | Máy chủ từ chối. Dòng đơn của B vẫn chưa có đánh giá. |
| GD5-16-TC03 | A gửi điểm 4 cho dòng đơn của mình đang ở trạng thái `Shipping`. | Máy chủ từ chối. CSDL không có bản ghi đánh giá cho dòng này. |
| GD5-16-TC04 | A gửi điểm 0 và 6 cho các dòng đủ điều kiện, chưa có đánh giá. | Máy chủ từ chối cả hai giá trị. CSDL không có bản ghi mới. |
| GD5-16-TC05 | A gửi đánh giá hợp lệ, rồi gửi lại cho cùng dòng đơn với điểm khác. Thử thêm hai yêu cầu gần đồng thời trên một dòng đủ điều kiện khác. | CSDL chỉ có một đánh giá cho mỗi dòng. Gửi lại không sửa điểm đã lưu. Hai yêu cầu đồng thời không tạo hai bản ghi. |

## GD5-01 — Giá tham khảo

Dùng dữ liệu thử với sản phẩm đang hiển thị và các quy cách có giá biết trước. Xác nhận trên trang chủ và danh sách sản phẩm. Ca chọn quy cách chạy trên trang chi tiết GD5-03 khi tích hợp.

| Mã ca | Điều kiện và thao tác | Kết quả mong đợi |
| --- | --- | --- |
| GD5-01-TC01 | Hai quy cách đang hoạt động cùng giá 120.000 ₫. | Thẻ hiển thị **Giá tham khảo** 120.000 ₫ dưới dạng một giá. |
| GD5-01-TC02 | Hai quy cách đang hoạt động có giá 85.000 ₫ và 150.000 ₫. Một quy cách đã tắt có giá 45.000 ₫. | Thẻ hiển thị **Giá tham khảo** 85.000 ₫ đến 150.000 ₫. Quy cách đã tắt không ảnh hưởng khoảng giá. |
| GD5-01-TC03 | Chọn lần lượt hai quy cách đang hoạt động ở trang chi tiết. | Giá thay đổi đúng theo quy cách đã chọn. |
| GD5-01-TC04 | Sản phẩm có quy cách đang hoạt động và có voucher đủ điều kiện trên báo giá, nhưng không có chương trình giảm giá trực tiếp. | Thẻ chỉ hiển thị giá tham khảo. Voucher ảnh hưởng số tiền ở báo giá. Khi thanh toán, số tiền khớp báo giá đã xác nhận. |

## GD5-17 — Ưu đãi trực tiếp theo quy cách

Sao lưu DB V2.2 đã có dữ liệu, gồm báo giá đã xác nhận có voucher và giao dịch mô phỏng. Áp dụng migration lên bản sao và nạp các chương trình thử. Đối chiếu trang chủ, `/Products` và dữ liệu giá theo quy cách bàn giao cho GD5-03.

| Mã ca | Điều kiện và thao tác | Kết quả mong đợi |
| --- | --- | --- |
| GD5-17-TC01 | Chạy migration trên bản sao DB đã có dữ liệu. Thử ghi ưu đãi trùng thời gian, hai lịch liền kề, giá âm, giá bằng hoặc cao hơn giá gốc, và hạ giá gốc dưới chương trình đang chạy hoặc sắp chạy. | Dữ liệu cũ được giữ. Chặn bản ghi sai và chấp nhận hai lịch liền kề. |
| GD5-17-TC02 | Xem quy cách đang ưu đãi, chưa bắt đầu và đã hết hạn. Kiểm tra hai thời điểm chuyển tiếp ở cùng quy cách. | Giá ưu đãi xuất hiện từ mốc bắt đầu. Đến mốc kết thúc dùng giá gốc hoặc chương trình liền kề nếu đang hiệu lực. |
| GD5-17-TC03 | Xem sản phẩm chỉ giảm một quy cách, sản phẩm giảm cùng tỷ lệ và sản phẩm giảm khác tỷ lệ. Đọc giá từng quy cách đang hoạt động qua MVC. | Thẻ hiện khoảng giá hiện hành. Giá gốc gạch ngang và % chỉ xuất hiện khi tất cả quy cách cùng giảm một tỷ lệ. Giá theo quy cách phản ánh đúng chương trình của quy cách đó. |
| GD5-17-TC04 | Lọc đúng giá ưu đãi và kết hợp kích thước, chất liệu, số mặt, danh mục. Thử tiêu chí khớp trên hai quy cách khác nhau. Kiểm tra thứ tự tăng, giảm và lọc lại sau khi hết ưu đãi. | Lọc theo giá hiện hành của đúng quy cách. Thứ tự theo đầu thấp của khoảng giá trên thẻ. Kết quả thay đổi theo chương trình đang hiệu lực. |
| GD5-17-TC05 | Đọc catalog trước và sau khi ưu đãi hết hạn, đối chiếu dữ liệu voucher, tổng báo giá đã chấp nhận và giao dịch mô phỏng đã lưu. | Chỉ giá catalog thay đổi. Dữ liệu giao dịch giữ nguyên. |

## GD5-02 — Tìm kiếm, lọc và sắp xếp qua EF Core

Dùng SQLite thử riêng với tám sản phẩm seed. Gửi bộ lọc qua form GET trên `/Products`. Ca thao tác dữ liệu dùng bản thử và khôi phục dữ liệu sau kiểm tra. Tham khảo [các ca P3 và MR](kiem-thu-html/README.md) khi đối chiếu hành vi từ bản HTML.

| Mã ca | Điều kiện và thao tác | Kết quả mong đợi |
| --- | --- | --- |
| GD5-02-TC01 | Mở danh sách. Tìm ` ACRYLIC ` trong Phụ kiện mica và lần lượt chọn giá tăng, giảm. Lọc Ảnh in giá tăng và dùng liên kết **Đặt lại**. | Mặc định và sau đặt lại có 8 sản phẩm. Giá tăng xếp Keychain trước Standee, giá giảm xếp ngược lại. Ảnh in xếp Postcard trước Photocard. Trang chủ còn 4 sản phẩm nổi bật. |
| GD5-02-TC02 | Lọc 50.000–100.000 ₫ giá tăng. Thử hai biên cùng 75.000 ₫ và khoảng 0–45.000 ₫. | Có Postcard, Photocard, Keychain và Uchiwa theo thứ tự. Hai biên 75.000 ₫ chỉ có Keychain. Khoảng 0–45.000 ₫ chỉ có Custom Badge. |
| GD5-02-TC03 | Tìm Fabric, chọn Slogan, Microfiber, 30 × 70 cm, 2 mặt, 150.000–180.000 ₫. Sau đó thử 20 × 60 cm, 1 mặt, từ 150.000 ₫. Lọc Slogan từ 150.000 ₫ và sắp xếp giảm. | Lần đầu chỉ có Fabric Slogan, thẻ giữ khoảng 120.000–180.000 ₫. Lần hai rỗng vì các điều kiện phải khớp cùng quy cách. Custom Printed Slogan đứng trước Fabric Slogan theo đầu thấp của khoảng giá đang hiển thị. |
| GD5-02-TC04 | Gửi giá từ lớn hơn giá đến, giá âm, thập phân, dạng mũ, chữ, giá vượt giới hạn bộ lọc cũ và số mặt in bằng 3. | MVC báo lỗi và không hiển thị thẻ. Khi hai biên giá ngược thứ tự, cả hai ô giá được đánh dấu lỗi. |
| GD5-02-TC05 | Tìm `xyz` trong danh mục Quạt. | Hiển thị 0 / 8 và thông báo không có sản phẩm phù hợp. |
| GD5-02-TC06 | Đổi tạm tên một sản phẩm thành `ẢNH MẪU [DEMO]`; tìm chữ thường có dấu, chữ không dấu và chuỗi ngoặc khác. | Khớp tên có dấu bất kể hoa thường. Dấu ngoặc là ký tự thường. Hai từ khóa còn lại không khớp. |
| GD5-02-TC07 | Tắt quy cách 30 × 70 cm của Fabric Slogan trong DB thử và tải lại. | Kích thước đã tắt biến mất khỏi bộ lọc, không có kết quả khi tìm đúng quy cách đó, và khoảng giá của Fabric còn 120.000–150.000 ₫. |

## GD5-10 — Quản trị sản phẩm và danh mục

Dùng DB và thư mục ảnh thử riêng, dữ liệu seed và tài khoản Admin/Customer. Chạy POST với cookie và anti-forgery thực của MVC. Trước khi nghiệm thu chung, lặp lại các ca quyền và cập nhật với đăng nhập GD5-05 trên bản tích hợp.

| Mã ca | Điều kiện và thao tác | Kết quả mong đợi |
| --- | --- | --- |
| GD5-10-TC01 | Mở khu vực quản trị khi ứng dụng chưa có scheme đăng nhập. Trong host có Identity, thử truy cập bằng khách, Customer và Admin. Gửi một POST của Admin thiếu anti-forgery token. | Khu vực quản trị chưa được mở khi thiếu scheme. Khách và Customer bị chặn. Admin đọc được danh sách. POST thiếu token bị từ chối. |
| GD5-10-TC02 | Thêm và sửa danh mục. Tạo sản phẩm thuộc danh mục với ảnh JPG hợp lệ, rồi sửa tên và thay ảnh PNG. Thử tải nội dung HTML đặt tên `.jpg`. | Sản phẩm, danh mục và ảnh hợp lệ được lưu. Ảnh xem được từ phía khách. File giả ảnh bị từ chối. |
| GD5-10-TC03 | Tạo quy cách, sửa giá, thử tổ hợp bị trùng và giá âm. Dùng mã quy cách của sản phẩm này trong URL lưu của sản phẩm khác. | Giá hợp lệ được cập nhật. Tổ hợp trùng, giá âm và ID quy cách không thuộc sản phẩm bị từ chối. |
| GD5-10-TC04 | Bật/tắt sản phẩm, danh mục và quy cách cuối của sản phẩm. Kiểm tra trang chủ và danh sách phía khách. | Trang khách phản ánh thay đổi. Sản phẩm chỉ hiển thị khi sản phẩm và danh mục đang bật, có ít nhất một quy cách đang hoạt động. |
| GD5-10-TC05 | Yêu cầu xóa danh mục chứa một sản phẩm đã ẩn, rồi xóa một danh mục rỗng. | Máy chủ giữ danh mục còn sản phẩm và báo lý do. Danh mục rỗng được xóa. |
| GD5-10-TC06 | Tạo dữ liệu dòng đơn đã tham chiếu quy cách. Thử sửa kích thước rồi thử sửa giá tham khảo. | Máy chủ chặn sửa thông số định danh đã dùng. Giá tham khảo mới hiện ở trang khách và giá snapshot của dòng đơn vẫn giữ nguyên. |
