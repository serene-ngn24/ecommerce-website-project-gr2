# AGENTS.md — Ichigo Printing

## 1. Project Context

Ichigo Printing là website thương mại điện tử cung cấp dịch vụ đặt in K-pop goods theo thiết kế cá nhân hóa, hướng đến người hâm mộ K-pop, fanclub và fansite.

Hệ thống hoạt động theo mô hình Make-to-Order kết hợp Pre-order, hỗ trợ quy trình lựa chọn sản phẩm, tùy chỉnh quy cách, tải file thiết kế, gửi yêu cầu đặt in, kiểm duyệt, báo giá, thanh toán và theo dõi tiến độ đơn hàng.

AI đóng vai trò hỗ trợ phân tích, lập trình, sửa lỗi và kiểm thử. Các thành viên trong nhóm chịu trách nhiệm kiểm tra, phê duyệt và giải thích sản phẩm cuối cùng.

## 2. Reference Documents

Trước khi thực hiện thay đổi, AI phải đọc các tài liệu liên quan:

- docs/REQUIREMENTS.md: Yêu cầu chức năng và phi chức năng.
- docs/ARCHITECTURE.md: Kiến trúc hệ thống khi được nhóm hoàn thiện và phê duyệt.
- docs/DATABASE_DESIGN.md: Thiết kế cơ sở dữ liệu.
- docs/DATABASE_ERD.dbml: Mô hình quan hệ dữ liệu.
- docs/business-workflow.md: Quy trình nghiệp vụ.
- docs/user-roles.md: Vai trò và quyền hạn người dùng.
- docs/ui-design.md: Quy chuẩn thiết kế giao diện.
- docs/mockup/: Mockup giao diện đã được nhóm phê duyệt.
- docs/PROJECT_PLAN.md: Kế hoạch và tiến độ thực hiện.
- docs/AI_USAGE_LOG.md: Nhật ký sử dụng AI.
- README.md: Thông tin dự án và hướng dẫn sử dụng.

Nếu tài liệu chưa tồn tại, chưa được phê duyệt hoặc có nội dung mâu thuẫn, AI phải báo cáo vấn đề và yêu cầu nhóm xác nhận trước khi đưa ra quyết định ảnh hưởng đến kiến trúc, dữ liệu hoặc nghiệp vụ.

Không tự tạo nội dung giả định rồi xem đó là yêu cầu chính thức của dự án.

## 3. Technology Stack

Sử dụng bộ công nghệ đã được nhóm xác định:

| Thành phần | Công nghệ |
|---|---|
| Frontend | HTML5, CSS3, JavaScript |
| Backend | C# và ASP.NET Core MVC |
| Runtime | .NET 10 LTS |
| ORM | Entity Framework Core |
| Database | SQLite |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-based Authorization |
| Development Environment | Visual Studio Code |
| AI Coding Assistant | OpenAI Codex |
| Version Control | Git và GitHub |

### Technology Rules

- Sử dụng ASP.NET Core MVC làm nền tảng phát triển ứng dụng.
- Sử dụng Entity Framework Core để truy xuất và quản lý dữ liệu SQLite.
- Sử dụng các package tương thích với .NET 10.
- Không tự ý thay đổi framework, ORM hoặc hệ quản trị cơ sở dữ liệu.
- Không bổ sung thư viện hoặc dependency không cần thiết.
- Không tự ý tích hợp dịch vụ bên ngoài yêu cầu chi phí hoặc thông tin xác thực.
- Kiểm tra tính tương thích trước khi cài đặt hoặc nâng cấp package.

## 4. Application Architecture

Dự án được tổ chức theo mô hình Model–View–Controller, kết hợp Service Layer để phân tách xử lý nghiệp vụ.

Cấu trúc thư mục hiện hành (tóm tắt):

    src/IchigoPrinting/
    ├── Areas/
    │   ├── Staff/
    │   └── Admin/
    ├── Controllers/
    ├── Models/
    ├── ViewModels/
    ├── Views/
    ├── Services/
    ├── Data/
    ├── wwwroot/
    │   ├── css/
    │   ├── js/
    │   └── images/
    ├── Program.cs
    └── appsettings.json

