# Kế hoạch kiểm thử Ichigo Printing (GD6-01)

**Nguyễn Văn Trường** phụ trách kiểm thử tích hợp và duyệt kỹ thuật.

Kế hoạch gồm 59 ca. TC-001 đến TC-047 kiểm tra các luồng MVC trên bản tích hợp. TC-048 đến TC-059 dành cho GD5-04 trên nhánh `feature/GD5-04-on-main` phát triển từ `7b549f1`. Khi đổi phiên bản, ghi lại mã commit và chạy lại các ca bị ảnh hưởng.

## 1. Giới thiệu

### 1.1. Mục đích

Mục tiêu là xác định điều kiện kiểm thử, người chịu trách nhiệm và tiêu chí chấp nhận từng luồng đặt in. Cột **Initial Status** mặc định là **Not Run** cho mỗi đợt mới. Các lần chạy thực tế được lưu theo phiên bản trong [kết quả kiểm thử](TEST_RESULTS.md).

### 1.2. Phạm vi và đối tượng sử dụng

Phạm vi gồm catalog, tài khoản, giỏ hàng, thiết kế, checkout, đơn hàng, báo giá, thanh toán mô phỏng, quản trị, đánh giá, chat và blog. Người phụ trách từng mô-đun chuẩn bị dữ liệu và sửa lỗi. PIC kiểm thử chịu trách nhiệm kiểm tra hành vi thực tế, đối chiếu bằng chứng và quyết định chạy lại.

### 1.3. Tài liệu tham chiếu

- `docs/REQUIREMENTS.md`, `docs/PROJECT_PLAN.md`, `docs/ARCHITECTURE.md`, `docs/DATABASE_DESIGN.md`, `docs/DATABASE_ERD.dbml`.
- `docs/business-workflow.md`, `docs/user-roles.md`, `docs/AGENTS.md`, `docs/CHANGELOG.md`, `docs/TEST_RESULTS.md`.
- `docs/GD5-06-CART.md`, `docs/GD5-07-CHECKOUT.md`, `docs/GD5-06-07-HANDOVER.md`, `docs/GD5-06-07-INTEGRATION-REPORT.md`.
- Source hiện hành dưới `src/IchigoPrinting` và hai runner kiểm tra dưới `tests/IchigoPrinting.CartChecks`, `tests/IchigoPrinting.CheckoutChecks`.

## 2. Tổng quan hệ thống

Ichigo Printing là website đặt in K-pop goods theo yêu cầu. Bản MVC dùng ASP.NET Core MVC trên .NET 10, C#, Entity Framework Core và SQLite; xử lý theo MVC kết hợp service layer, Razor Views và JavaScript. `Program.cs` cấu hình Identity cookie, role authorization, SQLite, static assets và SignalR cho chat. Các đối tượng gồm Guest, Customer, Staff và Admin; source hiện có đăng nhập/đăng ký, chức năng khách hàng và Admin, cùng Staff inbox riêng cho chat. Dữ liệu bền vững được truy cập qua `AppDbContext`; migration có trong `Data/Migrations`.

Checkout tạo yêu cầu đặt in; thanh toán có kết quả mô phỏng trong `Customer/OrdersController`, không kết nối ngân hàng/cổng thanh toán. File thiết kế đơn hàng được lưu qua `DesignStorage` bên ngoài `wwwroot` và tải qua endpoint có xác thực. Cấu hình phí ship có resolver khu vực; cần dùng database và cấu hình riêng cho kiểm thử, không dùng database người dùng.

## 3. Phạm vi kiểm thử

| Module | Tình trạng theo source | Phạm vi kế hoạch |
|---|---|---|
| Trang chủ, danh mục, catalog, tìm kiếm/lọc/sắp xếp, chi tiết | Đã có `HomeController`, `ProductsController`, `ProductCatalog`, Razor views và JS | Kiểm thử hành vi công khai và dữ liệu hiển thị |
| Đăng ký, đăng nhập, phân quyền | Đã có Identity, cookie, role, account controller | Kiểm thử tài khoản, role và truy cập trực tiếp |
| Hồ sơ khách hàng | Đã có overview, cập nhật thông tin và email; dữ liệu đọc theo user hiện tại | Kiểm thử hợp lệ, không hợp lệ và tách dữ liệu tài khoản |
| Giỏ hàng và file thiết kế | Đã có controller/service lưu giỏ trong SQLite; `DesignStorage` kiểm tra và lưu file riêng | Kiểm thử thêm/sửa/xóa, sở hữu giỏ, file và phiên bản |
| Checkout, phí giao hàng, yêu cầu đặt in | Đã có Customer checkout, kiểm tra giỏ/file/địa chỉ và tạo order | Kiểm thử tạo đơn, snapshot, lỗi dữ liệu và gửi lặp |
| Đơn hàng, báo giá, voucher, thanh toán, hủy | Đã có khách xem đơn/chi tiết, chấp nhận báo giá, áp dụng voucher, mô phỏng thanh toán và yêu cầu hủy | Kiểm thử quyền sở hữu, điều kiện nghiệp vụ, payment và trạng thái |
| Quản trị sản phẩm, danh mục, voucher, người dùng | Đã có các Admin controllers/views có role Admin | Kiểm thử CRUD hiện diện, xác thực dữ liệu và quyền |
| Đánh giá sản phẩm | Đã có `ProductReviews` và Customer submit | Kiểm thử điều kiện đơn đủ chuẩn, điểm và gửi trùng |
| Chat khách–Staff | Đã có controller/service/hub SignalR, inbox Staff và ảnh chat | Kiểm thử realtime, quyền, tách phiên và dữ liệu ảnh |
| Blog | Có controller/service và nội dung Markdown | Kiểm thử đọc bài và preview theo môi trường |
| Ichigo Studio và gửi lại thiết kế | Phần bổ sung trên nhánh GD5-04 | Chọn mẫu, xem trước 2D, gắn đúng file, cảnh báo độ nét và tạo phiên bản mới |

### 3.1. Chưa đưa vào test case chức năng

- **Staff xử lý đơn, duyệt thiết kế, lập/sửa báo giá và cập nhật trạng thái đơn:** `PROJECT_PLAN.md` ghi GD5-08 chưa làm; trong `Areas/Staff` hiện chỉ thấy `ChatInboxController`/view. Không có test case mô tả thao tác Staff trên đơn.
- **Dashboard thống kê:** GD5-11 được ghi chưa làm; không tìm thấy controller/view dashboard trong source.
- **Pre-order, gom đơn và xuất CSV:** GD5-12 ghi chưa làm; các model dữ liệu không đủ chứng minh có luồng quản trị hoạt động.
- **Thanh toán thật, API vận chuyển/xưởng, email F36, đặt lại F37:** không thấy tích hợp tương ứng; email và đặt lại còn được nêu là phát triển sau trong yêu cầu.

