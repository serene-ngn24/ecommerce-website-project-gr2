# Kế hoạch kiểm thử MVC — giá tham khảo và đánh giá sản phẩm

Phần này bổ sung các ca GD5-01 và GD5-16 cho kế hoạch chung GD6-01. Các ca dưới đây là kế hoạch chạy trên MVC với cơ sở dữ liệu kiểm thử. Ghi người chạy, phiên bản, kết quả thực tế và minh chứng vào `TEST_RESULTS.md` sau khi chạy từng ca.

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