Chi tiết source hiện hành và giới hạn kiểm chứng được ghi trong ARCHITECTURE.md và TEST_RESULTS.md.

### Architecture Rules

- Controllers tiếp nhận request, điều phối xử lý và trả về response phù hợp.
- Models biểu diễn các thực thể dữ liệu.
- ViewModels cung cấp dữ liệu phù hợp cho từng giao diện và biểu mẫu.
- Views sử dụng Razor để hiển thị dữ liệu và giao diện.
- Services xử lý các quy tắc nghiệp vụ có liên quan.
- Data quản lý DbContext, cấu hình dữ liệu và các thành phần truy xuất dữ liệu.
- Entity Framework Core Migrations quản lý thay đổi cấu trúc cơ sở dữ liệu.
- wwwroot lưu trữ tài nguyên tĩnh công khai như CSS, JavaScript và hình ảnh sản phẩm.
- Areas phân tách các chức năng của Staff và Admin theo kiến trúc được duyệt.
- Không đặt toàn bộ logic nghiệp vụ trong Controller hoặc View.
- Không truy vấn trực tiếp cơ sở dữ liệu từ View.
- Sử dụng Dependency Injection để quản lý các thành phần phụ thuộc khi phù hợp.

## 5. Implementation Scope

Chỉ triển khai các chức năng đã được nhóm thống nhất trong REQUIREMENTS.md, bảng phạm vi chức năng và kế hoạch thực hiện hiện hành.

Phân biệt rõ bốn mức triển khai:

- Thực tế: Chức năng phải hoạt động với backend và cơ sở dữ liệu.
- Mô phỏng: Chức năng sử dụng quy trình mô phỏng được khai báo rõ ràng.
- Mở rộng nếu kịp: Chỉ triển khai khi được nhóm xác nhận.
- Ngoài đợt này: Không tự ý triển khai.

### Scope Rules

- Source có luồng VNPay/MoMo và luồng kiểm thử cô lập. Chỉ xác nhận thanh toán sandbox/production theo bằng chứng thực tế của từng môi trường; không dùng kết quả mô phỏng làm bằng chứng giao dịch thật.
- Giỏ hàng phải được quản lý bằng cơ sở dữ liệu thay vì chỉ sử dụng localStorage.
- Phí giao hàng hiện hành dùng GHN/cấu hình giao hàng và snapshot trong Order/Quote; dữ liệu demo chỉ phục vụ môi trường cô lập, không là chính sách phí production.
- Giá tham khảo được quản lý cùng sản phẩm và quy cách in.
- Mockup 2D thuộc phạm vi mở rộng và ưu tiên xử lý phía trình duyệt.
- Source đã có voucher và quản lý đợt pre-order; chỉ thay đổi quy tắc nghiệp vụ khi được nhóm thống nhất và kiểm thử tương ứng.
- Với F36/F37, đối chiếu source và quyết định nhóm trước khi thay đổi hoặc tuyên bố nghiệm thu; tài liệu yêu cầu lịch sử có thể chưa cập nhật theo implementation.
- Không tích hợp cổng thanh toán thật hoặc API của xưởng sản xuất khi chưa được phê duyệt.
- Sự tồn tại của một bảng trong DATABASE_DESIGN.md không đồng nghĩa với việc chức năng tương ứng phải được triển khai ngay.

Khi phạm vi chức năng thay đổi, AI phải tham chiếu quyết định mới nhất đã được nhóm xác nhận.

## 6. Coding Principles

- Giữ mã nguồn rõ ràng, dễ đọc, dễ kiểm tra và dễ bảo trì.
- Ưu tiên thay đổi nhỏ, có mục tiêu và có thể kiểm thử độc lập.
- Sử dụng tên class, method, property và biến có ý nghĩa rõ ràng.
- Tuân thủ quy ước đặt tên của C# và cấu trúc hiện có của dự án.
- Tái sử dụng các thành phần chung khi phù hợp.
- Hạn chế lặp lại logic nghiệp vụ tại nhiều vị trí.
- Không tạo kiến trúc phức tạp vượt quá nhu cầu của đồ án.
- Không viết lại các chức năng không liên quan đang hoạt động.
- Không tự ý xóa file, thư mục hoặc chức năng hiện có.
- Không vô hiệu hóa validation hoặc cơ chế bảo mật để xử lý lỗi tạm thời.
- Không che giấu lỗi bằng dữ liệu giả hoặc kết quả được viết cứng.
- Chỉ đánh dấu chức năng hoàn thành sau khi đã xác minh kết quả thực tế.