## 4. Ngoài phạm vi kiểm thử

- Cổng thanh toán ngân hàng thật, đối soát với nhà cung cấp, API giao vận hoặc xưởng Hàn Quốc.
- Dựng hình 3D, biên tập đồ họa chuyên nghiệp và xác nhận chất lượng bản in vật lý tại xưởng.
- Staff xử lý đơn, dashboard, vận hành pre-order và xuất CSV chưa có luồng ứng dụng tương ứng.
- Gửi email F36, lưu thiết kế/đặt lại F37; kiểm thử hiệu năng tải lớn, pentest chuyên sâu và nghiệm thu triển khai production.
- Các thao tác có thể phá hủy dữ liệu trên database thật. Mọi ca cần tạo/sửa dữ liệu phải chạy trên database và thư mục upload dùng riêng cho kiểm thử.

## 5. Chiến lược kiểm thử

- **Unit/logic:** kiểm tra các quy tắc service độc lập như tính giá, voucher, phí vùng, quyền sở hữu và chuyển trạng thái; hiện không thấy framework test chuyên dụng trong hai project kiểm tra.
- **Integration/database:** kiểm tra Controller–Service–EF Core–SQLite, migration trên database tạm, transaction, ràng buộc và dữ liệu snapshot. Hai project `CartChecks`/`CheckoutChecks` là console runner tham chiếu project ứng dụng, không khai báo package test framework; chỉ chạy theo quy trình nhóm xác nhận.
- **Functional/UI:** thao tác qua trình duyệt với MVC/Razor, gồm luồng thành công, lỗi validation, trạng thái trống và responsive.
- **Security:** thử trực tiếp URL/POST, cookie, role, anti-forgery, quyền sở hữu dữ liệu và file riêng tư. Đây là kiểm tra phù hợp phạm vi đồ án, không thay thế đánh giá an ninh độc lập.
- **Regression:** sau sửa lỗi, chạy lại các ca liên quan và luồng catalog → giỏ → checkout → đơn.
- **Cross-browser/responsive:** kiểm tra giao diện ở kích thước desktop và mobile; chỉ ghi nhận phiên bản trình duyệt thực tế trong kết quả, không giả định trình duyệt đã được chạy.

## 6. Môi trường kiểm thử

