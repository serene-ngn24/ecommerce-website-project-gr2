# Kiến trúc Ichigo Printing

Tài liệu này mô tả source MVC hiện hành tại `src/IchigoPrinting/`. Quy tắc nghiệp vụ và phạm vi nghiệm thu xem [REQUIREMENTS.md](REQUIREMENTS.md) và [TEST_RESULTS.md](TEST_RESULTS.md).

## Thành phần

| Thành phần | Vai trò trong source |
|---|---|
| ASP.NET Core MVC/Razor | `Controllers/`, `Areas/`, `Views/` nhận request, kiểm tra quyền và render giao diện; `ViewModels/` tách dữ liệu trình bày khỏi entity. |
| Service layer | `Services/` xử lý catalog, giỏ, checkout, file thiết kế, báo giá, thanh toán, vận chuyển, pre-order và thông báo. |
| EF Core/SQLite | `Data/AppDbContext.cs`, `Data/V22ModelConfiguration.cs` và migrations quản lý mô hình quan hệ. Connection string `IchigoPrinting` lấy từ configuration. |
| Identity | Bảy bảng Identity, role Customer/Staff/Admin, cookie và kiểm tra ownership ở server. |
| Static và private files | `wwwroot/` phục vụ tài nguyên công khai; `DesignStorage` lưu file thiết kế bên ngoài vùng tĩnh và controller kiểm tra quyền tải. |
| External adapters | GHN, VNPay, MoMo và email được cấu hình theo môi trường. `Program.cs` đăng ký service/HTTP client; không đồng nhất kiểm thử fake với giao dịch ngoài thật. |

## Luồng nghiệp vụ

Customer đăng nhập, chuẩn bị giỏ và file, chọn địa chỉ, nhận ước tính giao hàng, rồi gửi yêu cầu checkout. `OrderService` tạo Order và snapshot giao hàng trước thanh toán. Staff/Admin xử lý thiết kế và lập Quote từ revision hợp lệ; Customer có thể chấp nhận Quote rồi thanh toán. Payment callback/reconciliation xử lý trạng thái và idempotency ở server. Pre-order batch, tiến độ đơn, notification và email là các luồng riêng có ràng buộc quyền. Không suy ra mọi thao tác Staff từ quyền truy cập trang Quote.

GHN dùng API và dữ liệu địa điểm fallback trong `Data/ghn-places.json`. Cấu hình giao hàng hiện hành dùng `ShippingSettings`, `FreeShippingPrograms` và snapshot trong Orders/Quotes; bảng `ShippingFees` cũ không thuộc schema mới. Cách hoạt động với dịch vụ ngoài tùy môi trường và phải kiểm chứng riêng.

## Dữ liệu, ràng buộc và giới hạn

[Database Design](DATABASE_DESIGN.md), [DBML](DATABASE_ERD.dbml) và [ERD PNG](images/erd.png) mô tả schema sau 10 migrations. Kiểm chứng trên database SQLite mới: 32 bảng, 317 cột, 32 PK, 53 FK, 95 indexes, 70 CHECK và 3 triggers. Những con số này là kiểm chứng schema, không xác nhận mọi luồng ứng dụng đã nghiệm thu.

Quyền sở hữu giỏ, đơn, Quote và file thiết kế phải được kiểm tra ở server. SQLite transaction bảo vệ thay đổi quan hệ; lưu file hoặc gọi dịch vụ ngoài cần xử lý lỗi và đối soát riêng. Đọc [test plan](TEST_PLAN.md) và [test results](TEST_RESULTS.md) để phân biệt ca đã chạy, chưa chạy, sandbox và production.