## 7. Database Rules

### 7.1. Database Design

- Tuân thủ DATABASE_DESIGN.md và các quyết định thiết kế đã được nhóm phê duyệt.
- Sử dụng AppDbContext và Entity Framework Core để quản lý dữ liệu.
- Không thay thế truy vấn database bằng hardcoded sample data trong Controller hoặc Service.
- Không tự ý thay đổi tên bảng, thuộc tính, kiểu dữ liệu hoặc quan hệ giữa các thực thể.
- Duy trì tính nhất quán giữa Models, DbContext, Migrations và tài liệu thiết kế.
- Bảo đảm các khóa chính, khóa ngoại, unique index và ràng buộc dữ liệu phù hợp với nghiệp vụ.
- Phân biệt dữ liệu bắt buộc và dữ liệu cho phép nhận NULL.
- Sử dụng transaction cho các thao tác nhiều bước cần bảo đảm tính toàn vẹn dữ liệu.

### 7.2. Migration

- Mọi thay đổi cấu trúc database phải được quản lý bằng EF Core Migrations.
- Kiểm tra migration trước khi áp dụng.
- Giải thích các bảng và thuộc tính bị ảnh hưởng.
- Không xóa migration đã được áp dụng hoặc chia sẻ khi chưa được nhóm cho phép.
- Không xóa, reset hoặc tạo lại database khi chưa có sự chấp thuận rõ ràng.
- Sao lưu dữ liệu trước các thay đổi có nguy cơ làm mất dữ liệu.
- Không sử dụng EnsureDeleted để tự động xóa database khi khởi động ứng dụng.

### 7.3. Seed Data

- Sử dụng dữ liệu mẫu đã được nhóm xác nhận.
- Ưu tiên tái sử dụng thông tin sản phẩm từ js/data/product.js.
- Dữ liệu mẫu phải phù hợp với danh mục, quy cách in và bảng phí giao hàng.
- Không tạo dữ liệu mẫu trùng lặp khi khởi động ứng dụng nhiều lần.
- Không ghi đè dữ liệu giao dịch đang tồn tại bằng seed data.
- Không sử dụng thông tin cá nhân thật khi chưa được cho phép.
- Không lưu mật khẩu dạng văn bản thuần trong mã nguồn.

### 7.4. Data Integrity

- Kiểm tra số lượng, quy cách, giá và các dữ liệu bắt buộc trước khi lưu.
- Không cho phép tạo bản ghi tham chiếu đến dữ liệu không tồn tại.
- Bảo toàn lịch sử đơn hàng, thiết kế, báo giá và thanh toán.
- Không làm thay đổi dữ liệu giao dịch lịch sử khi giá tham khảo hoặc thông tin sản phẩm thay đổi.
- Kiểm soát cập nhật đồng thời và gửi yêu cầu trùng lặp đối với các nghiệp vụ quan trọng theo thiết kế được duyệt.
- Chuẩn hóa dữ liệu ngày giờ và tiền tệ theo DATABASE_DESIGN.md.

## 8. Business Rules

### BR01 — Checkout và báo giá

- Checkout là bước gửi yêu cầu đặt in, không phải bước thanh toán ngay.
- Đơn phải được lưu vào database sau khi checkout hợp lệ.
- Nhân viên kiểm duyệt thiết kế và lập báo giá.
- Khách hàng phải xác nhận báo giá và thiết kế phù hợp trước khi thanh toán.

### BR02 — Giá và phí giao hàng

