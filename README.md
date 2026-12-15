# Ichigo Printing

Ichigo Printing là ứng dụng đặt in hàng lưu niệm K-pop theo thiết kế cá nhân, kết hợp mô hình Make-to-Order và Pre-order. Repository chứa ứng dụng ASP.NET Core MVC hiện hành và giao diện HTML/CSS/JavaScript từ giai đoạn đầu để đối chiếu, minh chứng và phục vụ các route prototype.

## Phạm vi và vai trò

- **Guest:** xem catalog, bài viết, thông tin công khai; đăng ký và đăng nhập.
- **Customer:** quản lý tài khoản, địa chỉ, giỏ hàng, file thiết kế, yêu cầu đặt in, báo giá, thanh toán, theo dõi đơn và đánh giá theo quyền sở hữu.
- **Staff:** xử lý những nghiệp vụ được phân quyền, gồm báo giá và tiến độ đơn hàng. Quyền Staff phụ thuộc từng endpoint, không mặc nhiên có toàn bộ quyền Admin.
- **Admin:** quản lý catalog, người dùng, voucher, cấu hình giao hàng, một số quy trình đơn hàng và báo cáo.

Ứng dụng có checkout tạo yêu cầu đặt in trước thanh toán; báo giá và phí vận chuyển được lưu snapshot theo từng bước. Source có tích hợp GHN và VNPay, cùng thông báo đơn hàng và email. Khả năng chạy với dịch vụ ngoài phụ thuộc cấu hình và môi trường; kết quả build hoặc kiểm thử cô lập không thay thế nghiệm thu sandbox/production. Xem [yêu cầu](docs/REQUIREMENTS.md), [quy trình](docs/business-workflow.md) và [vai trò](docs/user-roles.md).

## Công nghệ và cấu trúc

Ứng dụng dùng .NET 10, ASP.NET Core MVC/Razor, C#, EF Core/SQLite và ASP.NET Core Identity. `src/IchigoPrinting/` chứa Controllers, Areas, Views, ViewModels, Services, Data, migrations và `wwwroot`; `tests/` chứa các chương trình kiểm tra. `docs/` chứa thiết kế, test và minh chứng. `ecommerce-project/`, `css/`, `js/` và `images/` là baseline HTML/CSS/JS; chúng vẫn liên quan đến prototype và minh chứng. Đọc [kiến trúc](docs/ARCHITECTURE.md) để biết ranh giới xử lý.

## Chạy local

Cần .NET SDK 10 và Git. Ví dụ từ thư mục gốc repository:

```powershell
git clone https://github.com/serene-ngn24/ecommerce-website-project-gr2.git
cd ecommerce-website-project-gr2
dotnet restore src/IchigoPrinting/IchigoPrinting.csproj
dotnet build src/IchigoPrinting/IchigoPrinting.csproj -c Release --no-restore
dotnet ef database update --project src/IchigoPrinting/IchigoPrinting.csproj --startup-project src/IchigoPrinting/IchigoPrinting.csproj
dotnet run --project src/IchigoPrinting/IchigoPrinting.csproj --launch-profile http
```

`Program.cs` đọc connection string `ConnectionStrings:IchigoPrinting` bằng `UseSqlite`. Thiết lập connection string tới **database local riêng** trước khi chạy migration; `appsettings.json` không phải nơi đặt secret. Có thể dùng user secrets hoặc biến môi trường `ConnectionStrings__IchigoPrinting`. Profile `http` trong `launchSettings.json` dùng `http://localhost:5074`; port thực tế có thể khác khi ghi đè cấu hình chạy. Không chạy migration trên database của người khác hoặc production chỉ theo hướng dẫn này.

### Dữ liệu và tài khoản demo

Sau khi migration đã áp dụng, chạy seed một lần (chỉ chạy được trong môi trường Development). Mật khẩu demo do người chạy tự đặt, nhập ẩn, không lưu vào repository:

```powershell
cd src/IchigoPrinting
$s = Read-Host "Mat khau demo" -AsSecureString
$env:DemoData__Password = [System.Net.NetworkCredential]::new("", $s).Password
$env:DemoData__CustomerEmail = "<email thật để nhận thư>"   # không bắt buộc
$env:DemoData__CustomerName = "<họ tên hiển thị>"            # không bắt buộc
dotnet run -- --seed-demo
```

Seed tạo catalog 8 sản phẩm, voucher, chương trình hỗ trợ phí giao hàng, vài đơn mẫu ở các bước chờ xác nhận báo giá, chờ thanh toán, đã thanh toán và các tài khoản sau. Tất cả dùng chung mật khẩu demo.

