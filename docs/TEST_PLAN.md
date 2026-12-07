# Kế hoạch kiểm thử MVC — giá tham khảo, bộ lọc và đánh giá sản phẩm

Phần này bổ sung các ca GD5-01, GD5-02, GD5-10, GD5-16 và GD5-17 cho kế hoạch chung GD6-01. Chạy trên MVC với cơ sở dữ liệu kiểm thử. Ghi người chạy, phiên bản, kết quả thực tế và minh chứng vào `TEST_RESULTS.md` sau khi chạy từng ca.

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