- Phân biệt giá tham khảo với báo giá chính thức.
- Tính tổng tiền phía server dựa trên dữ liệu hợp lệ.
- Không tin tưởng giá hoặc tổng tiền do trình duyệt gửi lên.
- Sử dụng bảng phí giao hàng phù hợp với khu vực.
- Không triển khai voucher nếu chức năng này nằm ngoài phạm vi hiện tại.
- Khi voucher được phê duyệt triển khai, phải kiểm tra đầy đủ điều kiện áp dụng.

### BR03 — Điều kiện sản xuất

Chỉ cho phép đơn chuyển sang bước sản xuất hoặc gom đơn khi đáp ứng các điều kiện nghiệp vụ:

- Thiết kế hiện tại đã được duyệt.
- Báo giá tương ứng đã được khách hàng xác nhận.
- Thanh toán đã được xác nhận thành công theo quy trình mô phỏng hoặc cơ chế được duyệt.

Không bỏ qua các điều kiện trên chỉ để hoàn thành luồng demo.

### BR04 — Thay đổi thiết kế

- Quản lý phiên bản file thiết kế và quy cách đặt in.
- Khi khách hàng thay đổi thiết kế hoặc quy cách, phải thực hiện kiểm tra và xác nhận lại theo nghiệp vụ.
- Không sử dụng nhầm phiên bản thiết kế cũ.
- Không tự ý sửa dữ liệu báo giá đã được xác nhận.
- Khi từ chối thiết kế, phải lưu lý do để khách hàng có thể điều chỉnh.

### BR05 — Cập nhật tiến độ

- Staff hoặc Admin cập nhật tiến độ theo quyền được cấp.
- Kiểm tra tính hợp lệ của việc chuyển đổi trạng thái.
- Lưu lịch sử thay đổi trạng thái đơn hàng.
- Không tự động xác nhận tiến độ từ xưởng khi chưa có tích hợp thực tế.
- Phân biệt thời gian giao hàng dự kiến và thời gian đã được xác nhận.

### BR06 — Hủy đơn

- Chỉ cho phép khách hàng hủy đơn chưa thanh toán khi đáp ứng điều kiện đã được nhóm thống nhất.
- Không mặc định cho phép hủy hoặc hoàn tiền sau khi đơn đã chuyển sang sản xuất.
- Lưu trạng thái, thời điểm và lý do hủy theo thiết kế dữ liệu.

### BR07 — Phân quyền

- Khách hàng chỉ được truy cập dữ liệu thuộc tài khoản của mình.
- Nhân viên chỉ được thực hiện nghiệp vụ trong phạm vi quyền được cấp.
- Quản trị viên quản lý hệ thống theo quyền đã được xác định.
- Không cho phép người dùng tự thay đổi vai trò hoặc nâng quyền trái phép.

## 9. Authentication, Authorization and Security

### 9.1. Authentication

- Sử dụng ASP.NET Core Identity để quản lý tài khoản.
- Không tự xây dựng cơ chế lưu mật khẩu dạng văn bản thuần.
- Không tiết lộ mật khẩu, password hash hoặc thông tin xác thực trong giao diện và log.
- Khách hàng đăng ký thông thường chỉ được cấp vai trò Customer.
- Việc cấp quyền Staff và Admin phải tuân thủ quy trình quản trị.

### 9.2. Authorization

Sử dụng các vai trò:

- Customer: Khách hàng.
- Staff: Nhân viên xử lý đơn.
- Admin: Quản trị viên.

Khách chưa đăng nhập được truy cập các chức năng công khai mà không cần một role riêng.

- Kiểm tra quyền truy cập tại phía server.
- Sử dụng cơ chế Authorization phù hợp của ASP.NET Core.
- Kiểm tra quyền sở hữu đơn hàng, giỏ hàng và file thiết kế.
- Không xem việc ẩn nút hoặc menu trên giao diện là biện pháp phân quyền đầy đủ.
- Ngăn người dùng truy cập trực tiếp URL hoặc ID của tài nguyên không thuộc quyền hạn.

### 9.3. Input Validation