| Vai trò | Email đăng nhập | Dùng để |
|---|---|---|
| Customer | `customer@demo.ichigo.test` | Xem các đơn mẫu có sẵn (hộp thư không có thật) |
| Customer | Giá trị `DemoData__CustomerEmail` | Chạy luồng đặt in end-to-end và nhận đủ email; chỉ tạo khi đặt biến này |
| Staff | `staff@demo.ichigo.test` | Duyệt thiết kế, lập báo giá, đợt pre-order, giao hàng |
| Admin | `admin@demo.ichigo.test` | Catalog, voucher, cấu hình giao hàng, báo cáo |

Seed chạy lại được: không tạo trùng dữ liệu, khôi phục mật khẩu và mở khóa các tài khoản `@demo.ichigo.test`; tài khoản email thật chỉ được mở khóa, không bị đặt lại mật khẩu. Command `--reset-demo-password <email>` cũng chỉ dành cho Development. Không dùng tài khoản hay mật khẩu demo cho production.

File thiết kế mẫu để tải lên khi test nằm ở [`docs/demo-designs/`](docs/demo-designs): slogan 20 × 60 cm, photocard 55 × 85 mm hai mặt, móc khóa 5 cm, huy hiệu 58 mm, postcard A6 (JPG). `file-gia-mao.png` là file văn bản đổi đuôi, dùng để kiểm tra hệ thống từ chối file sai chữ ký.

### Dịch vụ ngoài

`Ghn`, `VnPay` và email được đọc từ configuration/DI trong `Program.cs`; thông số thật phải lấy từ môi trường tương ứng và lưu ngoài Git. Đặt bằng biến môi trường trong cửa sổ PowerShell chạy app; khóa bí mật nhập ẩn như mật khẩu demo ở trên. VNPay Sandbox: `VnPay__Enabled=true`, `VnPay__TmnCode`, `VnPay__HashSecret` (xem [VNPAY-SANDBOX](docs/VNPAY-SANDBOX.md)). Email: `Email__Host=smtp.gmail.com`, `Email__UserName` và `Email__From` là Gmail của cửa hàng, `Email__Password` là mật khẩu ứng dụng 16 ký tự của chính Gmail đó, cần bật xác minh 2 bước (xem [EMAIL](docs/EMAIL.md)). GHN: `Ghn__Token`, `Ghn__ShopId` (chỉ gồm chữ số). Thiếu nhóm nào thì chức năng đó tự tắt; riêng email khi thiếu `Email__Host` được ghi thành file `.eml` trong `App_Data/MailOutbox` thay vì gửi đi. Cước bay Hàn Quốc về Việt Nam dùng để gợi ý trên báo giá nằm ở `ImportFee:RatePerKg` trong `appsettings.json`. `appsettings.json` chỉ chứa giá trị công khai hoặc mặc định an toàn. Dùng tài khoản sandbox khi kiểm thử thanh toán/vận chuyển; không dùng khóa production cho preview. Các kiểm tra tự động trong repository dùng dữ liệu cô lập/fake, không thay thế xác nhận giao dịch thật. Đọc [kiến trúc](docs/ARCHITECTURE.md) và [kết quả test](docs/TEST_RESULTS.md) trước khi bật dịch vụ ngoài.

## Kiểm thử và tài liệu

```powershell
dotnet run --project tests/IchigoPrinting.CheckoutChecks/IchigoPrinting.CheckoutChecks.csproj -c Release
dotnet run --project tests/IchigoPrinting.CheckoutChecks/IchigoPrinting.CheckoutChecks.csproj -c Release -- --preview
dotnet run --project tests/IchigoPrinting.CartChecks/IchigoPrinting.CartChecks.csproj -c Release
```

Các chương trình kiểm tra tự tạo dữ liệu SQLite thử nghiệm; dùng đúng cấu hình cô lập theo [test plan](docs/TEST_PLAN.md). Kết quả theo commit, workspace và ngày ở [test results](docs/TEST_RESULTS.md). GD5-18, browser/mobile, cổng thanh toán thực tế và một số ca bảo mật cần đối chiếu minh chứng riêng; không suy ra hoàn thành toàn hệ thống từ số ca tự động đã pass.

- [Database Design](docs/DATABASE_DESIGN.md) · [DBML](docs/DATABASE_ERD.dbml) · [ERD PNG](docs/images/erd.png)
- [Project plan](docs/PROJECT_PLAN.md) · [Architecture](docs/ARCHITECTURE.md) · [Requirements](docs/REQUIREMENTS.md)
- [Test plan](docs/TEST_PLAN.md) · [Test results](docs/TEST_RESULTS.md) · [AI usage log](docs/AI_USAGE_LOG.md)

Nhóm thực hiện gồm bảy thành viên; phân công đã ghi trong [Project plan](docs/PROJECT_PLAN.md). Các tài liệu lịch sử phản ánh thời điểm viết và có thể khác với source mới nhất; dùng mục kiểm chứng gần nhất trong báo cáo test để xác định trạng thái nghiệm thu.

[Mục lục tài liệu](docs/README.md)
