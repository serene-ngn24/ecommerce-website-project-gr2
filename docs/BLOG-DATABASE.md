# Blog SQLite — bổ sung sau bảo vệ

Căn cứ source main `71300627f7f321b4ef3665de7861227286cfc799`. BlogPosts (entity BlogEntry) lưu nội dung Markdown, SEO, tác giả, trạng thái, ngày xuất bản, featured, slug unique, metadata ảnh và liên kết JSON. BlogImportReceipts lưu dấu nhập dữ liệu lần đầu. Ảnh vật lý vẫn ở wwwroot/images/blog; không lưu binary. Không đọc Markdown trên request thông thường. Trang chủ và Blog dùng EF Core async; BlogPosts đăng ký Scoped. Admin `/Admin/Blog` CRUD, chọn ảnh có sẵn, nháp/xuất bản, preview bảo vệ bằng role Admin. Không hỗ trợ upload ảnh mới hoặc sửa danh sách bài liên quan/catalog từ giao diện Admin ở bản này; metadata cũ giữ nguyên. Slug không đổi khi sửa tiêu đề.

## Migration và nhập dữ liệu

Từ src/IchigoPrinting: dừng app, backup database hiện tại, `dotnet build`, `dotnet ef migrations add AddBlogPosts --output-dir Data/Migrations`, kiểm tra migration chỉ thêm BlogPosts, BlogImportReceipts và unique index, `dotnet ef database update`, `dotnet run -- --seed-blog`, `dotnet run`. Lệnh seed đọc dữ liệu Markdown/JSON đã có, nhập một lần theo transaction và lưu receipt; chạy lại không ghi đè, không phục hồi bài đã xóa. CLI `--import-blog <zip>` nhập bài nháp vào DB đã migrate. Không có fallback file khi chưa seed.

## Nghiệm thu cần thực hiện

- Trên DB hiện có và DB mới: migration không làm mất bảng/dữ liệu cũ; năm bài hiện tại hiển thị như trước, ảnh và liên kết còn đầy đủ.
- Tạo bài nháp từ Admin, khách không thấy ở Home/Blog hoặc URL trực tiếp; Admin xem trước được; Staff/Customer không vào được trang quản trị/preview.
- Xuất bản, xem bài ở URL public, sửa nội dung, xóa, khởi động lại và chạy seed lại để xác nhận không hồi sinh.
- Kiểm tra slug trùng, trường bắt buộc, POST thiếu antiforgery, Markdown HTML và liên kết nguy hiểm, ảnh có sẵn.
- Kiểm tra desktop/tablet/mobile và chạy CartChecks, CheckoutChecks. Chưa có kết quả build/test thực thi từ ChatGPT; không ghi Pass nếu chưa thực sự chạy.

## Hosting

Không ghi đè DB hosting bằng DB local. Backup DB SQLite và cấu hình, dừng app, áp migration + seed trên bản sao chính xác của DB hosting rồi triển khai có kiểm soát. Xác minh đường dẫn DB thật và WAL/SHM trước sao lưu. Giữ nguyên cấu hình VNPay, GHN, SMTP trên Somee. Chưa thay đổi hosting hay main.