- Kiểm tra dữ liệu đầu vào tại phía server.
- Client-side validation chỉ hỗ trợ trải nghiệm người dùng, không thay thế server-side validation.
- Sử dụng Data Annotations, ViewModels và kiểm tra nghiệp vụ khi phù hợp.
- Không lưu dữ liệu khi ModelState hoặc điều kiện nghiệp vụ không hợp lệ.
- Sử dụng thông báo lỗi rõ ràng và phù hợp với người dùng.
- Kiểm soát các nguy cơ overposting, SQL injection, XSS và CSRF.
- Không sử dụng GET cho các thao tác làm thay đổi dữ liệu.
- Sử dụng Anti-forgery Token cho các request thay đổi dữ liệu cần bảo vệ.

### 9.4. File Upload

- Kiểm tra định dạng, dung lượng và nội dung file thiết kế tại phía server.
- Không chỉ dựa vào phần mở rộng hoặc Content-Type do trình duyệt cung cấp.
- Không sử dụng trực tiếp tên file của người dùng làm đường dẫn lưu trữ.
- Ngăn path traversal và tải lên file thực thi không hợp lệ.
- File thiết kế riêng tư phải được lưu trữ và truy cập thông qua cơ chế kiểm tra quyền phù hợp.
- Không công khai file thiết kế riêng tư trong wwwroot.
- Không xóa file vật lý nếu vẫn còn bản ghi hợp lệ tham chiếu đến file đó.

### 9.5. Sensitive Information

- Không đưa mật khẩu, API key, token hoặc thông tin xác thực vào repository.
- Sử dụng biến môi trường hoặc User Secrets cho thông tin nhạy cảm khi phù hợp.
- Không commit dữ liệu cá nhân hoặc file database chứa thông tin nhạy cảm.
- Không ghi thông tin nhạy cảm vào log.
- Không tự ý vô hiệu hóa các cơ chế bảo mật của ứng dụng hoặc môi trường phát triển.

## 10. UI/UX Guidelines

Giữ nhận diện thương hiệu hiện có của Ichigo Printing.

### Design System

| Thành phần | Giá trị |
|---|---|
| Primary Color | #991F37 |
| Primary Dark | #7A1829 |
| Primary Light | #B8324D |
| Primary Soft | #F8E9EC |
| Background | #FFFFFF |
| Alternative Background | #FAF6F6 |
| Main Text | #2A1E21 |
| Secondary Text | #6B5A5E |
| Border | #E8DEE0 |
| Success | #2E7D4F |
| Warning | #C9821A |
| Danger | #C62828 |
| Font Family | Roboto |

### UI Rules

- Tuân thủ mockup và giao diện đã được nhóm phê duyệt.
- Tái sử dụng header, footer, layout, button, form và các thành phần chung.
- Sử dụng Razor Layout và Partial View khi phù hợp.
- Duy trì bố cục rõ ràng, dễ đọc và nhất quán.
- Hỗ trợ responsive trên các kích thước màn hình phù hợp.
- Cung cấp trạng thái trống, thông báo lỗi và phản hồi thao tác cần thiết.
- Không tự ý thay đổi logo hoặc nhận diện thương hiệu.
- Giữ nguyên ecommerce-project/ làm bản giao diện HTML tham chiếu.
- Không xóa giao diện HTML mẫu sau khi chuyển sang MVC.
- Chuyển đổi giao diện mẫu thành Razor Views và kết nối với dữ liệu, nghiệp vụ thực tế.
- Không sử dụng giao diện tĩnh hoặc mockup để thay thế chức năng backend.

## 11. AI Development Workflow

### Before Implementation

Trước khi thay đổi mã nguồn:

1. Đọc AGENTS.md và các tài liệu liên quan.
2. Xác định mã công việc và chức năng cần triển khai.
3. Kiểm tra cấu trúc dự án và trạng thái mã nguồn hiện tại.
4. Phân tích yêu cầu, phụ thuộc và các rủi ro có thể xảy ra.
5. Đề xuất phương án thực hiện.
6. Nêu các file dự kiến tạo hoặc chỉnh sửa.
7. Chờ nhóm xác nhận phương án trước khi thực hiện.

### During Implementation

