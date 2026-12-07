# Kết quả kiểm thử MVC

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Phiên bản:** bản local GD4-02 và phần giá tham khảo GD5-01, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5076` và SQLite thử riêng. Kiểm tra bằng yêu cầu HTTP trực tiếp và đối chiếu nội dung HTML trả về.

| Mã ca | Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| GD5-01-TC01 | Hai quy cách đang hoạt động của Custom Printed Slogan cùng giá 120.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị một giá tham khảo **120.000 ₫** trên thẻ. | Đạt |
| GD5-01-TC02 | Hai quy cách đang hoạt động của Uchiwa Fan có giá 85.000 ₫ và 150.000 ₫, quy cách đã tắt có giá 45.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị **85.000 ₫ – 150.000 ₫** trên thẻ. Quy cách đã tắt không làm thay đổi khoảng giá. | Đạt |

Kiểm tra bổ sung qua HTTP cho thấy trang chủ hiển thị 4 sản phẩm `IsFeatured`, `/Products` hiển thị 8 sản phẩm mẫu và `?category=quat` chỉ hiển thị Uchiwa Fan. Danh mục không có kết quả hiển thị thông báo rỗng. Khi tắt toàn bộ quy cách của một sản phẩm trong DB thử, sản phẩm đó vắng mặt ở cả hai trang. Fabric Slogan hiển thị **120.000 ₫ – 180.000 ₫** từ ba quy cách đã seed. Các giá trị thử được khôi phục sau kiểm tra.
