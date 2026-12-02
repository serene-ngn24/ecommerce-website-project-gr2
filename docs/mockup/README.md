# MOCKUP QUẢN TRỊ VIÊN VÀ NHÂN VIÊN – ICHIGO PRINTING

## 1. Tổng quan

Bộ mockup được xây dựng trong phạm vi nhiệm vụ GD3-04 của dự án Ichigo Printing, nhằm mô tả giao diện quản lý và quy trình nghiệp vụ dành cho hai vai trò: Quản trị viên (Admin) và Nhân viên (Staff).

Bộ thiết kế gồm 7 màn hình thuộc 6 nhóm chức năng, làm cơ sở tham chiếu cho quá trình phát triển giao diện và triển khai chức năng của hệ thống.

## 2. Link thiết kế Figma

[Xem bộ mockup Ichigo Printing trên Figma](https://www.figma.com/design/Bdu5GfqTjLXgy3cufm2nBi/GD3-04---Ichigo-Printing-Staff---Admin-Mockup?node-id=0-1)

## 3. Danh sách màn hình

### 3.1. Quản trị viên (Admin)

| STT | Màn hình | Nội dung chính |
|---|---|---|
| 01 | Tổng quan hoạt động | Theo dõi doanh thu mô phỏng, số lượng đơn hàng, trạng thái đơn hàng và sản phẩm được đặt nhiều. |
| 02A | Danh sách sản phẩm | Tìm kiếm, lọc danh mục, thêm sản phẩm, thay đổi trạng thái hiển thị và truy cập trang chỉnh sửa. |
| 02B | Chỉnh sửa sản phẩm | Quản lý thông tin, hình ảnh, mô tả, trạng thái và các tổ hợp tùy chọn đặt in của sản phẩm. |
| 03 | Quản lý danh mục | Quản lý thông tin danh mục, trạng thái hiển thị và các sản phẩm thuộc danh mục. |

#### 01. Tổng quan hoạt động

![Tổng quan hoạt động](<Admin/01 - Tổng quan hoạt động.png>)

#### 02A. Danh sách sản phẩm

![Danh sách sản phẩm](<Admin/02A - Danh sách sản phẩm.png>)

#### 02B. Chỉnh sửa sản phẩm

![Chỉnh sửa sản phẩm](<Admin/02B - Chỉnh sửa sản phẩm.png>)

#### 03. Quản lý danh mục

![Quản lý danh mục](<Admin/03 - Quản lý danh mục.png>)

### 3.2. Nhân viên (Staff)

| STT | Màn hình | Nội dung chính |
|---|---|---|
| 01 | Danh sách đơn hàng | Tiếp nhận, tìm kiếm, lọc và theo dõi các yêu cầu đặt in theo trạng thái. |
| 02 | Chi tiết đơn hàng | Xem thông tin khách hàng, quy cách đặt in, kiểm duyệt file thiết kế, theo dõi và cập nhật tiến độ xử lý đơn hàng. |
| 03 | Lập báo giá | Nhập đơn giá, tổng hợp chi phí sản phẩm và phí giao hàng, gửi báo giá để khách hàng xác nhận. |

#### 01. Danh sách đơn hàng

![Danh sách đơn hàng](<Staff/01 - Danh sách đơn hàng.png>)

#### 02. Chi tiết đơn hàng

![Chi tiết đơn hàng](<Staff/02 - Chi tiết đơn hàng.png>)

#### 03. Lập báo giá

![Lập báo giá](<Staff/03 - Lập báo giá.png>)

## 4. Hệ thống thiết kế (Design System)

### 4.1. Định hướng thiết kế

Phong cách Modern Minimal kết hợp Korean Boutique, ưu tiên sự đơn giản, trực quan và nhất quán với nhận diện thương hiệu Ichigo Printing.

Giao diện tập trung vào khả năng đọc thông tin, giảm số lượng thao tác và làm nổi bật các hành động quan trọng trong quá trình quản lý.

### 4.2. Bảng màu

| Thành phần | Mã màu |
|---|---|
| Màu chủ đạo (Burgundy) | `#991F37` |
| Màu chủ đạo đậm | `#7A1829` |
| Màu nhấn phụ | `#B8324D` |
| Màu hồng nhạt | `#F8E9EC` |
| Màu nền giao diện | `#FAF6F6` |
| Màu nền thành phần | `#FFFFFF` |
| Màu đường viền | `#E8DEE0` |
| Màu văn bản chính | `#2A1E21` |
| Màu văn bản phụ | `#6B5A5E` |

### 4.3. Typography và bố cục

- Font chữ: Roboto.
- Kích thước màn hình: 1440 × 1024 px.
- Chiều rộng sidebar: 248 px.
- Chiều cao header: 72 px.
- Khoảng cách thiết kế: 8, 16, 24 và 32 px.
- Bo góc thành phần: 8–12 px.
- Các nút hành động chính được ưu tiên kích thước và độ tương phản để dễ nhận biết.

## 5. Nguyên tắc thiết kế nghiệp vụ

- Phân tách giao diện và chức năng theo quyền hạn của Admin và Staff.
- Sử dụng thanh tiến trình để thể hiện vòng đời của đơn hàng.
- Hiển thị các hành động phù hợp với trạng thái hiện tại của đơn hàng.
- Kiểm duyệt thiết kế trước khi lập và gửi báo giá.
- Phân biệt giá tham khảo của sản phẩm với giá chính thức do nhân viên báo giá.
- Hỗ trợ quản lý trạng thái hiển thị sản phẩm và danh mục.
- Không bổ sung chức năng quản lý tồn kho do hệ thống hoạt động theo mô hình đặt in theo yêu cầu.

## 6. Cấu trúc thư mục

    docs/mockup/
    ├── README.md
    ├── Admin/
    │   ├── 01 - Tổng quan hoạt động.png
    │   ├── 02A - Danh sách sản phẩm.png
    │   ├── 02B - Chỉnh sửa sản phẩm.png
    │   └── 03 - Quản lý danh mục.png
    └── Staff/
        ├── 01 - Danh sách đơn hàng.png
        ├── 02 - Chi tiết đơn hàng.png
        └── 03 - Lập báo giá.png

## 7. Công cụ và phương pháp thực hiện

- ChatGPT: hỗ trợ xây dựng concept, phân tích UX/UI và tạo HTML/CSS phục vụ thiết kế mockup.
- Figma Agent: hỗ trợ dựng các màn hình thiết kế ban đầu.
- html.to.design: chuyển đổi giao diện HTML/CSS thành các layer có thể chỉnh sửa trong Figma.
- Figma Design: kiểm tra, điều chỉnh, đồng bộ giao diện và xuất ảnh PNG.

Quá trình thiết kế được thực hiện thông qua việc đề xuất, đánh giá và điều chỉnh từng màn hình trước khi hoàn thiện bộ mockup.

## 8. Lưu ý khi triển khai

- Các màn hình là mockup giao diện có độ hoàn thiện cao (High-fidelity Mockup), không phải hệ thống đã được lập trình hoàn chỉnh.
- Thông tin khách hàng, đơn hàng, doanh thu, giá bán và số lượng sản phẩm được sử dụng với mục đích minh họa.
- Thanh toán trong phạm vi đồ án là thanh toán mô phỏng.
- Các thao tác, điều kiện nghiệp vụ, kiểm tra dữ liệu và phân quyền cần được triển khai theo tài liệu đặc tả chức năng và thiết kế cơ sở dữ liệu của dự án.
