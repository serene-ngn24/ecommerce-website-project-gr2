# CHANGELOG – Ichigo Printing

Tài liệu ghi nhận những thay đổi đã được tích hợp vào repository thông qua các lần merge Pull Request.

## Quy ước ghi nhận

- Mỗi lần Pull Request được merge vào nhánh chung phải bổ sung một mục.
- Ghi rõ ngày merge, nhánh nguồn, nhánh đích, mã công việc và nội dung thay đổi.
- Chỉ ghi nhận thay đổi đã merge thành công; không ghi các công việc mới chỉ hoàn thành trên máy cá nhân hoặc đang chờ review.
- Nếu một lần merge có nhiều thay đổi, có thể ghi chung trong một mục nhưng phải liệt kê rõ nội dung.

## Lịch sử thay đổi

### 2026-12-15 – [GD7-04] Cước quốc tế và thuế nhập khẩu tính theo từng sản phẩm, dữ liệu demo

- **Nhánh nguồn:** commit trực tiếp
- **Nhánh đích:** `main`
- **Pull Request:** không có
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Báo giá tách phần quốc tế thành cước bay Hàn Quốc về Việt Nam (cân nặng ước tính từng sản phẩm × cước theo kg) và thuế nhập khẩu (theo mã HS: VKFTA khi có C/O mẫu VK, MFN khi không có); hệ thống gợi ý sẵn, nhân viên sửa theo tờ khai. Migration `AddQuoteImportBreakdown`; tổng tiền và `CK_Quotes_Amounts` không đổi.
  - Trang đơn của khách và nhân viên, email báo giá, biên nhận và trang chính sách hiển thị từng phần; báo giá cũ vẫn hiển thị một dòng như trước.
  - Seed có thể tạo thêm tài khoản khách bằng email thật qua `DemoData__CustomerEmail`; README có bảng tài khoản demo và biến môi trường; file thiết kế mẫu trong `docs/demo-designs/`.
- **Kết quả:** Đã đưa lên `main`.

### 2026-12-15 – [GD7-02, GD7-03] Luồng đặt in xuyên suốt, báo giá có phí và thuế, Security & Testing

- **Nhánh nguồn:** commit trực tiếp
- **Nhánh đích:** `main`
- **Pull Request:** không có (GD7-02: commit `e3d22c5` đến `cbd0185`; GD7-03: các commit sau `e4dd941`)
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Thanh toán VNPay Sandbox chạy trên máy bất kỳ không cần tunnel: ghi nhận từ trang quay về đã kiểm chữ ký, tra cứu giao dịch chưa xác minh, email khi đã thanh toán; gỡ mã MoMo không có giao diện.
  - Báo giá có phí vận chuyển Hàn Quốc → Việt Nam và thông quan, thuế GTGT lưu theo báo giá (8% đến 31/12/2026, 10% từ 01/01/2027); migration `AddQuoteImportFeeAndVat`. Email thanh toán có biên nhận.
  - Trang đơn của khách và nhân viên có thanh tiến trình 7 bước và khung việc cần làm; duyệt thiết kế, lập báo giá, cập nhật tiến độ, tạo vận đơn ngay trong khung; hộp xác nhận của website thay `confirm()`; thêm vào giỏ không chuyển trang; danh sách mã giảm giá đang có ở checkout và báo giá.
  - Vận đơn GHN: link theo dõi trong email và trang đơn, email báo khi giao không thành công hoặc hoàn hàng. Đợt pre-order sửa được và hủy được khi chưa có đơn.
  - Bảo mật: giới hạn tần suất cho mã giảm giá, gửi yêu cầu và mã nhận hàng; Content-Security-Policy, HSTS và trang lỗi cho môi trường hosting; header chống clickjacking.
  - Tài liệu: bảo mật và kiểm thử trong `docs/SECURITY-TESTING.md`, rà soát độc lập lần 1 và lần 2 trong `docs/REVIEW-GD7-02.md`, kết quả trong `docs/TEST_RESULTS.md`.
- **Kết quả:** Đã đưa lên `main`.

