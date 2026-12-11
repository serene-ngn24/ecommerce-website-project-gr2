# Bàn giao cơ sở dữ liệu — tích hợp GD5-06/07

Ngày 11/12/2026. Các đường dẫn dưới đây thuộc worktree integration/GD5-06-07; số dòng đã đối chiếu mã nguồn sau tích hợp. DB preview chỉ là dữ liệu thử tại máy này.

| # | Câu hỏi bàn giao | Vị trí/chứng cứ hiện hành |
| --- | --- | --- |
| 1 | Hệ quản trị | SQLite qua EF Core; Program.cs:45–46. |
| 2 | Tên file mặc định | ichigo.db; src/IchigoPrinting/appsettings.json:3. |
| 3 | Vị trí dự kiến | Data Source tương đối theo working directory khi chạy ứng dụng. Chạy từ src/IchigoPrinting thì file ở thư mục đó; luôn kiểm tra working directory thực tế. |
| 4 | Absolute path DB tích hợp | D:\IchigoPrinting\integration-GD5-06-07.runtime\fresh.db, do env override khi chạy preview; không nằm trong Git. |
| 5 | Connection string | Data Source=ichigo.db;Foreign Keys=True mặc định; preview dùng Data Source=D:\IchigoPrinting\integration-GD5-06-07.runtime\fresh.db;Foreign Keys=True. |
| 6 | File cấu hình | src/IchigoPrinting/appsettings.json:2–4; biến môi trường ConnectionStrings__IchigoPrinting có thể ghi đè. |
| 7 | Đăng ký UseSqlite | src/IchigoPrinting/Program.cs:45–46, AddDbContext đọc GetConnectionString. |
| 8 | DbContext | src/IchigoPrinting/Data/AppDbContext.cs:8–31; cấu hình Chat ở dòng 58, V22 ở cùng file. |
| 9 | AccountController | src/IchigoPrinting/Controllers/AccountController.cs:8 (Login:14, Register:46) xử lý đăng nhập/đăng ký Identity; Areas/Customer/Controllers/AccountController.cs:13 xử lý hồ sơ Customer. |
| 10 | Identity tables | AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins, AspNetUserTokens; DBML docs/DATABASE_ERD.dbml. |
| 11 | Cart | src/IchigoPrinting/Controllers/CartController.cs:15 và Services/CartService.cs:12; đều lọc CartItem theo UserId của Customer. |
| 12 | CartItems | DbSet tại AppDbContext.cs:17; schema/ràng buộc tại Data/V22ModelConfiguration.cs:105 trở đi. |
| 13 | Checkout canonical | src/IchigoPrinting/Areas/Customer/Controllers/CheckoutController.cs:11–12; GET Index:14, POST Submit:31, GET Success:56, POST EstimateShipping:65. Root Controllers/CheckoutController.cs chỉ redirect GET. |
| 14 | OrderService | src/IchigoPrinting/Services/OrderService.cs:22; validate, fingerprint/token, server pricing, file/hash, region/fee. |
| 15 | Orders/OrderItems | AppDbContext.cs:18–19; ba checkout snapshot ở Models/Order.cs và migration 20261208071142_AddCheckoutSnapshots. |
| 16 | Revision/file/history | AppDbContext.cs:20–21,29; OrderService.cs:65–172 tạo V01, DesignFiles và OrderStatusHistory. |
| 17 | ShippingFees | AppDbContext.cs:25; fee active do OrderService/ShippingRegionResolver đọc, preview LOCAL_DEMO là dữ liệu thử. |
| 18 | File thiết kế vật lý | Services/DesignStorage.cs:13–15: DesignStorage:Root hoặc ContentRoot/App_Data/CustomerDesignFiles, ngoài wwwroot. Preview: D:\IchigoPrinting\integration-GD5-06-07.runtime\uploads. |
| 19 | Transaction Checkout | Services/OrderService.cs:65 bắt đầu transaction; dòng 172 xóa CartItems sau khi ghi Order/Items/Revision/DesignFiles/History, rồi commit. DB và file vật lý phải sao lưu cùng nhau. |
| 20 | Migration history | Bảng __EFMigrationsHistory: InitialCreate; AddProductOptionPromotions; AddCheckoutSnapshots; AddLiveChat; AddChatMessageImages; AddChatProductOptionContext. File migration trong src/IchigoPrinting/Data/Migrations/. |
| 21 | DB Browser for SQLite | Đóng preview hoặc tạo bản sao nhất quán trước khi xem; File > Open Database, chọn fresh.db; Browse Data xem bảng, Execute SQL chạy PRAGMA foreign_key_check và PRAGMA quick_check. Tránh sửa DB đang chạy. |
| 22 | Máy thành viên khác | Clone/checkout code, cài .NET SDK đúng phiên bản, đặt connection string tới DB riêng bằng env, tạo thư mục upload riêng, chạy dotnet ef database update trên DB riêng, seed demo chỉ khi cần, chạy ứng dụng từ src/IchigoPrinting. Không copy absolute path của máy này. |
| 23 | Xác định DB đang kết nối | Xem effective ConnectionStrings__IchigoPrinting/appsettings và working directory của process; trong DB Browser kiểm __EFMigrationsHistory và một OrderCode vừa tạo trên preview. Đừng kết luận từ tên ichigo.db đơn thuần. |
| 24 | Phân biệt DB | Ứng dụng mặc định: appsettings Data Source=ichigo.db theo cwd; test project: SQLite in-memory hoặc fixture riêng; preview tích hợp: fresh.db tại runtime cô lập. main-history.db và feature-history.db là bản sao để thử migration, không dùng làm preview. |