- Chỉ thực hiện phạm vi công việc đã được xác nhận.
- Ưu tiên từng chức năng hoặc nhóm thay đổi nhỏ.
- Không tự mở rộng yêu cầu.
- Không ghi đè các thay đổi đang được thành viên khác thực hiện.
- Khi phát hiện mâu thuẫn về nghiệp vụ hoặc kiến trúc, dừng phần thay đổi liên quan và báo cáo.
- Khi phát hiện lỗi ngoài phạm vi, ghi nhận và đề xuất xử lý riêng.
- Không tự ý áp dụng thao tác phá hủy dữ liệu hoặc thay đổi kiến trúc lớn.

### After Implementation

Sau khi thay đổi mã nguồn:

1. Kiểm tra lại các thay đổi.
2. Chạy build và các kiểm thử liên quan.
3. Sửa lỗi phát sinh thuộc phạm vi công việc.
4. Báo cáo các file đã thay đổi.
5. Giải thích cách hoạt động của chức năng.
6. Cung cấp hướng dẫn chạy và kiểm thử.
7. Ghi nhận các vấn đề và giới hạn còn tồn tại.
8. Không tự đánh dấu hoàn thành nếu chưa đáp ứng tiêu chí nghiệm thu.

## 12. Build and Testing Rules

Mọi thay đổi mã nguồn phải được kiểm tra ở ba mức phù hợp với chức năng.

### Level 1 — Technical Testing

- Kiểm tra phiên bản SDK và package liên quan.
- Kiểm tra khả năng restore và build dự án.
- Kiểm tra khả năng khởi động ứng dụng.
- Kiểm tra kết nối cơ sở dữ liệu.
- Kiểm tra lỗi phát sinh trong quá trình thực thi.

Các lệnh tham khảo:

    dotnet restore
    dotnet build
    dotnet run
    dotnet test

Thực hiện tại thư mục dự án hoặc solution phù hợp. Chỉ chạy dotnet test khi có dự án kiểm thử tương ứng.

### Level 2 — Functional Testing

- Kiểm tra dữ liệu đầu vào hợp lệ.
- Kiểm tra dữ liệu đầu vào không hợp lệ.
- Kiểm tra các trường hợp thiếu dữ liệu.
- Kiểm tra thao tác thêm, sửa, xóa và truy vấn khi phù hợp.
- Kiểm tra dữ liệu được lưu và hiển thị chính xác.
- Kiểm tra thông báo thành công và thông báo lỗi.

### Level 3 — Business and UX Testing

- Kiểm tra quy trình nghiệp vụ từ đầu đến cuối.
- Kiểm tra quyền truy cập theo từng vai trò.
- Kiểm tra tính nhất quán giữa giao diện, backend và database.
- Kiểm tra các trường hợp gửi yêu cầu trùng lặp.
- Kiểm tra việc chuyển đổi trạng thái hợp lệ và không hợp lệ.
- Kiểm tra khả năng sử dụng và responsive trên trình duyệt.
- Thực hiện regression testing đối với các chức năng liên quan.

### Testing Evidence

- Build thành công không đồng nghĩa với chức năng hoạt động đúng.
- Chỉ ghi nhận PASS khi có kết quả kiểm thử thực tế.
- Phân biệt PASS, FAIL và NOT TESTED.
- Nếu không thể thực hiện kiểm thử, phải ghi rõ lý do.
- Không tạo ảnh chụp màn hình, log hoặc kết quả kiểm thử giả.
- Không sử dụng mockup làm bằng chứng chức năng đã hoạt động.
- Sinh viên phải tự kiểm tra trên trình duyệt và xác minh các kết quả quan trọng.

## 13. Git and Team Collaboration

