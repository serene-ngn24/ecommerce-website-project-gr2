# Ichigo Studio

Tài liệu cho nhóm về trình thiết kế bằng mẫu (quyết định ngày 11/12, bổ sung cho GD5-04).

## Phạm vi

- Khách chọn mẫu có sẵn, thay chữ, màu, font, thêm ảnh của mình và xuất file in đúng khổ ngay trên trình duyệt.
- Không phải trình vẽ tự do. Mẫu không chứa logo, hình thần tượng hoặc tên nhóm nhạc. Ảnh minh họa trong mẫu được vẽ bằng code.
- File xuất ra đi qua `DesignStorage` như file khách tự tải: kiểm tra đuôi và chữ ký file, giới hạn 20 MB, lưu ngoài `wwwroot` và nhân viên duyệt.
- Thông số in (dpi, lề tràn, vùng an toàn) trong `design-templates.json` là ước tính, cần đối chiếu với xưởng.

## Nguyên tắc chung

Studio luôn điền file in vào đúng ô chọn file ở nơi khách đang thao tác. Sau đó file đi theo đúng luồng của ô đó, giống hệt file khách tự chọn. Không có trạng thái ẩn chuyển giữa các trang, nên mỗi dòng giỏ hàng có thiết kế riêng và khách có thể đặt nhiều thiết kế khác nhau cho cùng một quy cách.

## Các điểm vào

| Nơi | File | Studio điền vào | Khi nào file lên server |
| --- | --- | --- | --- |
| Trang Studio `/Studio` | `Controllers/StudioController.cs`, `Views/Studio/Index.cshtml` | Không điền. Nút Dùng mẫu này dẫn tới `/Products/{slug}?mau={mẫu}` | Không |
| Trang chi tiết sản phẩm | `Views/Products/Details.cshtml` (khung `.pd-studio`, mục `.studio-gallery`) | Ô `frontFile`, `backFile` của form Thêm vào giỏ | Khi bấm Thêm vào giỏ hàng (`CartController.Add`) |
| Thêm nhanh ở danh sách sản phẩm | `wwwroot/js/module/catalog-quick-add.js` | Không có thiết kế ở bước này | Khách bổ sung trong giỏ |
| Giỏ hàng | `Views/Cart/Index.cshtml` (`li.cart-design-file`) | Ô tải file của từng mặt in | Ngay khi gắn (`CartController.Upload`, tự tải như khi chọn file) |
| Gửi lại thiết kế sau khi bị yêu cầu sửa | `Areas/Customer/Views/Orders/Details.cshtml` (`.design-reupload__side`) | Ô file của mặt bị từ chối | Khi bấm Gửi thiết kế mới (`OrdersController.ReuploadDesign`, tạo revision mới) |

Checkout không có bước tải file: checkout chặn khi dòng giỏ chưa đủ thiết kế theo số mặt in.

## Quy tắc trên trang chi tiết

- Phải chọn quy cách trước, vì khổ in lấy từ quy cách. Mẫu chọn từ trang Studio (`?mau=`) được giữ đến khi khách chọn quy cách.
- Đổi sang quy cách khác khổ thì thiết kế mẫu đã gắn bị bỏ và có thông báo, vì file in không còn đúng kích thước.
- Khách tự chọn file khác vào ô thì file đó thay thiết kế mẫu.

## Bản nháp trong trình duyệt

- Chỉ dùng cho khách chưa đăng nhập ở trang chi tiết. Thêm vào giỏ khi chưa đăng nhập sẽ chuyển sang trang đăng nhập và mất file đã chọn (`designsLost=1`). Bản nháp giúp khôi phục thiết kế mẫu vào ô file khi khách quay lại, sau đó bị xóa.
- Lưu trong IndexedDB `ichigo-studio`, kho `drafts`, khóa `option:{ProductOptionId}:{front|back}`. Bản cũ hơn 30 ngày tự xóa.
- Giỏ hàng và form gửi lại thiết kế không đọc bản nháp.

## Thêm mẫu mới

1. Thêm mẫu vào `templates` trong `design-templates.json`: `name`, `style` (id trong `styles`), `showcase` (slug sản phẩm làm ảnh đại diện), `fields` (texts, colors, photos, font) và `layouts` theo khổ `landscape`, `portrait`, `square`.
2. Tọa độ tính theo tỉ lệ khung thành phẩm (0 đến 1); cỡ chữ và độ dày tính theo cạnh ngắn.
3. Thêm id mẫu vào `templates` của từng sản phẩm dùng được mẫu.
4. Mở trang Studio, trang chi tiết, giỏ hàng và form gửi lại thiết kế để kiểm tra.