## Chạy lại preview cô lập

Từ D:\IchigoPrinting\integration-GD5-06-07, trước hết build ứng dụng nếu mã đã đổi. Sau đó mở PowerShell trong src/IchigoPrinting, đặt ASPNETCORE_ENVIRONMENT=Development, ConnectionStrings__IchigoPrinting tới fresh.db, DesignStorage__Root tới uploads, Shipping__AddressRules__0__Code=LOCAL_DEMO, Shipping__AddressRules__0__Locality=Quận 1, Shipping__AddressRules__0__Clues__0=quan 1; chạy bin/Release/net10.0/IchigoPrinting.exe --urls http://127.0.0.1:5297. Port phải trống. Fee LOCAL_DEMO 20.000đ có trong DB preview; đây không phải policy production. Demo user được tạo bởi --seed-demo trên DB thử, hoặc đăng ký Customer mới qua /Account/Register rồi đăng nhập tại /Account/Login. Không chia sẻ mật khẩu/DB trong Git.

## Trách nhiệm khi triển khai nhóm

Backup DB SQLite nhất quán, thư mục DesignStorage và DataProtectionKeys. Migration AddCheckoutSnapshots có SQLite table rebuild cần thử trên bản sao staging và đối chiếu dữ liệu trước/sau. Nhóm cần chốt AddressRules, ShippingFees production, retention file, review/Quote mới và PR target. Chưa áp migration lên DB dùng chung.


### Cập nhật Prompt 06.3
Preview 5297 dùng `fresh.db` và `uploads` như trước. `src/IchigoPrinting/appsettings.Development.json` chứa 22 AddressRules, đều map `HCMC_PREVIEW`. Trong `fresh.db` có một ShippingFees active mới `HCMC_PREVIEW`/20.000đ; backup nhất quán trước chỉnh tại `D:\IchigoPrinting\integration-GD5-06-07.runtime\fresh-before-063.db`. Không đặt `Shipping__AddressRules__0__*` khi khởi động preview mới vì biến môi trường cũ sẽ ghi đè rule số 0. `appsettings.json` production không có mapping. Cần nhóm duyệt địa phương→vùng và phí thật trước production; migration trên DB nhóm vẫn chưa chạy.
