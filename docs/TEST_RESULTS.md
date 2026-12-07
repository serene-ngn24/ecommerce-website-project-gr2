# Kết quả kiểm thử MVC

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Phiên bản:** bản local GD4-02 và phần giá tham khảo GD5-01, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5076` và SQLite thử riêng. Kiểm tra bằng yêu cầu HTTP trực tiếp và đối chiếu nội dung HTML trả về.

| Mã ca | Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| GD5-01-TC01 | Hai quy cách đang hoạt động của Custom Printed Slogan cùng giá 120.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị một giá tham khảo **120.000 ₫** trên thẻ. | Đạt |
| GD5-01-TC02 | Hai quy cách đang hoạt động của Uchiwa Fan có giá 85.000 ₫ và 150.000 ₫, quy cách đã tắt có giá 45.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị **85.000 ₫ – 150.000 ₫** trên thẻ. Quy cách đã tắt không làm thay đổi khoảng giá. | Đạt |

Kiểm tra bổ sung qua HTTP cho thấy trang chủ hiển thị 4 sản phẩm `IsFeatured`, `/Products` hiển thị 8 sản phẩm mẫu và `?category=quat` chỉ hiển thị Uchiwa Fan. Danh mục không có kết quả hiển thị thông báo rỗng. Khi tắt toàn bộ quy cách của một sản phẩm trong DB thử, sản phẩm đó vắng mặt ở cả hai trang. Fabric Slogan hiển thị **120.000 ₫ – 180.000 ₫** từ ba quy cách đã seed. Các giá trị thử được khôi phục sau kiểm tra.

## GD5-02 — Tìm kiếm, lọc và sắp xếp

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Phiên bản:** bản local GD5-02, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5077` với SQLite thử riêng. Kiểm tra phản hồi HTML qua HTTP.

| Mã ca | Quan sát thực tế | Trạng thái |
| --- | --- | --- |
| GD5-02-TC01 | Mặc định và sau Đặt lại đều có 8 sản phẩm, trang chủ vẫn có 4. Từ khóa ` ACRYLIC ` và danh mục Mica trả đúng hai sản phẩm theo cả hai chiều. Lọc Ảnh in sắp Postcard trước Photocard. | Đạt |
| GD5-02-TC02 | Khoảng 50.000–100.000 ₫ trả Postcard, Photocard, Keychain, Uchiwa; hai biên 75.000 ₫ chỉ trả Keychain; khoảng 0–45.000 ₫ chỉ trả Badge. | Đạt |
| GD5-02-TC03 | Kết hợp đủ năm thuộc tính lọc trả đúng Fabric. Tổ hợp khớp trên các quy cách khác nhau trả danh sách rỗng. Khi lọc Slogan từ 150.000 ₫ và sắp giảm, Custom Printed Slogan đứng trước Fabric. Thẻ Fabric giữ khoảng 120.000–180.000 ₫. | Đạt |
| GD5-02-TC04 | Các giá sai và số mặt in 3 đều bị báo lỗi. Khoảng giá đảo biên đánh dấu cả hai ô. Các phản hồi lỗi đều không có thẻ sản phẩm. | Đạt |
| GD5-02-TC05 | Từ khóa `xyz` với danh mục Quạt trả 0 / 8 kèm thông báo rỗng. | Đạt |
| GD5-02-TC06 | Tên thử `ẢNH MẪU [DEMO]` khớp từ khóa chữ thường cùng dấu và ngoặc. Hai từ khóa không dấu hoặc khác ngoặc không khớp. Tên được khôi phục sau kiểm tra. | Đạt |
| GD5-02-TC07 | Tắt quy cách 30 × 70 cm làm quy cách đó vắng khỏi bộ lọc và kết quả. Thẻ Fabric hiển thị 120.000–150.000 ₫. Quy cách được bật lại sau kiểm tra. | Đạt |

Minh chứng Chrome trên bản MVC thử riêng. [Lọc kết hợp theo năm thuộc tính](minh-chung-truong/gd5-02/01-loc-ket-hop.png) · [Khoảng giá không hợp lệ](minh-chung-truong/gd5-02/02-khoang-gia-khong-hop-le.png).

## GD5-16 — Hiển thị đánh giá sản phẩm

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường chạy bản Release đã stage trên host MVC thử, dùng component và view của dự án với SQLite riêng.

| Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| Custom Printed Slogan chưa có đánh giá. | HTTP 200, hiện “Chưa có đánh giá.” | Đạt |
| Fabric Slogan có hai đánh giá công khai (5 và 3 sao) và một đánh giá ẩn. Uchiwa Fan có đánh giá riêng. | HTTP 200, hiện “4,0 / 5 từ 2 đánh giá” và đúng hai đánh giá công khai. Đánh giá ẩn và đánh giá của Uchiwa Fan vắng mặt. Nội dung có thẻ HTML được hiển thị dưới dạng văn bản. | Đạt |

GD5-16 chờ kiểm thử luồng gửi đánh giá ngày 11/12.