| Thành phần | Căn cứ/kế hoạch |
|---|---|
| Ứng dụng | `src/IchigoPrinting/IchigoPrinting.csproj`, target framework `net10.0` |
| ASP.NET Core / runtime | ASP.NET Core trên .NET 10; patch runtime cụ thể ghi theo máy chạy tại thời điểm thực hiện |
| ORM / database | EF Core SQLite; project pin `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15 và Identity EF Core 10.0.16 |
| Hệ điều hành | Máy phát triển hiện tại là Windows; ghi phiên bản Windows thực tế khi chạy đợt kiểm thử |
| IDE | VS Code được nêu trong `docs/AGENTS.md`; không bắt buộc chạy test bằng IDE |
| Trình duyệt | Dùng trình duyệt có sẵn trên máy QA; ghi tên và phiên bản thực tế vào kết quả, không ấn định phiên bản chưa được xác minh |
| Dữ liệu | SQLite riêng, tài khoản thử theo role, sản phẩm/quy cách/voucher/đơn mẫu xác định; không dùng DB chứa dữ liệu cá nhân thật |
| File riêng tư | Thư mục `DesignStorage` riêng cho môi trường thử; không đặt file test vào `wwwroot` |
| Runner | `tests/IchigoPrinting.CartChecks` và `tests/IchigoPrinting.CheckoutChecks` là project executable tham chiếu app; không coi là xUnit/NUnit hoặc khẳng định chúng đã chạy |

Trước khi chạy cần ghi commit SHA, cấu hình môi trường (Development/khác), connection string đã ẩn thông tin nhạy cảm, trạng thái migration và dữ liệu seed. Không ghi mật khẩu thật vào báo cáo.

## 7. Danh sách ca kiểm thử

**PIC** là người chủ trì ca kiểm thử trong đợt này. Văn Trường là Nguyễn Văn Trường. Với ca có AI hỗ trợ, PIC duyệt kịch bản, kiểm tra kết quả và xác nhận phần còn thiếu. Tên người hoặc công cụ thực sự chạy từng lượt được ghi ở `TEST_RESULTS.md`.

### 7.1. Trang chủ, catalog và chi tiết sản phẩm (TC-001–TC-005)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-001 | Văn Trường | Trang chủ | Hiển thị trang chủ | Ứng dụng và DB thử sẵn sàng | Mở `/`; kiểm tra nội dung, sản phẩm nổi bật, liên kết | Catalog seed | Trang trả nội dung; chỉ sản phẩm đủ điều kiện hiển thị được đưa vào danh sách | High | Functional/UI | Not Run |
| TC-002 | Văn Trường | Catalog | Tìm kiếm và lọc kết hợp | Có sản phẩm/quy cách seed đa dạng | Mở `/Products`; nhập từ khóa, danh mục, khoảng giá, kích thước/chất liệu; gửi GET | `Fabric`, mức giá hợp lệ, quy cách tồn tại | Kết quả khớp tiêu chí; tiêu chí quy cách phải cùng khớp một lựa chọn hợp lệ | High | Functional/Database | Not Run |
| TC-003 | Văn Trường | Catalog | Biên và đầu vào lọc không hợp lệ | DB thử có dữ liệu | Gửi khoảng giá đảo, âm, chữ, số mặt ngoài miền; thử từ khóa không có kết quả | `100000–50000`, `-1`, `abc`, `xyz` | Giá trị không hợp lệ bị validation/bỏ qua theo hành vi controller; không gây lỗi server; trường hợp không khớp hiển thị rỗng | Medium | Negative/Boundary | Not Run |
| TC-004 | Văn Trường | Catalog | Sắp xếp và đặt lại bộ lọc | Có ít nhất hai sản phẩm giá khác nhau | Chọn tăng dần, giảm dần; chọn Đặt lại | Thứ tự giá và tiêu chí tìm kiếm đã biết | Thứ tự phản ánh giá đang hiển thị; đặt lại trở về danh sách mặc định | Medium | Functional/UI | Not Run |
| TC-005 | Duy Anh | Chi tiết sản phẩm | Mở sản phẩm hợp lệ và slug không tồn tại | Catalog có sản phẩm active | Mở link chi tiết; sau đó mở slug không tồn tại hoặc sản phẩm không khả dụng | Slug hợp lệ/không hợp lệ | Trang hợp lệ có thông tin và quy cách tương ứng; slug không tồn tại trả Not Found | High | Functional/Negative | Not Run |

### 7.2. Tài khoản, xác thực và hồ sơ khách (TC-006–TC-012)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-006 | Gia Khang | Đăng ký | Tạo Customer hợp lệ | Email chưa tồn tại; Identity và DB hoạt động | Mở `/Account/Register`; điền form và gửi | Email hợp lệ, mật khẩu đạt policy, họ tên | Tài khoản được tạo trong Identity với role Customer; không được cấp Staff/Admin | High | Functional/Database | Not Run |
| TC-007 | Gia Khang | Đăng ký | Từ chối dữ liệu thiếu/trùng/sai định dạng | Có sẵn email thử đã đăng ký | Gửi form thiếu trường, email trùng, mật khẩu không hợp lệ | Email trùng/không hợp lệ, mật khẩu yếu | Không tạo thêm tài khoản; giao diện chỉ rõ validation phù hợp | High | Negative | Not Run |
| TC-008 | Gia Khang | Đăng nhập/đăng xuất | Đăng nhập đúng và kết thúc phiên | Customer thử đã tồn tại | Đăng nhập; mở trang cần quyền; đăng xuất; thử mở lại | Email/mật khẩu đúng | Phiên được tạo sau đăng nhập; cookie phiên kết thúc sau logout; trang riêng tư yêu cầu đăng nhập | High | Functional/Security | Not Run |
| TC-009 | Gia Khang | Đăng nhập | Từ chối thông tin sai | Tài khoản thử tồn tại | Nhập đúng email với mật khẩu sai; gửi form | Mật khẩu sai | Không cấp phiên xác thực; thông báo không tiết lộ bí mật tài khoản quá mức | High | Negative/Security | Not Run |
| TC-010 | Văn Trường | Phân quyền | Chặn Customer/Guest vào Admin và Staff inbox | Có account Customer và Admin/Staff thử | Mở trực tiếp `/Admin/Products`, `/Admin/Users`, `/Staff/ChatInbox` lần lượt bằng Guest/Customer | Cookie từng role | Guest bị chuyển đến đăng nhập; Customer không được đọc/chỉnh dữ liệu Admin hoặc Staff | High | Security/Authorization | Not Run |
| TC-011 | Văn Trường | Hồ sơ | Sửa họ tên và số điện thoại | Customer A đã đăng nhập | Mở `/Customer/Account/Profile`; lưu dữ liệu hợp lệ, rồi gửi số điện thoại sai | Họ tên mới; số hợp lệ rồi sai | Dữ liệu hợp lệ lưu và hiển thị lại; đầu vào sai bị từ chối; email không bị đổi qua form hồ sơ | Medium | Functional/Negative | Not Run |
| TC-012 | Văn Trường | Email tài khoản | Đổi email với xác nhận mật khẩu và kiểm tra trùng | Customer A và B có email riêng | Thử đổi bằng mật khẩu sai; thử email B; đổi sang email mới bằng mật khẩu đúng; đăng nhập lại | Email mới, email B, mật khẩu đúng/sai | Yêu cầu sai bị từ chối; đổi hợp lệ cập nhật email/username và phiên theo source; email trùng không được nhận | High | Functional/Security | Not Run |

### 7.3. Giỏ hàng và file thiết kế (TC-013–TC-019)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-013 | Vĩnh Trí | Giỏ hàng | Thêm một quy cách hợp lệ | Customer A đăng nhập; sản phẩm/quy cách đang hoạt động | Từ catalog/chi tiết thêm vào giỏ; mở `/Cart` | ProductOption ID hợp lệ, số lượng 1 | Dòng giỏ gắn với A được lưu trong SQLite và hiển thị đúng sản phẩm/quy cách | High | Integration/Database | Not Run |
| TC-014 | Vĩnh Trí | Giỏ hàng | Sửa số lượng hợp lệ và kiểm tra biên | Giỏ A có một dòng | Thay số lượng thành 2; thử 0, số âm, vượt giới hạn | `2`, `0`, `-1`, số lớn | Số hợp lệ được lưu; giá trị ngoài giới hạn bị từ chối hoặc giữ nguyên dữ liệu hợp lệ; tổng được tính lại phía server | High | Functional/Boundary | Not Run |
| TC-015 | Vĩnh Trí | Giỏ hàng | Xóa dòng và kiểm tra giỏ rỗng | Giỏ A có dòng test | Xóa dòng; mở lại trang giỏ/checkout | CartItem ID của A | Dòng bị xóa khỏi giỏ A; giao diện rỗng và checkout không tạo đơn từ giỏ rỗng | High | Functional/Database | Not Run |
| TC-016 | Văn Trường | Giỏ hàng | Ngăn truy cập/chỉnh giỏ tài khoản khác | A và B có phiên Customer riêng; B có dòng giỏ | Đăng nhập A, thử URL hoặc POST với CartItem ID của B | ID giỏ thuộc B | A không đọc, sửa hoặc xóa được dòng của B; dữ liệu B giữ nguyên | Critical | Security/Authorization | Not Run |
| TC-017 | Văn Trường | File thiết kế | Upload file hợp lệ và tải có quyền | Customer A; dòng giỏ phù hợp; storage riêng | Upload PNG/JPG/PDF theo từng loại; mở liên kết download được cấp quyền | File hợp lệ trong giới hạn `DesignStorage` | File được lưu ngoài `wwwroot`, metadata liên kết đúng dòng và tải được qua endpoint có kiểm tra quyền | High | Integration/Security | Not Run |
| TC-018 | Văn Trường | File thiết kế | Từ chối file giả, loại không hỗ trợ hoặc quá cỡ | Customer A có giỏ phù hợp | Upload file đổi đuôi giả, định dạng khác và file vượt giới hạn source | Nội dung giả `.jpg`, file không hỗ trợ, file quá cỡ | Server từ chối; không tạo metadata/file có thể sử dụng như file hợp lệ | High | Negative/Security | Not Run |
| TC-019 | Văn Trường | File thiết kế | Tách quyền tải file giữa hai Customer | A sở hữu file; B đăng nhập | B đoán/gửi ID file vào `/DesignFiles/Download/{id}` | ID file của A | B không lấy được nội dung file của A; request không làm lộ đường dẫn lưu vật lý | Critical | Security/Authorization | Not Run |

### 7.4. Checkout, đơn hàng, báo giá, voucher, thanh toán và hủy (TC-020–TC-029)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-020 | Văn Trường | Checkout | Tạo yêu cầu đặt in từ giỏ hợp lệ | Customer A có giỏ và file hợp lệ; vùng ship được cấu hình | Mở `/Customer/Checkout`; nhập người nhận/địa chỉ; gửi | Thông tin liên hệ, vùng hợp lệ, checkout token hiện hành | Tạo order và snapshot theo dữ liệu checkout; chuyển trang xác nhận thuộc A; chưa ghi nhận đã thanh toán | Critical | End-to-end/Database | Not Run |
| TC-021 | Văn Trường | Checkout | Từ chối checkout thiếu file hoặc giỏ rỗng | A có giỏ thiếu file; sau đó làm rỗng giỏ | Gửi checkout ở cả hai điều kiện | Thiếu design / 0 dòng | Không tạo order; hiển thị lỗi phù hợp hoặc điều hướng khỏi checkout rỗng | High | Negative | Not Run |
| TC-022 | Vĩnh Trí | Checkout | Tính phí vùng và từ chối vùng không xác định | Có cấu hình vùng/phí thử | Gửi estimate với địa chỉ hợp lệ, không hợp lệ và thiếu dữ liệu | Mã/tên vùng hợp lệ và chuỗi không khớp | Phí trả về theo cấu hình server; vùng không xác định không tạo checkout hợp lệ | High | Integration/Boundary | Not Run |
| TC-023 | Văn Trường | Checkout | Phát hiện giỏ hoặc giá thay đổi sau preview | A mở checkout; thay đổi giá/quy cách/file hoặc giỏ trước khi submit | Gửi form dùng checkout token cũ | Token cũ, dòng hoặc giá đã thay đổi | Không tạo order theo dữ liệu stale; yêu cầu tải lại và xem preview mới | High | Integration/Concurrency | Not Run |
| TC-024 | Văn Trường | Đơn hàng | Chặn gửi checkout lặp cùng token | A có giỏ; gửi request hợp lệ một lần | Gửi lại cùng checkout token/idempotency trong điều kiện mô phỏng retry | Cùng payload/token | Chỉ có một order logic; phản hồi retry trỏ đến đơn đã tạo nếu source hỗ trợ; không nhân đôi dòng đơn | High | Integration/Idempotency | Not Run |
| TC-025 | Văn Trường | Đơn hàng | Danh sách và chi tiết chỉ hiện đơn của chủ sở hữu | A và B đều có order | Mở danh sách/chi tiết A; sau đó A thử ID đơn B | ID order của A và B | A thấy đơn A; truy cập ID của B trả Not Found hoặc bị từ chối, không lộ dữ liệu B | Critical | Security/Authorization | Not Run |
| TC-026 | Văn Trường | Báo giá | Chấp nhận báo giá hợp lệ; từ chối báo giá stale | A có quote Sent và quote hết hạn/thay thế | Gửi AcceptQuote với từng quote | Quote Sent hợp lệ; quote Expired/Superseded | Quote hợp lệ được chấp nhận và đơn đủ điều kiện thanh toán; quote cũ bị từ chối/conflict, không đổi trạng thái ngoài quy tắc | Critical | Functional/State | Not Run |
| TC-027 | Văn Trường | Voucher | Áp/gỡ voucher và kiểm tra điều kiện | A có quote đang chờ; có mã hợp lệ, không tồn tại, hết hạn hoặc không đủ đơn tối thiểu | Áp từng mã, kiểm tra tổng; gỡ mã | Mã hợp lệ/không hợp lệ; ngưỡng đơn | Mã hợp lệ tính lại giảm giá ở server; mã không đạt điều kiện không được áp; gỡ mã trả tổng về giá không voucher | High | Functional/Boundary | Not Run |
| TC-028 | Văn Trường | Thanh toán mô phỏng | Ghi nhận kết quả mô phỏng thành công/thất bại | A có quote đã chấp nhận, chưa có kết quả payment | Mở Pay; chọn outcome mô phỏng; gửi form có anti-forgery | Success và Failure/Cancelled | Thành công cập nhật giao dịch/đơn theo source; thất bại/hủy không đánh dấu Paid; UI nêu rõ không phải giao dịch thật | Critical | Functional/Integration | Not Run |
| TC-029 | Văn Trường | Hủy đơn | Áp dụng quy tắc hủy bảo thủ | A có các đơn chưa thanh toán ở trạng thái thử khác nhau; payment không còn Pending | Thử hủy đơn chưa sản xuất/no payment pending; thử đơn đã thanh toán/sản xuất; thử còn Payment Pending; thử đơn B | Lý do rỗng/hợp lệ/quá 500 ký tự; trạng thái/payment tương ứng | Chỉ hủy nếu chưa thanh toán, chưa sản xuất và payment cũ Failed/Cancelled/Expired hoặc chưa tồn tại; từ chối Pending, Paid, sản xuất và đơn không thuộc A; lưu lý do theo khả năng source | Critical | Security/Business Rule | Not Run |

### 7.5. Quản trị sản phẩm, danh mục, voucher và người dùng (TC-030–TC-036)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-030 | Văn Trường | Admin catalog | Chặn người không phải Admin và POST thiếu token | Có Guest, Customer, Staff và Admin | Truy cập `/Admin/Products`; thử POST sửa bằng role không đủ; Admin POST thiếu anti-forgery | Cookie từng role, request không token | Chỉ Admin đọc/thay đổi; POST thiếu token bị từ chối theo middleware/controller | Critical | Security | Not Run |
| TC-031 | Văn Trường | Sản phẩm | Tạo/sửa sản phẩm và kiểm tra validation ảnh | Admin đăng nhập; category hợp lệ | Tạo sản phẩm với ảnh hợp lệ; sửa tên; thử file giả ảnh/thiếu trường | Tên hợp lệ, JPG/PNG thật và file HTML đổi đuôi | Dữ liệu hợp lệ lưu; file/field không hợp lệ bị từ chối; catalog khách phản ánh dữ liệu active | High | Functional/Negative | Not Run |
| TC-032 | Văn Trường | Quy cách sản phẩm | Tạo/sửa quy cách và giá | Admin; sản phẩm tồn tại | Thêm option, sửa giá; thử giá âm, tổ hợp trùng, ID option không thuộc sản phẩm | Kích thước/chất liệu/mặt in, giá dương và dữ liệu sai | Dữ liệu hợp lệ được lưu; trường hợp sai/trùng hoặc sai quan hệ bị từ chối | High | Functional/Database | Not Run |
| TC-033 | Văn Trường | Danh mục | Tạo/sửa/ẩn danh mục và xử lý slug trùng | Admin; DB thử | Tạo hai danh mục tên tạo slug trùng; sửa/ẩn danh mục hợp lệ | Tên mới/trùng, trạng thái active | Slug trùng không tạo bản ghi; danh mục hợp lệ được lưu; trạng thái hiển thị phản ánh ở catalog | Medium | Functional/Negative | Not Run |
| TC-034 | Văn Trường | Xóa danh mục | Bảo vệ danh mục còn sản phẩm | Có danh mục rỗng và danh mục đang được tham chiếu | Gửi yêu cầu xóa từng danh mục | ID danh mục rỗng/đang dùng | Danh mục đang được dùng không bị xóa; danh mục rỗng xử lý theo quy tắc controller và quan hệ DB | Medium | Database/Boundary | Not Run |
| TC-035 | Văn Trường | Voucher Admin | Tạo/sửa mã voucher và validation giới hạn | Admin; DB thử | Tạo voucher hợp lệ; thử code trùng, ngày đảo, giá trị giảm/ngưỡng/giới hạn ngoài miền | Code mới/trùng, thời gian và hạn mức | Mã hợp lệ lưu; vi phạm validation/unique bị từ chối; dữ liệu usage hiện theo truy vấn | High | Functional/Database | Not Run |
| TC-036 | Văn Trường | Quản lý người dùng | Đổi role và chặn nâng quyền/tự đổi quyền trái phép | Hai Admin trở lên và Customer thử | Customer thử POST UpdateRole; Admin đổi role user; Admin tự đổi role; thử hạ Admin cuối cùng | UserId, Customer/Staff/Admin | Chỉ Admin được quản lý; role phải thuộc tập cho phép; không tự đổi quyền hoặc hạ Admin cuối cùng; thay đổi hợp lệ có transaction | Critical | Security/Authorization | Not Run |

### 7.6. Đánh giá sản phẩm (TC-037–TC-039)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-037 | Văn Trường | Đánh giá | Customer đánh giá dòng hàng đủ điều kiện | A có dòng đơn của mình ở trạng thái đủ điều kiện theo `ProductReviews` và chưa review | Gửi form review với điểm hợp lệ | Điểm 1, 3 hoặc 5 và nội dung cho phép | Review được lưu một lần và hiển thị ở đúng sản phẩm | Medium | Functional/Database | Not Run |
| TC-038 | Văn Trường | Đánh giá | Chặn đánh giá đơn người khác/chưa đủ trạng thái | A và B có dòng đơn; A có dòng chưa đạt trạng thái đủ điều kiện | A gửi review cho dòng B và dòng chưa hoàn tất của A | ID dòng hàng không sở hữu/đang Shipping | Server từ chối; không phát sinh review tương ứng | High | Security/Business Rule | Not Run |
| TC-039 | Văn Trường | Đánh giá | Kiểm tra điểm ngoài miền và gửi trùng | Dòng đủ điều kiện chưa có review | Gửi điểm 0, 6; gửi lặp review cùng dòng | `0`, `6`, request trùng | Điểm sai không lưu; ràng buộc/service ngăn review trùng theo source | Medium | Negative/Boundary | Not Run |

### 7.7. Chat khách–Staff (TC-040–TC-044)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-040 | Văn Trường | Chat | Khách gửi tin và nhận phản hồi realtime | App, SQLite và SignalR hoạt động; Staff đăng nhập | Guest gửi tin; Staff nhận hội thoại và trả lời; quan sát hai client | Nội dung trong giới hạn chat | Tin được lưu và hiển thị đúng hội thoại; client nhận cập nhật realtime nếu kết nối còn hoạt động | High | Integration/Realtime | Not Run |
| TC-041 | Văn Trường | Chat | Tách hội thoại giữa Guest/Customer | Hai phiên độc lập gửi tin; có Customer đã đăng nhập | Gửi tin từ mỗi phiên; mở state/history tương ứng | Hai session và một user khác nhau | Mỗi danh tính chỉ đọc hội thoại thuộc mình; ID phiên không cho phép đọc chéo | Critical | Security/Authorization | Not Run |
| TC-042 | Văn Trường | Chat Staff | Chặn role không phải Staff và thao tác sai quyền | Guest, Customer, Staff A/B | Mở inbox bằng Customer; Staff A claim; Staff B claim cùng thread; thử gửi khi chưa claim | Cùng conversation ID | Customer không đọc inbox; claim cạnh tranh có một bên được nhận và bên còn lại conflict; chỉ Staff có quyền xử lý mới gửi được | High | Security/Concurrency | Not Run |
| TC-043 | Văn Trường | Chat | Tin trùng, rỗng/quá dài và giới hạn gửi | Phiên chat hợp lệ | Gửi cùng client message ID hai lần; gửi rỗng/quá giới hạn và vượt rate limit | ID lặp, text boundary và payload sai | Tin lặp không nhân đôi; dữ liệu ngoài validation/rate limit bị từ chối | Medium | Negative/Boundary | Not Run |
| TC-044 | Văn Trường | Chat ảnh | Gửi ảnh hợp lệ và từ chối ảnh giả/quá cỡ | Guest và Staff có hội thoại | Gửi JPG/PNG; thử file giả extension, định dạng khác và vượt giới hạn | Ảnh thật; file sai; file > giới hạn source | Chỉ ảnh được chuẩn hóa hợp lệ được lưu; ảnh chỉ đọc theo quyền hội thoại và Staff role | High | Security/File | Not Run |

### 7.8. Blog và kiểm thử bảo mật tổng hợp (TC-045–TC-047)

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-045 | Văn Trường | Blog | Đọc bài hợp lệ và truy cập slug không tồn tại | Nội dung blog trong output app | Mở `/Blog`; mở slug hợp lệ và slug lạ | Slug đã có/chưa có | Danh sách/bài hợp lệ hiển thị; slug lạ trả Not Found | Low | Functional | Not Run |
| TC-046 | Văn Trường | Bảo mật | Kiểm tra anti-forgery ở POST thay đổi dữ liệu | Các form có token trong môi trường thử | Gửi POST thay đổi profile, catalog, voucher hoặc order thiếu/sai token | Request không token | Request bị từ chối ở action có `ValidateAntiForgeryToken`/`AutoValidateAntiforgeryToken` | High | Security/CSRF | Not Run |
| TC-047 | Văn Trường | Bảo mật | Kiểm tra dữ liệu đầu vào và không dùng GET để ghi | App và DB thử; có proxy/devtools | Gửi payload HTML/chuỗi đặc biệt vào trường text; gửi GET đến URL thao tác ghi nếu có | `<script>`, chuỗi SQL dạng dữ liệu, GET mutation | Đầu vào được validate/encode theo ngữ cảnh; truy vấn không thực thi chuỗi thành SQL; GET không làm thay đổi dữ liệu | High | Security/Input Validation | Not Run |

### 7.9. Thiết kế bằng mẫu, gửi lại thiết kế và cảnh báo file (TC-048–TC-059)

Dùng bộ file thử tại `C:\Temp\kiemthu\mau`. Ghi tên mẫu, quy cách, số mặt và mã dòng giỏ để phân biệt các thiết kế cùng sản phẩm. Kế hoạch bổ sung mẫu Tên nổi bật ở TC-048 và bước đối chiếu bản xem trước 2D ở TC-049, TC-056 cho lượt kế tiếp.

| Test Case ID | PIC | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-048 | Văn Trường | Ichigo Studio | Trang Studio dẫn sang sản phẩm với mẫu đã chọn | Chưa cần đăng nhập | Mở menu Studio; lọc Custom Badge; chọn lần lượt Viền nổi và Tên nổi bật bằng nút Dùng mẫu này | Viền nổi (`khung-vien`) và Tên nổi bật | Sang `/Products/custom-badge`; khung Studio hiển thị đúng tên của từng mẫu đã chọn | Medium | Functional/UI | Not Run |
| TC-049 | Văn Trường | Ichigo Studio | Gắn thiết kế mẫu vào ô file ở trang sản phẩm | Đang ở trang Custom Badge | Chọn 44 mm; Studio tự mở; gõ chữ, mở tab Xem trên sản phẩm, kiểm tra bản xem trước rồi bấm Dùng thiết kế này | Chữ `ICHIGO`, ảnh `anh-vuong.jpg` nếu mẫu cần ảnh | Bản xem trước 2D hiển thị đúng nội dung vừa nhập. Ô Mặt trước ghi "Đã chọn file: ichigo-studio-..."; khung Studio có ảnh thu nhỏ Đã gắn và nút Sửa thiết kế mẫu | High | Functional/UI | Not Run |
| TC-050 | Văn Trường | Ichigo Studio | Khôi phục thiết kế mẫu sau bước đăng nhập | Chưa đăng nhập; đã gắn mẫu như TC-049 | Bấm Thêm vào giỏ hàng; đăng nhập Customer | Tài khoản Customer demo | Quay lại trang 44 mm; ô Mặt trước có lại file; thông báo khôi phục hiện dạng toast; dòng "vui lòng chọn lại file" bị ẩn | High | Functional/Integration | Not Run |
| TC-051 | Văn Trường | Ichigo Studio | Đổi quy cách khác khổ thì bỏ file Studio, giữ file tự chọn | Đã gắn mẫu ở 44 mm | Đổi sang 58 mm; chọn lại 44 mm, tự chọn file rồi đổi 58 mm | `file-in-huy-hieu-44mm.png` | File Studio bị bỏ, hiện cảnh báo dạng toast màu cam; file tự chọn được giữ | Medium | Functional/Boundary | Not Run |
| TC-052 | Văn Trường | Giỏ hàng | Thêm vào giỏ kèm thiết kế mẫu, nhiều thiết kế cho cùng quy cách | Customer đăng nhập | Làm mẫu A, thêm vào giỏ; làm mẫu B cùng 44 mm, thêm vào giỏ | Mẫu Tên nổi bật, Neon | Giỏ có 2 dòng 44 mm, mỗi dòng một file khác nhau, mỗi dòng "Đã đủ 1 thiết kế" | High | Functional/Database | Not Run |
| TC-053 | Văn Trường | Giỏ hàng | Thiết kế bằng mẫu và tải file trong giỏ cho sản phẩm 2 mặt | Thêm nhanh Photocard Set 2 mặt từ danh sách | Mặt trước: Thiết kế bằng mẫu; mặt sau: chọn file | `anh-chan-dung.jpg`, `file-in-photocard-55x85mm.png` | Hai file tự tải lên; dòng ghi "Đã đủ 2 thiết kế" | High | Functional/Integration | Not Run |
| TC-054 | Văn Trường | Checkout | Chặn gửi yêu cầu khi thiếu thiết kế, mở lại sau khi xóa dòng thiếu | Giỏ có một dòng đủ file và một dòng thiếu file | Bấm Tiếp tục gửi yêu cầu đặt in; xóa dòng thiếu file; bấm lại | Giữ lại dòng đủ file sau khi xóa dòng thiếu | Lần đầu bị chặn; sau khi xóa, nút thành liên kết `/Customer/Checkout` và mở được trang gửi yêu cầu | High | Functional/Regression | Not Run |
| TC-055 | Văn Trường | File thiết kế | Xem file trong đơn, header bảo mật và tách quyền | Có đơn vừa tạo từ giỏ có file | Mở chi tiết đơn, bấm tên file PNG; xem Response Headers; dán đường dẫn ở tài khoản `khach2` | Đơn vừa tạo | Ảnh mở trực tiếp; có `Cache-Control: private, no-store`, `Content-Security-Policy: default-src 'none'; img-src 'self'; sandbox`, `X-Content-Type-Options: nosniff`; tài khoản khác nhận 404 | Critical | Security/Authorization | Not Run |
| TC-056 | Văn Trường | File thiết kế | Khách gửi lại thiết kế, tạo revision mới | Đơn ở trạng thái RevisionRequired, file bị từ chối có lý do trên SQLite thử. Khi thiếu GD5-08, ghi rõ nếu dùng dữ liệu mô phỏng | Mở chi tiết đơn; chọn file mới hoặc Thiết kế bằng mẫu, đối chiếu bản xem trước; bấm Gửi thiết kế mới; truy vấn OrderItemRevisions | Lý do từ chối mẫu | Bản xem trước khớp file mới. Đơn về Chờ kiểm tra; revision 1 giữ Rejected, revision 2 Pending; báo giá cũ chuyển Superseded | Critical | Functional/Database | Not Run |
| TC-057 | Văn Trường | File thiết kế | Hỏi lại khi ảnh tự chọn quá nhỏ so với khổ in | Customer đăng nhập | Chọn ảnh nhỏ ở trang sản phẩm và ở giỏ; thử cả hai nút của hộp hỏi | Huy hiệu 44 mm, ảnh 240 × 240 px ở trang sản phẩm và 200 × 200 px trong giỏ | Hộp "Ảnh này in ra sẽ bị mờ" nêu độ nét ước tính và kích thước nên dùng; ở giỏ, file chỉ tải lên sau khi chọn Vẫn dùng ảnh này; Chọn ảnh khác mở lại hộp chọn file | High | Functional/UX | Not Run |
| TC-058 | Văn Trường | File thiết kế | Cảnh báo ảnh hơi nhỏ hoặc lệch tỉ lệ | Customer đăng nhập | Chọn ảnh ở trang Photocard Set 1 mặt | Ảnh 500 × 800 px | Toast màu cam nêu khoảng 215 dpi và kích thước nên dùng 697 × 1051 px; vẫn cho dùng | Medium | Functional/UX | Not Run |
| TC-059 | Văn Trường | Thông báo | Thông báo chung và câu kiểm tra dữ liệu tiếng Việt | Customer đăng nhập | Thêm vào giỏ (TempData); xóa dòng giỏ; gửi hồ sơ với họ tên trống và số điện thoại sai | Họ tên rỗng, `abc` | Thông báo hiện dạng toast thống nhất, dòng cũ trong trang bị ẩn; lỗi hồ sơ hiện bằng tiếng Việt | Medium | UI/Localization | Not Run |

## 8. Kiểm thử bảo mật

Các TC-008–TC-012, TC-016, TC-019, TC-025, TC-030, TC-036, TC-041–TC-044, TC-046–TC-047, TC-055 và TC-056 tập trung vào xác thực, quyền role, quyền sở hữu dữ liệu, CSRF, upload riêng tư, validation và truy vấn. Chạy bằng tài khoản thử tách role; so sánh cả response HTTP lẫn dữ liệu SQLite sau request. Không dùng dữ liệu cá nhân thật và không kết luận an toàn tuyệt đối chỉ dựa trên bộ ca này.

## 9. Tiêu chí bắt đầu và kết thúc

### 9.1. Bắt đầu

- Source/commit cần kiểm thử được xác định; build ứng dụng thành công theo quy trình nhóm.
- Có database SQLite dùng riêng, migration tương ứng đã được áp dụng, dữ liệu chuẩn bị và cách khôi phục.
- Có tài khoản thử theo role; cấu hình phí ship, sản phẩm/quy cách, quote/payment, đơn hàng và file cần cho ca đã chuẩn bị.
- Host chạy ở cấu hình đã ghi; thư mục upload riêng, anti-forgery và Identity hoạt động.
- Không còn lỗi chặn khiến không thể thực thi luồng trong phạm vi; mọi giới hạn được ghi nhận.

### 9.2. Kết thúc đợt

- Tất cả test case trong đợt được ghi Passed, Failed, Blocked hoặc Not Run kèm người chạy, ngày, môi trường và bằng chứng.
- Văn Trường phân loại lỗi Critical/High, yêu cầu sửa hoặc ghi rõ rủi ro để nhóm xem xét ngoại lệ. Ghi lý do cho từng ca Blocked hoặc Not Run.
- Luồng ưu tiên cao được thực thi lại sau sửa lỗi; không suy diễn tiêu chí này thành kết quả hiện tại.
- Văn Trường chốt những thay đổi đủ điều kiện bàn giao và những thay đổi cần giữ lại. Minh Phát tổng hợp kết quả để nhóm quyết định nghiệm thu chung.

## 10. Phân công kiểm thử và bàn giao

**Nguyễn Văn Trường** phụ trách các ca Critical, rà soát mã liên quan đến nhiều mô-đun và quyết định kỹ thuật trong phạm vi bàn giao. Minh Phát tổng hợp kết quả GĐ6. Gia Khang hỗ trợ kiểm thử tích hợp và phân quyền. Cột PIC tại mục 7 phân công kiểm thử cho đợt này. Phân công phát triển mô-đun của nhóm được giữ theo [kế hoạch dự án](PROJECT_PLAN.md).

| Công việc | PIC | Cách thực hiện và điều kiện hoàn tất |
|---|---|---|
| Chọn phiên bản và phạm vi | Văn Trường | Chốt nhánh, mã commit, dữ liệu thử và ca cần chạy lại sau khi so sánh các tệp thay đổi. |
| Rà soát mã có AI hỗ trợ | Văn Trường | Dùng AI để tìm các nhánh xử lý dễ bỏ sót trong truy vấn giá, voucher, lưu file và giao dịch tạo đơn. Đọc lại mã nguồn, đối chiếu quy tắc và quyết định giữ, sửa hoặc loại từng đề xuất. |
| Kiểm thử tích hợp | Văn Trường | Kiểm tra đường đi từ quy cách đến file, dòng giỏ, đơn và báo giá. So sánh dữ liệu trên giao diện với SQLite. Đối chiếu riêng quyền của hai tài khoản. |
| Xử lý lỗi và kiểm thử lại | Văn Trường | Chốt mức độ, giao lỗi cho người phụ trách mô-đun, chạy lại tình huống gốc và kiểm tra các luồng liên quan trước khi đóng lỗi. |
| Đối chiếu minh chứng | Văn Trường | Kiểm tra mã ca, người chạy, phiên bản, ảnh và log. Tách kết quả trên host thử khỏi kết quả trên ứng dụng chính trước khi chuyển Minh Phát tổng hợp. |
| Commit và push | Văn Trường | Trực tiếp kiểm tra `git diff --staged`, loại tệp cục bộ và thông tin nhạy cảm, commit đúng phạm vi rồi push nhánh phụ trách. Đối chiếu SHA trên remote trước khi bàn giao. |

**Phối hợp theo mô-đun**

- Duy Anh kiểm tra trang chi tiết. Văn Trường đối chiếu quy cách được chuyển sang Studio, giỏ và chat.
- Gia Khang kiểm tra Identity. Văn Trường kiểm tra phiên đăng nhập, quyền đọc file, đơn và chức năng quản trị trên bản tích hợp.
- Vĩnh Trí phụ trách giỏ và checkout. Văn Trường kiểm tra liên kết file với từng dòng giỏ, dữ liệu khi gửi yêu cầu và khả năng gửi trùng.
- Minh Phát phụ trách luồng đơn hàng phía khách. Văn Trường đối chiếu số tiền, trạng thái báo giá, voucher, thanh toán mô phỏng và điều kiện hủy.
- Đức Nhật phụ trách màn hình Staff GD5-08. Văn Trường kiểm tra gửi lại thiết kế tại TC-056, phân biệt dữ liệu mô phỏng với lượt chạy đủ hai vai trò.
- Diệu Thảo và nhóm thực hiện quy trình tích hợp chung. Văn Trường quyết định phần mã nào của mình sẵn sàng để gửi rà soát.

## 11. Quản lý lỗi

Mỗi lỗi được ghi vào công cụ theo dõi của nhóm hoặc `TEST_RESULTS.md` với tối thiểu: Bug ID, Test Case ID, module, tiêu đề/mô tả, commit và môi trường, tiền điều kiện, bước tái hiện, kết quả thực tế, kết quả mong đợi, ảnh/log/response đã loại bỏ bí mật, severity (Critical/High/Medium/Low), người phụ trách theo phân công dự án và trạng thái (New/Assigned/In Progress/Fixed/Retest/Closed/Deferred). Lỗi sửa xong cần chạy lại ca gốc và regression liên quan; không ghi Closed nếu chưa xác minh.

## 12. Quản lý kết quả kiểm thử

Khi thực thi, cập nhật trạng thái trong bản ghi kết quả tương ứng:

- **Passed:** kết quả thực tế khớp mong đợi, có bằng chứng.
- **Failed:** kết quả khác mong đợi, tạo bug liên kết.
- **Blocked:** không thể chạy do phụ thuộc/môi trường/lỗi chặn; nêu lý do.
- **Not Run:** chưa thực thi.

Mỗi lượt ghi rõ mã ca, nhánh, SHA nền, thay đổi local nếu có, thời điểm, môi trường, người hoặc công cụ thực thi, PIC xác nhận, kết quả thực tế và bằng chứng. Nếu chỉ kiểm tra một phần, ghi rõ phần còn lại. Lượt chạy lại có bản ghi riêng để giữ kết quả trước khi sửa.

## 13. Lịch trình kiểm thử

Lịch dự kiến theo GĐ6 và GĐ7 của `PROJECT_PLAN.md`. Thứ tự công việc phụ thuộc tình trạng tích hợp của từng mô-đun.

| Đợt | PIC | Đầu ra | Mốc |
|---|---|---|---|
| Chuẩn bị | Văn Trường | Phiên bản, dữ liệu thử, tài khoản và danh sách ca ưu tiên | Đầu GĐ6 |
| Kiểm thử chức năng | Theo mục 7 | Kết quả và bằng chứng từng ca | Trong GĐ6 |
| Kiểm thử tích hợp | Văn Trường | Kết quả đối chiếu dữ liệu, phân quyền và danh sách lỗi | Trong GĐ6 |
| Kiểm thử lại | Văn Trường | Kết quả sau sửa, rủi ro còn mở và phạm vi bản bàn giao | Cuối GĐ6 |
| Tổng hợp | Minh Phát | Báo cáo kết quả và các điểm cần rà soát độc lập | Cuối GĐ6 |
| Bàn giao nhánh | Văn Trường | Commit, SHA đã đối chiếu sau push và các giới hạn cần báo cho nhóm | Khi chuyển sang GĐ7 |

## 14. Ghi chú nhất quán tài liệu và source

1. **Staff đơn hàng:** `PROJECT_PLAN.md` nói GD5-08 chưa làm; source `Areas/Staff` hiện có inbox chat, không có controller xử lý order. Workflow/requirements mô tả duyệt thiết kế, báo giá và cập nhật trạng thái nhưng các luồng này chưa được đưa thành test case hoạt động.
2. **Dashboard và pre-order:** kế hoạch ghi GD5-11/GD5-12 chưa làm; model hoặc ERD không được coi là bằng chứng có giao diện/luồng thực thi. Dashboard, batch UI, gom đơn và CSV chưa được test trong phiên bản này.
3. **GD5-04 và xem trước 2D.** Kế hoạch dự án ban đầu ghi Gia Khang ở GD5-04. Nguyễn Văn Trường phụ trách phần tích hợp Studio trên nhánh ngày 12/12 và kiểm thử mục 7.9. TC-049 kiểm tra bản xem trước trong Studio. TC-056 kiểm tra bản xem trước khi gửi lại thiết kế. Chỉ xác nhận những bước đã quan sát trên đúng phiên bản.
4. **Thanh toán:** source cho phép mô phỏng outcome; không có tích hợp ngân hàng/cổng thanh toán thật. Chỉ lập ca thanh toán mô phỏng.
5. **Hủy đơn:** business workflow/REQUIREMENTS chỉ nêu hủy theo điều kiện đã thống nhất, không đặc tả đầy đủ chi tiết từng trạng thái. Kế hoạch áp dụng quy tắc bảo thủ đã được xác nhận cho GD5-09: chỉ hủy đơn chưa thanh toán, chưa sản xuất, không còn Payment Pending; payment cũ nếu có phải Failed/Cancelled/Expired. Nhóm cần đối chiếu lại implementation và quyết định nghiệp vụ trước nghiệm thu.
6. **Phí ship và cấu hình demo:** có `ShippingRegionResolver` và cấu hình vùng phát triển; kết quả phụ thuộc dữ liệu cấu hình/seed. Cần cố định bộ dữ liệu thử, không coi phí demo là tích hợp vận chuyển ngoài.
7. **Đánh giá:** `PROJECT_PLAN.md` không liệt kê GD5-16 nhưng source và `TEST_RESULTS.md` có module đánh giá; đưa vào phạm vi vì có controller/service thực thi. Điều kiện chính xác cần theo `ProductReviews` hiện tại.
8. **Voucher:** `docs/AGENTS.md` cũ nêu không tự triển khai voucher, nhưng source hiện tại có `VouchersController`, `QuoteVouchers` và customer actions; ghi nhận sự lệch phiên bản tài liệu, kế hoạch kiểm thử theo code hiện hữu và changelog.
9. **Environment/test framework:** hai project `CartChecks`/`CheckoutChecks` là executable target `net10.0` tham chiếu ứng dụng, không khai báo xUnit/NUnit. Không khẳng định một suite tự động theo framework hoặc kết quả đã chạy.
10. `PROJECT_PLAN.md` có một số trạng thái công việc cũ chưa đồng nhất với source/changelog. Kế hoạch này mô tả khả năng dựa trên source có đường xử lý, đồng thời ghi rõ module chưa có luồng. Cần nhóm cập nhật tài liệu tiến độ ở đợt riêng; file này không sửa tài liệu khác.