- Tuân thủ repository và quy trình Git đã được nhóm thống nhất.
- Làm việc đúng branch và phạm vi công việc được phân công.
- Kiểm tra git status và git diff trước khi thực hiện các thay đổi quan trọng.
- Không tự ý ghi đè hoặc hoàn tác thay đổi của thành viên khác.
- Không sử dụng git reset --hard, force push hoặc thao tác xóa branch khi chưa được phép.
- Không tự ý commit, push hoặc merge khi chưa được thành viên phụ trách cho phép.
- Commit message phải mô tả rõ nội dung thay đổi.
- Kiểm tra build và chức năng liên quan sau khi tích hợp.
- Không sử dụng chung một file SQLite đang hoạt động để nhiều thành viên ghi dữ liệu đồng thời qua thư mục đồng bộ.
- Bảo vệ dữ liệu hiện có và duy trì khả năng khôi phục khi xảy ra sự cố.

## 14. Reporting and AI Usage

Sau mỗi nhiệm vụ, báo cáo kết quả theo cấu trúc:

1. Mã công việc và mục tiêu.
2. Yêu cầu đã thực hiện.
3. Danh sách file tạo mới hoặc chỉnh sửa.
4. Giải thích các thay đổi kỹ thuật và nghiệp vụ.
5. Lệnh đã thực hiện.
6. Kết quả build.
7. Kết quả kiểm thử.
8. Minh chứng thực tế nếu có.
9. Các lỗi, giới hạn và công việc chưa hoàn thành.
10. Những nội dung cần nhóm xác nhận.

### AI Usage Rules

- Khai báo trung thực việc sử dụng AI theo quy định của giảng viên.
- Lưu prompt, output quan trọng và các quyết định của nhóm vào AI_USAGE_LOG.md.
- Phân biệt nội dung AI đề xuất với nội dung đã được sinh viên kiểm tra và phê duyệt.
- Không giả mạo kết quả triển khai, kiểm thử hoặc đóng góp của thành viên.
- Không sử dụng dữ liệu giả như dữ liệu kinh doanh thực tế.
- Dữ liệu mô phỏng phải được ghi chú rõ ràng.
- Sinh viên phải hiểu, kiểm tra và giải thích được mã nguồn do AI hỗ trợ tạo ra.
- Không sử dụng AI thay thế các quyết định nghiệp vụ và thiết kế quan trọng của nhóm.

## 15. Definition of Done

Một công việc chỉ được xem là hoàn thành khi đáp ứng các điều kiện phù hợp với loại công việc:

- Đúng phạm vi và yêu cầu đã được phê duyệt.
- Tuân thủ kiến trúc và quy tắc của dự án.
- Không làm ảnh hưởng đến các chức năng đang hoạt động.
- Mã nguồn build thành công nếu công việc có thay đổi mã nguồn.
- Các trường hợp kiểm thử liên quan đã được thực hiện.
- Dữ liệu và quy trình nghiệp vụ hoạt động đúng.
- Không có lỗi nghiêm trọng chưa được xử lý.
- Có minh chứng và hướng dẫn kiểm tra khi cần thiết.
- Thành viên phụ trách hiểu và giải thích được kết quả.
- Được nhóm xác nhận trước khi cập nhật trạng thái hoàn thành.

Đối với nhiệm vụ chỉ liên quan đến tài liệu hoặc thiết kế, kiểm tra tính đầy đủ, nhất quán và khả năng sử dụng của sản phẩm bàn giao; không yêu cầu build ứng dụng nếu không thay đổi mã nguồn.

## 16. Communication

- Sử dụng tiếng Việt khi trao đổi, giải thích và báo cáo cho nhóm.
- Sử dụng tên class, method, property và thuật ngữ kỹ thuật phù hợp bằng tiếng Anh.
- Trình bày rõ ràng, có căn cứ và không khẳng định những nội dung chưa được xác minh.
- Khi yêu cầu chưa rõ, phải nêu vấn đề và yêu cầu nhóm xác nhận.
- Khi có nhiều phương án, giải thích ưu điểm, hạn chế và ảnh hưởng của từng phương án.
- Ưu tiên giải pháp đơn giản, khả thi và phù hợp với năng lực của sinh viên.
- Không tự ý thay đổi quyết định đã được nhóm phê duyệt.

---

AI hỗ trợ quá trình phát triển, nhưng sinh viên phải hiểu, kiểm tra, điều chỉnh và chịu trách nhiệm về sản phẩm cuối cùng.
