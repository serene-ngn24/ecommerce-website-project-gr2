# CHANGELOG – Ichigo Printing

Tài liệu ghi nhận những thay đổi đã được tích hợp vào repository thông qua các lần merge Pull Request.

## Quy ước ghi nhận

- Mỗi lần Pull Request được merge vào nhánh chung phải bổ sung một mục.
- Ghi rõ ngày merge, nhánh nguồn, nhánh đích, mã công việc và nội dung thay đổi.
- Chỉ ghi nhận thay đổi đã merge thành công; không ghi các công việc mới chỉ hoàn thành trên máy cá nhân hoặc đang chờ review.
- Nếu một lần merge có nhiều thay đổi, có thể ghi chung trong một mục nhưng phải liệt kê rõ nội dung.

## Lịch sử thay đổi

### 2026-12-10 – [GD5-15, GD5-10] Hồ sơ khách hàng, lịch sử sản phẩm; giao diện theo mockup

- **Nhánh nguồn:** `feature/ui-mockup-gd5-15`
- **Nhánh đích:** `main`
- **Pull Request:** #13
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Trang Tài khoản của tôi: đơn gần nhất với tiến trình 7 bước, sản phẩm đã xem gần đây, sản phẩm đã mua; dữ liệu lọc theo tài khoản đang đăng nhập.
  - Sửa họ tên và số điện thoại có kiểm tra phía server; đổi email đăng nhập có xác nhận mật khẩu hiện tại.
  - Đăng nhập và đăng ký theo bố cục 2 cột, thân trang chủ dựng lại theo mockup GD3-03.
  - Khung Admin (sidebar, thẻ thống kê, bộ lọc, công tắc ẩn hiện) cho Sản phẩm, Danh mục, Voucher theo mockup GD3-04; chức năng quản trị không đổi.
  - Minh chứng kiểm thử 16/16 ca trong `docs/TEST_RESULTS.md`, mục "GD5-15 và giao diện theo mockup".
- **Kết quả:** Đã merge thành công.

### 2026-12-10 – [GD5-17, GD5-05] Giới hạn lượt dùng voucher, áp mã trên báo giá; sửa đăng nhập

- **Nhánh nguồn:** `feature/GD5-17-voucher`
- **Nhánh đích:** `main`
- **Pull Request:** #12
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Kiểm tra giới hạn lượt dùng toàn hệ thống và mỗi khách.
  - Khách áp và gỡ mã trên báo giá đang chờ xác nhận; kiểm tra lại mã khi xác nhận báo giá và trước khi tạo giao dịch.
  - Cột Lượt đã dùng ở màn Admin voucher; dữ liệu demo 4 mã và 2 báo giá mẫu.
  - Đăng nhập cho Admin, Staff, Customer và chuyển đúng khu vực; đăng ký tài khoản khách cơ bản.
  - Minh chứng kiểm thử 11/11 ca trong `docs/TEST_RESULTS.md`.
- **Kết quả:** Đã merge thành công.

---

## Mẫu ghi nhận

### YYYY-MM-DD – [Mã công việc] Tên nội dung

- **Nhánh nguồn:** `feature/<mã công việc>`
- **Nhánh đích:** `dev`
- **Pull Request:** #<số PR>
- **Người thực hiện:** <Tên thành viên>
- **Nội dung thay đổi:**
  - <Thay đổi thứ nhất>
  - <Thay đổi thứ hai>
- **Kết quả:** Đã merge thành công.