### 2026-12-13 – [GD5-20, GD5-17, GD5-10, Blog] Chat live, kiểm tra mã ưu đãi ở bước gửi yêu cầu, xuất bản blog

- **Nhánh nguồn:** commit trực tiếp
- **Nhánh đích:** `main`
- **Pull Request:** không có (commit `eace9ea` đến `4086a25`)
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Chat live (GD5-20): hội thoại khách tạo khi chưa đăng nhập được chuyển vào tài khoản sau khi đăng nhập; nút chat hiện số tin trả lời mới; nhân viên trả hội thoại về hàng chờ; khách thấy trạng thái chờ nhận, đã nhận, đã xong.
  - Voucher (GD5-17): khách kiểm tra mã ngay ở bước gửi yêu cầu đặt in, thấy mức giảm dự kiến; mã không hợp lệ bị chặn khi gửi. Mã vẫn được kiểm tra lại khi lập và xác nhận báo giá.
  - Dữ liệu demo: thêm vùng giao hàng `HCMC_PREVIEW` để checkout trong môi trường Development tính được phí cho địa chỉ TP.HCM.
  - Blog: xuất bản 5 bài, sửa một chi tiết sai so với nguồn, bỏ các câu dựa trên nguồn không kiểm chứng được, thay ảnh bìa có thương hiệu.
  - Kiểm thử: bổ sung TC-060 đến TC-068 trong `docs/TEST_PLAN.md`; kết quả TC-060 đến TC-068, TC-031 đến TC-034 và TC-045 trong `docs/TEST_RESULTS.md`.
- **Kết quả:** Đã đưa lên `main`.

### 2026-12-12 – [GD5-04, GD4-02] Thiết kế bằng mẫu (Ichigo Studio), gửi lại thiết kế bị từ chối, cảnh báo độ nét ảnh

- **Nhánh nguồn:** `feature/GD5-04-on-main`
- **Nhánh đích:** `main`
- **Pull Request:** #17
- **Người thực hiện:** Nguyễn Văn Trường
- **Nội dung thay đổi:**
  - Ichigo Studio: trang `/Studio` và nút "Thiết kế bằng mẫu" ở trang sản phẩm và giỏ hàng; chọn mẫu theo kích thước sản phẩm, xem trước 2D, kết quả được điền vào ô tải thiết kế sẵn có. Khách chưa đăng nhập được lưu bản nháp và khôi phục sau khi đăng nhập.
  - Cảnh báo độ nét: ảnh tự tải lên được tính độ phân giải theo kích thước in. Ảnh quá thấp hiện hộp xác nhận, ảnh hơi thấp hiện cảnh báo dạng toast; không chặn khách, kèm gợi ý kích thước ảnh nên dùng.
  - Gửi lại thiết kế: khi đơn ở trạng thái Cần chỉnh sửa, khách tải lại mặt bị từ chối, hệ thống tạo revision N+1 ở trạng thái Chờ duyệt, giữ file cũ, mang theo mặt không bị từ chối và đánh dấu các báo giá cũ là đã thay thế.
  - Xem file thiết kế: thêm đường dẫn `/DesignFiles/{id}`, header `nosniff`, `no-store` và CSP hạn chế; kiểm tra quyền sở hữu.
  - Thông báo toast thống nhất toàn site (`notify.js`), thông báo xác thực mặc định bằng tiếng Việt, thêm mục Studio ở menu và chân trang.
  - Sửa lỗi nút "Tiếp tục gửi yêu cầu đặt in" vẫn bị khóa sau khi xóa dòng thiếu thiết kế trong giỏ.
  - Dữ liệu demo GD4-02: bổ sung tùy chọn in (huy hiệu 32 và 58 mm...).
  - Kiểm thử: bổ sung TC-048 đến TC-059 trong `docs/TEST_PLAN.md`; kết quả TC-048 đến TC-054 và TC-057 đến TC-059 trong `docs/TEST_RESULTS.md`, mục "GD5-04 và Ichigo Studio trên nền main". TC-055 và TC-056 chưa chạy.
  - Chưa thuộc phạm vi: màn hình Staff/Admin duyệt thiết kế (GD5-08).
- **Kết quả:** Đã merge thành công.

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
