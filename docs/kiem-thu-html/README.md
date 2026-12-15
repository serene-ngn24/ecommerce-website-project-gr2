# Kết quả kiểm thử bản HTML tham chiếu

Các kết quả dưới đây do Nguyễn Văn Trường ghi nhận trên bản HTML, CSS và JavaScript của Ichigo Printing trong Buổi 2–3. Từng mục giữ nguyên phiên bản, mã ca, môi trường và minh chứng. Các kết quả được trích khi mô tả baseline hoặc so sánh trước và sau khi chuyển sang MVC.

| Phần tham chiếu | Cách nhóm dùng lại |
| --- | --- |
| [Giao diện và hiệu ứng](#giao-dien-va-hieu-ung) | Đối chiếu hành vi hover, focus và bố cục hẹp khi kiểm thử giao diện MVC. |
| [Tìm kiếm, lọc và giỏ hàng](#tim-kiem-loc-va-gio-hang) | GD5-02 và GD6-01 chọn ca P3 để kiểm tra từ khóa, danh mục, sắp xếp, trạng thái rỗng và hành vi giỏ sau khi lọc. |
| [Lọc khoảng giá và đặt lại](#loc-khoang-gia-va-dat-lai) | GD5-02 và GD6-01 chọn ca MR cho khoảng giá, dữ liệu sai, bộ lọc kết hợp và nút Đặt lại. Bổ sung ca MVC cho kích thước, chất liệu và số mặt in. |

Báo cáo chung `TEST_RESULTS.md` (GD6-05) ghi kết quả chạy trên bản MVC, người chạy, ngày chạy và liên kết ảnh. Ảnh đi kèm ngày giờ hoặc commit của bản đã chạy. Tham khảo [minh chứng MVC của GD4-01](../evidence/minh-chung-truong/gd4-01) cho các ca build, khởi động và trang chủ đã thực hiện.

<a name="giao-dien-va-hieu-ung"></a>

## Kiểm thử trang Giới thiệu và hiệu ứng tương tác

Phạm vi: About và hiệu ứng tương tác. Mã đã push lên main tại af9171fbd589a6b569359c14d76168faf88b1e45.

| Hạng mục | Cách kiểm tra | Kết quả và minh chứng |
|---|---|---|
| About và ảnh | Mở trang trên máy | Đủ logo và ba ảnh. [Ảnh 14](../evidence/minh-chung-truong/14_about_lien_he_dung_mau_desktop.png) |
| About màn hình hẹp | Device Toolbar theo thiết lập 390px | Bố cục dọc, đủ liên hệ. [Ảnh 26](../evidence/minh-chung-truong/26_about_390px.png) |
| Menu | Hover và Tab | Có màu, gạch chân và vòng focus. [Ảnh 15](../evidence/minh-chung-truong/15_menu_hover.png), [16](../evidence/minh-chung-truong/16_menu_focus.png) |
| Xem chi tiết | Hover và Tab | Có trạng thái rõ. [Ảnh 18](../evidence/minh-chung-truong/18_nut_xem_chi_tiet_focus.png), [24](../evidence/minh-chung-truong/24_nut_xem_chi_tiet_hover.png) |
| Đặt in | Hover và Tab | Có phản hồi giao diện. [Ảnh 20](../evidence/minh-chung-truong/20_nut_dat_in_focus.png), [21](../evidence/minh-chung-truong/21_nut_dat_in_hover.png) |
| Ảnh và thẻ sản phẩm | Tab vào ảnh trong danh sách, hover thẻ | Vòng nằm trong khung, không thấy che thẻ bên cạnh. [Ảnh 22](../evidence/minh-chung-truong/22_anh_san_pham_focus.png), [23](../evidence/minh-chung-truong/23_the_san_pham_hover.png) |
| Footer | Tab đến liên kết trên nền tối | Vòng trắng rõ. [Ảnh 17](../evidence/minh-chung-truong/17_footer_focus.png) |
| Liên kết bốn trang | Mở Trang chủ, Sản phẩm, Giới thiệu, Xem chi tiết | Đã kiểm tra tại máy. Tên cuối là product.html |
| Tích hợp sau push | Đối chiếu HTML, CSS và đường dẫn ảnh trên GitHub | Có bốn trang và tám sản phẩm, đường dẫn tài nguyên phù hợp |

### Vấn đề và cách xử lý

| Vấn đề hoặc đề xuất | Xử lý | Kết quả |
|---|---|---|
| Cover có thể cắt ảnh About | Dùng contain theo yêu cầu giữ đầy đủ sản phẩm | Thấy đầy đủ hình, không méo |
| Vòng focus chung trên footer tối | Dùng vòng trắng | Minh chứng [ảnh 17](../evidence/minh-chung-truong/17_footer_focus.png) |
| Focus ảnh có thể bị cắt | Đưa vòng vào trong khung, dùng hai màu | Minh chứng [ảnh 22](../evidence/minh-chung-truong/22_anh_san_pham_focus.png) |
| products.html đổi thành product.html | Đồng bộ menu, CTA và breadcrumb | Liên kết giữa các trang phù hợp |
| Header nằm giữa ảnh chụp toàn trang đầu tiên | Trở về đầu trang và chụp lại | [Ảnh 26](../evidence/minh-chung-truong/26_about_390px.png) có header đúng vị trí. Không ghi thành sửa CSS |
| Push bị từ chối do main có cập nhật | Tích hợp cập nhật nhóm, xử lý xung đột CSS | Push thành công tại af9171f |

Không khẳng định đã đo tự động độ dịch chuyển bố cục. Kiểm thử đủ ba kích thước cho toàn website do Gia Khang tổng hợp. Nút Đặt in và tài khoản minh họa chưa phải chức năng đặt hàng hoặc kênh liên hệ đã vận hành.

<a name="tim-kiem-loc-va-gio-hang"></a>

## Kiểm thử Buổi 3 – Prompt 3

**Dự án:** Ichigo Printing.

**Phạm vi:** Tìm kiếm theo tên, lọc danh mục, sắp xếp theo giá và ghép với phần giỏ hàng đã có trên nhánh chung.

**Ngày ghi nhận:** 08/11/2026.

**Cập nhật minh chứng:** 09/11/2026.

### 1. Phiên bản và cách kiểm tra

| Hạng mục | Nguồn và phạm vi xác nhận |
|---|---|
| Đầu vào trước Prompt 3 | Commit `384b263`; có 8 sản phẩm và `renderProducts(list)` |
| Ảnh thao tác tại máy | P3-UI-01 đến P3-UI-06 thuộc bản trước ghép; P3-UI-07 thuộc bản sau cập nhật d7e62c2 và áp dụng gói tích hợp |
| Bản ghép đang chuẩn bị | Giữ cập nhật giỏ hàng từ `main` tại `d7e62c2`; bổ sung tìm kiếm, lọc và sắp xếp |
| Kiểm thử xử lý dữ liệu | 16 ca bằng Node.js; giữ nguyên mảng nguồn và các bản ghi đã đóng băng |
| Kiểm thử tích hợp | 12 ca bằng Node.js và LinkeDOM; kiểm tra DOM, sự kiện, giỏ hàng và lưu trữ mô phỏng |
| Giới hạn | LinkeDOM không có bộ dựng bố cục trình duyệt. Ảnh P3-UI-07 bổ sung kiểm tra bản ghép tại máy; các thao tác chưa có xác nhận riêng vẫn được đánh dấu ở mục 5 |

### 2. Kết quả ghi nhận từ ảnh tại máy

#### P3-UI-01. Tìm kiếm theo tên

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| `ACRYLIC`, tất cả danh mục, mặc định | Acrylic Standee và Acrylic Keychain; hiển thị 2 / 8 sản phẩm. | Đạt trong khung ảnh được cung cấp |

![P3-UI-01: Tìm kiếm theo tên](../evidence/minh-chung-truong/buoi3/p3_01_tim_kiem_acrylic_desktop.png)

#### P3-UI-02. Danh mục và giá tăng dần

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| Từ khóa rỗng, Ảnh in, giá tăng dần | Photo Print / Postcard 50.000đ đứng trước Photocard Set 60.000đ; hiển thị 2 / 8. | Đạt trong khung ảnh được cung cấp |

![P3-UI-02: Danh mục và giá tăng dần](../evidence/minh-chung-truong/buoi3/p3_02_anh_in_gia_tang.png)

#### P3-UI-03. Kết hợp ba điều kiện, giá tăng dần

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| `acrylic`, Phụ kiện mica, giá tăng dần | Acrylic Keychain 75.000đ đứng trước Acrylic Standee 130.000đ; hiển thị 2 / 8. | Đạt trong khung ảnh được cung cấp |

![P3-UI-03: Kết hợp ba điều kiện, giá tăng dần](../evidence/minh-chung-truong/buoi3/p3_03_ket_hop_gia_tang.png)

#### P3-UI-04. Kết hợp ba điều kiện, giá giảm dần

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| `acrylic`, Phụ kiện mica, giá giảm dần | Acrylic Standee 130.000đ đứng trước Acrylic Keychain 75.000đ; hiển thị 2 / 8. | Đạt trong khung ảnh được cung cấp |

![P3-UI-04: Kết hợp ba điều kiện, giá giảm dần](../evidence/minh-chung-truong/buoi3/p3_04_ket_hop_gia_giam.png)

#### P3-UI-05. Không có kết quả

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| `xyz`, tất cả danh mục, mặc định | Hiển thị 0 / 8 và thông báo “Không có sản phẩm phù hợp.”; không còn thẻ sản phẩm. | Đạt trong khung ảnh được cung cấp |

![P3-UI-05: Không có kết quả](../evidence/minh-chung-truong/buoi3/p3_05_khong_co_ket_qua.png)

#### P3-UI-06. Bố cục màn hình hẹp và viền focus

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| Thanh Dimensions ghi 390 × 544 px; từ khóa rỗng, tất cả danh mục, mặc định | Ba điều khiển xếp dọc trong khung ảnh; nhãn đọc được; viền focus ở ô sắp xếp rõ; hiển thị 8 / 8. | Đạt trong khung ảnh được cung cấp |

![P3-UI-06: Bố cục màn hình hẹp và viền focus](../evidence/minh-chung-truong/buoi3/p3_06_mobile_390x544_focus.png)

#### P3-UI-07. Bộ lọc giữ nút giỏ hàng sau tích hợp

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| Từ khóa rỗng; Phụ kiện mica; giá tăng dần | Keychain 75.000đ trước Standee 130.000đ; hiển thị 2 / 8; cả hai có nút giỏ hàng | Đạt qua ảnh bản ghép tại máy |
| Trạng thái giỏ hiện tại | Nút Keychain ghi số lượng 2, khớp badge 2 trên header | Nhất quán trong khung ảnh; chưa xác nhận mức tăng sau từng click |

![P3-UI-07: Lọc, giá tăng dần và nút giỏ hàng](../evidence/minh-chung-truong/buoi3/p3_07_loc_tang_dan_nut_gio_hang.png)

Ảnh của ô sắp xếp xác nhận viền focus được hiển thị. Ảnh tĩnh không xác nhận riêng toàn bộ thứ tự Tab hoặc việc nhấn Enter có tải lại trang hay không. Không suy ra kích thước viewport của các ảnh desktop từ kích thước tệp PNG.

### 3. Kiểm thử các hàm dữ liệu bằng Node.js

| Mã | Trường hợp | Kết quả thực tế | Đánh giá |
|---|---|---|---|
| P3-DATA-01 | Mặc định | `[1, 2, 3, 4, 5, 6, 7, 8]` | Đạt trong Node.js |
| P3-DATA-02 | Tìm acrylic | `[7, 8]` | Đạt trong Node.js |
| P3-DATA-03 | Không phân biệt hoa thường | `[7, 8]` | Đạt trong Node.js |
| P3-DATA-04 | Bỏ khoảng trắng đầu cuối | `[2, 4]` | Đạt trong Node.js |
| P3-DATA-05 | Tìm photo | `[5, 6]` | Đạt trong Node.js |
| P3-DATA-06 | Danh mục Ảnh in | `[5, 6]` | Đạt trong Node.js |
| P3-DATA-07 | Tất cả danh mục | `[1, 2, 3, 4, 5, 6, 7, 8]` | Đạt trong Node.js |
| P3-DATA-08 | Giá tăng dần | `[4, 6, 5, 8, 3, 1, 7, 2]` | Đạt trong Node.js |
| P3-DATA-09 | Giá giảm dần | `[2, 7, 1, 3, 8, 5, 6, 4]` | Đạt trong Node.js |
| P3-DATA-10 | Danh mục kết hợp giá | `[6, 5]` | Đạt trong Node.js |
| P3-DATA-11 | Kết hợp ba điều kiện | `[7, 8]` | Đạt trong Node.js |
| P3-DATA-12 | Từ khóa kết hợp giá | `[4, 2]` | Đạt trong Node.js |
| P3-DATA-13 | Không có kết quả | `[]` | Đạt trong Node.js |
| P3-DATA-14 | Từ khóa và danh mục không khớp | `[]` | Đạt trong Node.js |
| P3-DATA-15 | Nguồn rỗng | `[]` | Đạt trong Node.js |
| P3-DATA-16 | Danh mục không trùng | `["Slogan", "Quạt", "Huy hiệu", "Ảnh in", "Phụ kiện mica"]` | Đạt trong Node.js |

Đối chiếu toàn bộ dữ liệu trước và sau các ca kiểm thử cho kết quả không thay đổi. Mảng nguồn và các bản ghi đã được đóng băng khi chạy các hàm dữ liệu.

### 4. Rà soát và kiểm thử phần ghép giỏ hàng

Mã `cart-list.js` trên `main` chỉ gắn nút sau `DOMContentLoaded`. Khi ghép trực tiếp với bộ lọc, `renderProducts` thay các thẻ sản phẩm nên các nút được gắn trước đó bị loại khỏi DOM. Trường hợp này đã tái hiện trong Node.js với LinkeDOM: ban đầu có đủ nút, sau tìm kiếm còn thẻ sản phẩm nhưng không còn nút giỏ hàng.

Bản ghép bổ sung `data-product-id` và sự kiện `products:rendered`. `cart-list.js` dùng ID để gắn lại nút sau mỗi lần render và chỉ gắn một lần cho mỗi nút. Các listener `pageshow` và `storage` được đăng ký ở phạm vi module, thay vì đăng ký lại cho từng thẻ sau mỗi lần lọc.

| Mã | Trường hợp | Kết quả thực tế | Môi trường |
|---|---|---|---|
| P3-INT-01 | Mở trang: đủ thẻ sản phẩm và nút giỏ hàng | Đạt | Node.js + LinkeDOM |
| P3-INT-02 | Tìm kiếm vẫn giữ nút giỏ hàng | Đạt | Node.js + LinkeDOM |
| P3-INT-03 | Từ khóa và danh mục không khớp tạo danh sách rỗng | Đạt | Node.js + LinkeDOM |
| P3-INT-04 | Lọc Ảnh in và sắp xếp tăng dần | Đạt | Node.js + LinkeDOM |
| P3-INT-05 | Thêm vào giỏ sau lọc cập nhật số lượng và badge | Đạt | Node.js + LinkeDOM |
| P3-INT-06 | Kết hợp ba điều kiện vẫn gắn đúng nút theo ID | Đạt | Node.js + LinkeDOM |
| P3-INT-07 | Đổi thứ tự giảm dần giữ số lượng đang có trong giỏ | Đạt | Node.js + LinkeDOM |
| P3-INT-08 | Không có kết quả rồi khôi phục danh sách giữ giỏ hàng | Đạt | Node.js + LinkeDOM |
| P3-INT-09 | Thông báo render lặp lại không tạo trùng nút hoặc sự kiện click | Đạt | Node.js + LinkeDOM |
| P3-INT-10 | Sự kiện storage cập nhật nút và badge | Đạt | Node.js + LinkeDOM |
| P3-INT-11 | Sự kiện submit được ngăn hành vi mặc định | Đạt | Node.js + LinkeDOM |
| P3-INT-12 | Liên kết chi tiết đúng ID; dữ liệu gốc giữ nguyên; không ghi nhận lỗi thực thi trong môi trường kiểm thử | Đạt | Node.js + LinkeDOM |

### 5. Các thao tác cần xác nhận trên bản ghép tại máy

| Mã | Thao tác | Kết quả mong đợi | Trạng thái |
|---|---|---|---|
| P3-REAL-01 | Tìm `acrylic`, lọc Phụ kiện mica, đổi giá tăng/giảm | Các thẻ vẫn có nút thêm vào giỏ, thứ tự giá đúng | Đã xác nhận Phụ kiện mica + giá tăng dần ở P3-UI-07; chưa có ảnh riêng cho từ khóa và chiều giảm dần trên bản ghép |
| P3-REAL-02 | Nhấn thêm một lần sau khi lọc | Đúng sản phẩm được thêm; số lượng tăng một; badge cập nhật | Ảnh P3-UI-07 ghi Keychain 2 và badge 2; mức tăng sau một lần click chưa được xác nhận riêng |
| P3-REAL-03 | Tìm `xyz`, sau đó xóa từ khóa | Thông báo rỗng rồi danh sách và nút giỏ được khôi phục | Chờ kiểm tra bản ghép trên trình duyệt |
| P3-REAL-04 | Mở viewport 390 × 544 px | Điều khiển, thẻ và nút giỏ nằm trong chiều rộng trang | Chờ kiểm tra bản ghép trên trình duyệt |
| P3-REAL-05 | Dùng Tab qua các điều khiển và nhấn Enter trong ô tìm kiếm | Có focus rõ, trang giữ trạng thái lọc và không tải lại | Chờ xác nhận thao tác trên trình duyệt |

Phạm vi báo cáo này thuộc Prompt 3; không xác nhận thay toàn bộ phần giỏ hàng, trang chi tiết hoặc các chức năng khác của Buổi 3.


<!-- ICHIGO-MO-RONG-BUOI3-20261109 -->

### 6. Cập nhật sau tích hợp và mở rộng ngày 09/11/2026

Phần tích hợp trước đã được push ở commit 6591e79. Header được đồng bộ riêng ở e5b012b; lọc khoảng giá và đặt lại được push ở 91cad95.

[Bảng kiểm thử mở rộng và ảnh minh chứng](#loc-khoang-gia-va-dat-lai) ghi riêng kết quả 19 ca DOM mô phỏng, ảnh thực tế, lỗi mobile đã sửa và các xác nhận trình duyệt còn thiếu. Các trạng thái chờ trong mục trước thuộc thời điểm ghi nhận bản trước.

<a name="loc-khoang-gia-va-dat-lai"></a>

## Kiểm thử mở rộng Buổi 3 – Ichigo Printing

Ngày ghi nhận: 09/11/2026.

### 1. Phạm vi và phiên bản

| Nội dung | Phiên bản hoặc phạm vi |
|---|---|
| Đồng bộ header | Commit `e5b012b`; dùng trang About làm tham chiếu |
| Lọc khoảng giá và đặt lại | Commit `91cad95`; thay `product.html`, `search-filter.js` và thêm `product-filter.css` |
| Dữ liệu | 8 sản phẩm dùng chung; không thay giá hoặc bản ghi nguồn |
| Phản hồi AI | Claude tạo đề xuất; ChatGPT/Codex rà mã, kiểm tra và hỗ trợ điều chỉnh |
| Kiểm tra bằng mã | Node.js + LinkeDOM trên mã đọc lại từ GitHub ở commit `91cad95` |
| Giới hạn | DOM mô phỏng không dựng bố cục và không xác nhận toàn bộ thao tác trên trình duyệt thật |

### 2. Đối chiếu header qua ảnh desktop

Hai ảnh cho thấy cách bố trí logo, menu, biểu tượng và badge tương đồng; mục đang mở được đánh dấu tương ứng. Các trang còn lại đã được đối chiếu cấu trúc mã, chưa có ảnh riêng trong báo cáo này.

![MR-UI-01: Header trang Sản phẩm](../evidence/minh-chung-truong/buoi3-mo-rong/mr_01_header_product.png)

![MR-UI-02: Header trang Giới thiệu](../evidence/minh-chung-truong/buoi3-mo-rong/mr_02_header_about.png)

### 3. Lọc khoảng giá trên giao diện

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| Giá từ 50.000đ đến 100.000đ; tất cả danh mục; Mặc định | 4/8 sản phẩm: Uchiwa Fan 85.000đ, Photocard Set 60.000đ, Photo Print / Postcard 50.000đ, Acrylic Keychain 75.000đ | Đúng khoảng giá và thứ tự gốc. Ảnh này không xác nhận sắp xếp giá tăng dần |

![MR-UI-03: Lọc khoảng giá, thứ tự mặc định](../evidence/minh-chung-truong/buoi3-mo-rong/mr_03_loc_khoang_gia.png)

### 4. Kết hợp từ khóa, danh mục và khoảng giá

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| acrylic; Phụ kiện mica; 50.000–100.000đ; Mặc định | Chỉ Acrylic Keychain 75.000đ; đếm 1/8 | Đạt trong ảnh được cung cấp |
| Trạng thái giỏ hàng | Nút Keychain ghi số lượng 2, badge header là 2 | Nhất quán trong khung ảnh; chưa chứng minh mức tăng sau từng click |

![MR-UI-04: Kết hợp từ khóa, danh mục và khoảng giá](../evidence/minh-chung-truong/buoi3-mo-rong/mr_04_loc_ket_hop.png)

### 5. Khoảng giá không hợp lệ

| Điều kiện | Kết quả quan sát | Đánh giá |
|---|---|---|
| Giá từ 1.500.000đ; giá đến 500.000đ | Báo “Giá từ không được lớn hơn giá đến.”; đánh dấu hai ô; vùng danh sách yêu cầu nhập khoảng giá hợp lệ và không có thẻ | Đạt trong ảnh được cung cấp |

![MR-UI-05: Khoảng giá đảo ngược](../evidence/minh-chung-truong/buoi3-mo-rong/mr_05_loi_khoang_gia.png)

### 6. Mobile và điều chỉnh khoảng cách

| Thời điểm | Kết quả quan sát | Kết luận |
|---|---|---|
| Trước sửa; Dimensions ghi 390 × 544 | Điều khiển xếp dọc; nút đặt lại có focus; đếm 8/8; khoảng trống lớn giữa ô giá đến và nút | Cần sửa CSS |
| Sau sửa selector mobile | Ảnh toàn trang không còn khoảng trống lớn trước nút | Đã có ảnh đối chiếu tổng quát; chưa có ảnh cận mới ghi rõ Dimensions để xác nhận đầy đủ |

![MR-UI-06: Mobile 390 × 544 trước sửa khoảng cách](../evidence/minh-chung-truong/buoi3-mo-rong/mr_06_mobile_truoc_sua.png)

Nguyên nhân được đối chiếu trong mã: `#filter-form .filter-price .filter-field` giữ `flex: 1 1 140px` do có độ ưu tiên cao hơn selector mobile cũ. Quy tắc mobile được bổ sung selector tương ứng để áp dụng `flex: 0 0 auto`.

![MR-UI-07: Ảnh toàn trang sau sửa khoảng cách](../evidence/minh-chung-truong/buoi3-mo-rong/mr_07_mobile_sau_sua.png)

Ảnh MR-UI-07 bị thu nhỏ còn 111 × 2047 pixel. Không suy ra CSS viewport hoặc khả năng đọc chữ từ kích thước tệp này. Header nằm giữa nội dung trong ảnh chụp có thể liên quan vị trí cuộn khi chụp với header sticky; chưa có căn cứ coi đây là lỗi CSS header.

### 7. Kết quả kiểm tra bằng Node.js + LinkeDOM

Các ca dưới đây do ChatGPT/Codex thực hiện trong môi trường hỗ trợ, không phải kết quả chạy tại VS Code của người thực hiện bài. Mã được lấy lại từ commit `91cad95`. Trạng thái validity của ô số và lưu trữ được mô phỏng.

| Mã | Trường hợp và kết quả đối chiếu | Kết quả |
|---|---|---|
| MR-DOM-01 | Ban đầu đủ 8 thẻ, 8 nút giỏ; đếm 8/8; 6 option gồm tất cả và 5 danh mục | Đạt |
| MR-DOM-02 | Khoảng 50.000–100.000đ, tăng dần: ID 6,5,8,3; đếm 4/8 | Đạt |
| MR-DOM-03 | Cùng khoảng giá, giảm dần: ID 3,8,5,6 | Đạt |
| MR-DOM-04 | Chỉ từ 100.000đ: ID 1,2,7; chỉ đến 60.000đ: ID 4,5,6; hai biên 75.000đ: ID 8; biên 0 được xử lý đúng | Đạt |
| MR-DOM-05 | Từ khóa ACRYLIC có khoảng trắng, Phụ kiện mica, 50.000–100.000đ và tăng dần: ID 8, đếm 1/8 | Đạt |
| MR-DOM-06 | Thêm Keychain sau lọc: số lượng và badge tăng tương ứng | Đạt |
| MR-DOM-07 | Đặt lại: điều khiển về mặc định, đủ ID 1–8 theo thứ tự gốc và giữ số lượng giỏ | Đạt |
| MR-DOM-08 | Giá từ 200.000đ: đếm 0/8, thông báo không có sản phẩm và phát sự kiện render | Đạt |
| MR-DOM-09 | Giá từ lớn hơn giá đến: đánh dấu hai ô, thông báo đúng, không có thẻ và vẫn phát sự kiện | Đạt |
| MR-DOM-10 | Sửa khoảng giá hợp lệ: xóa lỗi, aria-invalid, aria-describedby và custom validity; lọc hoạt động lại | Đạt |
| MR-DOM-11 | Từ chối số âm, thập phân, ký hiệu mũ, số vượt giới hạn an toàn, chữ và Infinity; chấp nhận ô trống và số nguyên không âm | Đạt |
| MR-DOM-12 | Giá âm chỉ ở một ô: chỉ đánh dấu ô đó và không hiển thị thẻ | Đạt |
| MR-DOM-13 | value rỗng nhưng badInput=true: vẫn báo lỗi; đặt lại khôi phục danh sách | Đạt với validity mô phỏng |
| MR-DOM-14 | Submit với giá hợp lệ hoặc không hợp lệ đều được preventDefault | Đạt trong DOM mô phỏng |
| MR-DOM-15 | Lọc, render và đặt lại lặp nhiều lần: mỗi thẻ có một nút; mỗi click tăng một; không trùng danh mục | Đạt |
| MR-DOM-16 | Gọi lại init: không gắn lặp listener submit hoặc option | Đạt |
| MR-DOM-17 | Sự kiện storage cập nhật nội dung nút và badge | Đạt |
| MR-DOM-18 | Giữ header, footer, thứ tự script/CSS, nhãn, link chi tiết, dữ liệu nguồn; không ghi nhận lỗi thực thi trong môi trường kiểm tra | Đạt |
| MR-DOM-19 | Script vẫn khởi tạo khi DOMContentLoaded đang chờ; lọc và thêm giỏ sau đó hoạt động | Đạt |

Tổng cộng 19/19 ca đạt trong môi trường mô phỏng. Kết quả này không thay thế kiểm tra bố cục, nhập số hoặc chuỗi thao tác bàn phím trên trình duyệt thật.

### 8. Các xác nhận trình duyệt còn thiếu

| Nội dung | Trạng thái |
|---|---|
| Khoảng giá kết hợp giá tăng/giảm trên bản mở rộng | Đã kiểm tra bằng mã; chưa có ảnh riêng của thao tác này |
| Gõ ký tự tạo badInput, sửa lỗi rồi đặt lại trên trình duyệt | Đã kiểm tra bằng mô phỏng; chưa có xác nhận thao tác thật riêng |
| Toàn bộ thứ tự Tab và Enter không tải lại trang | Ảnh có viền focus; chưa xác nhận đầy đủ chuỗi thao tác |
| Mobile sau sửa với Dimensions 390 × 544 rõ trong ảnh | Có ảnh tổng quát sau sửa; cần ảnh cận rõ để bổ sung |

### 9. Trạng thái lưu mã

| Commit | Nội dung | Trạng thái |
|---|---|---|
| `e5b012b` | Đồng bộ header | Đã push lên main và đọc lại trên GitHub |
| `91cad95` | Lọc khoảng giá và đặt lại | Đã push lên main; Terminal báo working tree sạch; đã đọc lại mã và kiểm tra lại 19 ca |

Phạm vi kiểm tra tập trung trang danh sách và điểm nối giỏ hàng. Không xác nhận thay toàn bộ nghiệp vụ giỏ hàng, đặt hàng hoặc các trang khác.
