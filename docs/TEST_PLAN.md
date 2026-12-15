# Kế hoạch kiểm thử – Ichigo Printing (GD6-01)

## 1. Giới thiệu

### 1.1. Mục đích

Tài liệu xác định phạm vi, cách tiếp cận, môi trường, nhân sự và các trường hợp kiểm thử dự kiến cho phiên bản ASP.NET Core MVC hiện có trong `src/IchigoPrinting`. Đây là **kế hoạch kiểm thử**, không phải báo cáo kết quả. Trạng thái khởi tạo của toàn bộ test case là **Not Run**; chỉ cập nhật sau khi thực sự thực thi và ghi bằng chứng.

### 1.2. Phạm vi và đối tượng sử dụng

Kế hoạch tập trung vào chức năng đã có đường xử lý trong source: catalog, tài khoản, giỏ hàng, checkout, đơn/báo giá/thanh toán gồm adapter VNPay/MoMo và luồng kiểm thử cô lập, tài khoản khách, quản trị catalog/voucher/người dùng, đánh giá và chat. Các chức năng thiếu đường xử lý được nêu tại mục 3, không tạo ca giả định chúng đã hoạt động. Tài liệu dành cho QA/Integration, người phụ trách module và nhóm nghiệm thu.

### 1.3. Tài liệu tham chiếu

- `docs/REQUIREMENTS.md`, `docs/PROJECT_PLAN.md`, `docs/ARCHITECTURE.md`, `docs/DATABASE_DESIGN.md`, `docs/DATABASE_ERD.dbml`.
- `docs/business-workflow.md`, `docs/user-roles.md`, `docs/AGENTS.md`, `docs/CHANGELOG.md`, `docs/TEST_RESULTS.md`, `docs/TEST_PLAN.md` hiện hữu trước lần cập nhật này.
- `docs/GD5-06-CART.md`, `docs/GD5-07-CHECKOUT.md`, `docs/GD5-06-07-HANDOVER.md`, `docs/GD5-06-07-INTEGRATION-REPORT.md`.
- Source hiện hành dưới `src/IchigoPrinting` và hai runner kiểm tra dưới `tests/IchigoPrinting.CartChecks`, `tests/IchigoPrinting.CheckoutChecks`.

## 2. Tổng quan hệ thống

Ichigo Printing là website đặt in K-pop goods theo yêu cầu. Bản MVC dùng ASP.NET Core MVC trên .NET 10, C#, Entity Framework Core và SQLite; xử lý theo MVC kết hợp service layer, Razor Views và JavaScript. `Program.cs` cấu hình Identity cookie, role authorization, SQLite, static assets và SignalR cho chat. Các đối tượng gồm Guest, Customer, Staff và Admin; source hiện có đăng nhập/đăng ký, chức năng khách hàng và Admin, cùng Staff inbox riêng cho chat. Dữ liệu bền vững được truy cập qua `AppDbContext`; migration có trong `Data/Migrations`.

Checkout tạo yêu cầu đặt in; thanh toán có kết quả mô phỏng trong `Customer/OrdersController`, có adapter VNPay/MoMo; kiểm thử cô lập không gọi cổng thanh toán. File thiết kế đơn hàng được lưu qua `DesignStorage` bên ngoài `wwwroot` và tải qua endpoint có xác thực. Cấu hình phí ship có resolver khu vực; cần dùng database và cấu hình riêng cho kiểm thử, không dùng database người dùng.

## 3. Phạm vi kiểm thử

| Module | Tình trạng theo source | Phạm vi kế hoạch |
|---|---|---|
| Trang chủ, danh mục, catalog, tìm kiếm/lọc/sắp xếp, chi tiết | Đã có `HomeController`, `ProductsController`, `ProductCatalog`, Razor views và JS | Kiểm thử hành vi công khai và dữ liệu hiển thị |
| Đăng ký, đăng nhập, phân quyền | Đã có Identity, cookie, role, account controller | Kiểm thử tài khoản, role và truy cập trực tiếp |
| Hồ sơ khách hàng | Đã có overview, cập nhật thông tin và email; dữ liệu đọc theo user hiện tại | Kiểm thử hợp lệ, không hợp lệ và tách dữ liệu tài khoản |
| Giỏ hàng và file thiết kế | Đã có controller/service lưu giỏ trong SQLite; `DesignStorage` kiểm tra và lưu file riêng | Kiểm thử thêm/sửa/xóa, sở hữu giỏ, file và phiên bản |
| Checkout, phí giao hàng, yêu cầu đặt in | Đã có Customer checkout, kiểm tra giỏ/file/địa chỉ và tạo order | Kiểm thử tạo đơn, snapshot, lỗi dữ liệu và gửi lặp |
| Đơn hàng, báo giá, voucher, thanh toán, hủy | Đã có khách xem đơn/chi tiết, chấp nhận báo giá, áp dụng voucher, mô phỏng thanh toán; Admin/Staff có luồng lập và gửi báo giá từ revision thiết kế đã duyệt | Kiểm thử quyền sở hữu, điều kiện nghiệp vụ, snapshot/revision, voucher và payment |
| Quản trị sản phẩm, danh mục, voucher, người dùng | Đã có các Admin controllers/views có role Admin | Kiểm thử CRUD hiện diện, xác thực dữ liệu và quyền |
| Đánh giá sản phẩm | Đã có `ProductReviews` và Customer submit | Kiểm thử điều kiện đơn đủ chuẩn, điểm và gửi trùng |
| Chat khách–Staff | Đã có controller/service/hub SignalR, inbox Staff và ảnh chat | Kiểm thử realtime, quyền, tách phiên và dữ liệu ảnh |
| Blog | Có controller/service và nội dung Markdown | Kiểm thử đọc bài và preview theo môi trường |

### 3.1. Chưa đưa vào test case chức năng

- **Staff xử lý đơn và duyệt thiết kế:** chưa có luồng duyệt thiết kế/đổi trạng thái trong `Areas/Staff`; luồng Admin/Staff lập và gửi Quote được thêm riêng, chỉ chấp nhận Order có latest design revision đã duyệt.
- **Dashboard thống kê:** GD5-11 được ghi chưa làm; không tìm thấy controller/view dashboard trong source.
- **Pre-order, gom đơn và xuất CSV:** GD5-12 ghi chưa làm; các model dữ liệu không đủ chứng minh có luồng quản trị hoạt động.
- **Mockup/xem trước thiết kế 2D:** không thấy chức năng dựng mockup thiết kế trong source MVC. Upload file không đồng nghĩa có mockup.
- **Nghiệm thu dịch vụ ngoài và F36/F37:** source có adapter VNPay/MoMo, GHN và email; cần bằng chứng riêng cho từng sandbox/production và quyết định nhóm về phạm vi F36/F37. API xưởng và đặt lại cần đối chiếu riêng.

## 4. Ngoài phạm vi kiểm thử

- Cổng thanh toán ngân hàng thật, đối soát với nhà cung cấp, API giao vận hoặc xưởng Hàn Quốc.
- 3D/biên tập đồ họa chuyên nghiệp, mockup 2D chưa được triển khai trong source MVC.
- Staff duyệt thiết kế, dashboard, vận hành pre-order và xuất CSV chưa có luồng ứng dụng tương ứng.
- Nghiệm thu email F36, lưu thiết kế/đặt lại F37 theo quyết định nhóm; kiểm thử hiệu năng tải lớn, pentest chuyên sâu và nghiệm thu triển khai production.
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

## 7. Test Cases

### 7.1. Trang chủ, catalog và chi tiết sản phẩm (TC-001–TC-005)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-001 | Trang chủ | Hiển thị trang chủ | Ứng dụng và DB thử sẵn sàng | Mở `/`; kiểm tra nội dung, sản phẩm nổi bật, liên kết | Catalog seed | Trang trả nội dung; chỉ sản phẩm đủ điều kiện hiển thị được đưa vào danh sách | High | Functional/UI | Not Run |
| TC-002 | Catalog | Tìm kiếm và lọc kết hợp | Có sản phẩm/quy cách seed đa dạng | Mở `/Products`; nhập từ khóa, danh mục, khoảng giá, kích thước/chất liệu; gửi GET | `Fabric`, mức giá hợp lệ, quy cách tồn tại | Kết quả khớp tiêu chí; tiêu chí quy cách phải cùng khớp một lựa chọn hợp lệ | High | Functional/Database | Not Run |
| TC-003 | Catalog | Biên và đầu vào lọc không hợp lệ | DB thử có dữ liệu | Gửi khoảng giá đảo, âm, chữ, số mặt ngoài miền; thử từ khóa không có kết quả | `100000–50000`, `-1`, `abc`, `xyz` | Giá trị không hợp lệ bị validation/bỏ qua theo hành vi controller; không gây lỗi server; trường hợp không khớp hiển thị rỗng | Medium | Negative/Boundary | Not Run |
| TC-004 | Catalog | Sắp xếp và đặt lại bộ lọc | Có ít nhất hai sản phẩm giá khác nhau | Chọn tăng dần, giảm dần; chọn Đặt lại | Thứ tự giá và tiêu chí tìm kiếm đã biết | Thứ tự phản ánh giá đang hiển thị; đặt lại trở về danh sách mặc định | Medium | Functional/UI | Not Run |
| TC-005 | Chi tiết sản phẩm | Mở sản phẩm hợp lệ và slug không tồn tại | Catalog có sản phẩm active | Mở link chi tiết; sau đó mở slug không tồn tại hoặc sản phẩm không khả dụng | Slug hợp lệ/không hợp lệ | Trang hợp lệ có thông tin và quy cách tương ứng; slug không tồn tại trả Not Found | High | Functional/Negative | Not Run |

### 7.2. Tài khoản, xác thực và hồ sơ khách (TC-006–TC-012)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-006 | Đăng ký | Tạo Customer hợp lệ | Email chưa tồn tại; Identity và DB hoạt động | Mở `/Account/Register`; điền form và gửi | Email hợp lệ, mật khẩu đạt policy, họ tên | Tài khoản được tạo trong Identity với role Customer; không được cấp Staff/Admin | High | Functional/Database | Not Run |
| TC-007 | Đăng ký | Từ chối dữ liệu thiếu/trùng/sai định dạng | Có sẵn email thử đã đăng ký | Gửi form thiếu trường, email trùng, mật khẩu không hợp lệ | Email trùng/không hợp lệ, mật khẩu yếu | Không tạo thêm tài khoản; giao diện chỉ rõ validation phù hợp | High | Negative | Not Run |
| TC-008 | Đăng nhập/đăng xuất | Đăng nhập đúng và kết thúc phiên | Customer thử đã tồn tại | Đăng nhập; mở trang cần quyền; đăng xuất; thử mở lại | Email/mật khẩu đúng | Phiên được tạo sau đăng nhập; cookie phiên kết thúc sau logout; trang riêng tư yêu cầu đăng nhập | High | Functional/Security | Not Run |
| TC-009 | Đăng nhập | Từ chối thông tin sai | Tài khoản thử tồn tại | Nhập đúng email với mật khẩu sai; gửi form | Mật khẩu sai | Không cấp phiên xác thực; thông báo không tiết lộ bí mật tài khoản quá mức | High | Negative/Security | Not Run |
| TC-010 | Phân quyền | Chặn Customer/Guest vào Admin và Staff inbox | Có account Customer và Admin/Staff thử | Mở trực tiếp `/Admin/Products`, `/Admin/Users`, `/Staff/ChatInbox` lần lượt bằng Guest/Customer | Cookie từng role | Guest bị chuyển đến đăng nhập; Customer không được đọc/chỉnh dữ liệu Admin hoặc Staff | High | Security/Authorization | Not Run |
| TC-011 | Hồ sơ | Sửa họ tên và số điện thoại | Customer A đã đăng nhập | Mở `/Customer/Account/Profile`; lưu dữ liệu hợp lệ, rồi gửi số điện thoại sai | Họ tên mới; số hợp lệ rồi sai | Dữ liệu hợp lệ lưu và hiển thị lại; đầu vào sai bị từ chối; email không bị đổi qua form hồ sơ | Medium | Functional/Negative | Not Run |
| TC-012 | Email tài khoản | Đổi email với xác nhận mật khẩu và kiểm tra trùng | Customer A và B có email riêng | Thử đổi bằng mật khẩu sai; thử email B; đổi sang email mới bằng mật khẩu đúng; đăng nhập lại | Email mới, email B, mật khẩu đúng/sai | Yêu cầu sai bị từ chối; đổi hợp lệ cập nhật email/username và phiên theo source; email trùng không được nhận | High | Functional/Security | Not Run |

### 7.3. Giỏ hàng và file thiết kế (TC-013–TC-019)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-013 | Giỏ hàng | Thêm một quy cách hợp lệ | Customer A đăng nhập; sản phẩm/quy cách đang hoạt động | Từ catalog/chi tiết thêm vào giỏ; mở `/Cart` | ProductOption ID hợp lệ, số lượng 1 | Dòng giỏ gắn với A được lưu trong SQLite và hiển thị đúng sản phẩm/quy cách | High | Integration/Database | Not Run |
| TC-014 | Giỏ hàng | Sửa số lượng hợp lệ và kiểm tra biên | Giỏ A có một dòng | Thay số lượng thành 2; thử 0, số âm, vượt giới hạn | `2`, `0`, `-1`, số lớn | Số hợp lệ được lưu; giá trị ngoài giới hạn bị từ chối hoặc giữ nguyên dữ liệu hợp lệ; tổng được tính lại phía server | High | Functional/Boundary | Not Run |
| TC-015 | Giỏ hàng | Xóa dòng và kiểm tra giỏ rỗng | Giỏ A có dòng test | Xóa dòng; mở lại trang giỏ/checkout | CartItem ID của A | Dòng bị xóa khỏi giỏ A; giao diện rỗng và checkout không tạo đơn từ giỏ rỗng | High | Functional/Database | Not Run |
| TC-016 | Giỏ hàng | Ngăn truy cập/chỉnh giỏ tài khoản khác | A và B có phiên Customer riêng; B có dòng giỏ | Đăng nhập A, thử URL hoặc POST với CartItem ID của B | ID giỏ thuộc B | A không đọc, sửa hoặc xóa được dòng của B; dữ liệu B giữ nguyên | Critical | Security/Authorization | Not Run |
| TC-017 | File thiết kế | Upload file hợp lệ và tải có quyền | Customer A; dòng giỏ phù hợp; storage riêng | Upload PNG/JPG/PDF theo từng loại; mở liên kết download được cấp quyền | File hợp lệ trong giới hạn `DesignStorage` | File được lưu ngoài `wwwroot`, metadata liên kết đúng dòng và tải được qua endpoint có kiểm tra quyền | High | Integration/Security | Not Run |
| TC-018 | File thiết kế | Từ chối file giả, loại không hỗ trợ hoặc quá cỡ | Customer A có giỏ phù hợp | Upload file đổi đuôi giả, định dạng khác và file vượt giới hạn source | Nội dung giả `.jpg`, file không hỗ trợ, file quá cỡ | Server từ chối; không tạo metadata/file có thể sử dụng như file hợp lệ | High | Negative/Security | Not Run |
| TC-019 | File thiết kế | Tách quyền tải file giữa hai Customer | A sở hữu file; B đăng nhập | B đoán/gửi ID file vào `/DesignFiles/Download/{id}` | ID file của A | B không lấy được nội dung file của A; request không làm lộ đường dẫn lưu vật lý | Critical | Security/Authorization | Not Run |

### 7.4. Checkout, đơn hàng, báo giá, voucher, thanh toán và hủy (TC-020–TC-029)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-020 | Checkout | Tạo yêu cầu đặt in từ giỏ hợp lệ | Customer A có giỏ và file hợp lệ; vùng ship được cấu hình | Mở `/Customer/Checkout`; nhập người nhận/địa chỉ; gửi | Thông tin liên hệ, vùng hợp lệ, checkout token hiện hành | Tạo order và snapshot theo dữ liệu checkout; chuyển trang xác nhận thuộc A; chưa ghi nhận đã thanh toán | Critical | End-to-end/Database | Not Run |
| TC-021 | Checkout | Từ chối checkout thiếu file hoặc giỏ rỗng | A có giỏ thiếu file; sau đó làm rỗng giỏ | Gửi checkout ở cả hai điều kiện | Thiếu design / 0 dòng | Không tạo order; hiển thị lỗi phù hợp hoặc điều hướng khỏi checkout rỗng | High | Negative | Not Run |
| TC-022 | Checkout | Tính phí vùng và từ chối vùng không xác định | Có cấu hình vùng/phí thử | Gửi estimate với địa chỉ hợp lệ, không hợp lệ và thiếu dữ liệu | Mã/tên vùng hợp lệ và chuỗi không khớp | Phí trả về theo cấu hình server; vùng không xác định không tạo checkout hợp lệ | High | Integration/Boundary | Not Run |
| TC-023 | Checkout | Phát hiện giỏ hoặc giá thay đổi sau preview | A mở checkout; thay đổi giá/quy cách/file hoặc giỏ trước khi submit | Gửi form dùng checkout token cũ | Token cũ, dòng hoặc giá đã thay đổi | Không tạo order theo dữ liệu stale; yêu cầu tải lại và xem preview mới | High | Integration/Concurrency | Not Run |
| TC-024 | Đơn hàng | Chặn gửi checkout lặp cùng token | A có giỏ; gửi request hợp lệ một lần | Gửi lại cùng checkout token/idempotency trong điều kiện mô phỏng retry | Cùng payload/token | Chỉ có một order logic; phản hồi retry trỏ đến đơn đã tạo nếu source hỗ trợ; không nhân đôi dòng đơn | High | Integration/Idempotency | Not Run |
| TC-025 | Đơn hàng | Danh sách và chi tiết chỉ hiện đơn của chủ sở hữu | A và B đều có order | Mở danh sách/chi tiết A; sau đó A thử ID đơn B | ID order của A và B | A thấy đơn A; truy cập ID của B trả Not Found hoặc bị từ chối, không lộ dữ liệu B | Critical | Security/Authorization | Not Run |
| TC-026 | Báo giá | Chấp nhận báo giá hợp lệ; từ chối báo giá stale | A có quote Sent và quote hết hạn/thay thế | Gửi AcceptQuote với từng quote | Quote Sent hợp lệ; quote Expired/Superseded | Quote hợp lệ được chấp nhận và đơn đủ điều kiện thanh toán; quote cũ bị từ chối/conflict, không đổi trạng thái ngoài quy tắc | Critical | Functional/State | Not Run |
| TC-027 | Voucher | Áp/gỡ voucher và kiểm tra điều kiện | A có quote đang chờ; có mã hợp lệ, không tồn tại, hết hạn hoặc không đủ đơn tối thiểu | Áp từng mã, kiểm tra tổng; gỡ mã | Mã hợp lệ/không hợp lệ; ngưỡng đơn | Mã hợp lệ tính lại giảm giá ở server; mã không đạt điều kiện không được áp; gỡ mã trả tổng về giá không voucher | High | Functional/Boundary | Not Run |
| TC-028 | Thanh toán mô phỏng | Ghi nhận kết quả mô phỏng thành công/thất bại | A có quote đã chấp nhận, chưa có kết quả payment | Mở Pay; chọn outcome mô phỏng; gửi form có anti-forgery | Success và Failure/Cancelled | Thành công cập nhật giao dịch/đơn theo source; thất bại/hủy không đánh dấu Paid; UI nêu rõ không phải giao dịch thật | Critical | Functional/Integration | Not Run |
| TC-029 | Hủy đơn | Áp dụng quy tắc hủy bảo thủ | A có các đơn chưa thanh toán ở trạng thái thử khác nhau; payment không còn Pending | Thử hủy đơn chưa sản xuất/no payment pending; thử đơn đã thanh toán/sản xuất; thử còn Payment Pending; thử đơn B | Lý do rỗng/hợp lệ/quá 500 ký tự; trạng thái/payment tương ứng | Chỉ hủy nếu chưa thanh toán, chưa sản xuất và payment cũ Failed/Cancelled/Expired hoặc chưa tồn tại; từ chối Pending, Paid, sản xuất và đơn không thuộc A; lưu lý do theo khả năng source | Critical | Security/Business Rule | Not Run |

### 7.5. Quản trị sản phẩm, danh mục, voucher và người dùng (TC-030–TC-036)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-030 | Admin catalog | Chặn người không phải Admin và POST thiếu token | Có Guest, Customer, Staff và Admin | Truy cập `/Admin/Products`; thử POST sửa bằng role không đủ; Admin POST thiếu anti-forgery | Cookie từng role, request không token | Chỉ Admin đọc/thay đổi; POST thiếu token bị từ chối theo middleware/controller | Critical | Security | Not Run |
| TC-031 | Sản phẩm | Tạo/sửa sản phẩm và kiểm tra validation ảnh | Admin đăng nhập; category hợp lệ | Tạo sản phẩm với ảnh hợp lệ; sửa tên; thử file giả ảnh/thiếu trường | Tên hợp lệ, JPG/PNG thật và file HTML đổi đuôi | Dữ liệu hợp lệ lưu; file/field không hợp lệ bị từ chối; catalog khách phản ánh dữ liệu active | High | Functional/Negative | Not Run |
| TC-032 | Quy cách sản phẩm | Tạo/sửa quy cách và giá | Admin; sản phẩm tồn tại | Thêm option, sửa giá; thử giá âm, tổ hợp trùng, ID option không thuộc sản phẩm | Kích thước/chất liệu/mặt in, giá dương và dữ liệu sai | Dữ liệu hợp lệ được lưu; trường hợp sai/trùng hoặc sai quan hệ bị từ chối | High | Functional/Database | Not Run |
| TC-033 | Danh mục | Tạo/sửa/ẩn danh mục và xử lý slug trùng | Admin; DB thử | Tạo hai danh mục tên tạo slug trùng; sửa/ẩn danh mục hợp lệ | Tên mới/trùng, trạng thái active | Slug trùng không tạo bản ghi; danh mục hợp lệ được lưu; trạng thái hiển thị phản ánh ở catalog | Medium | Functional/Negative | Not Run |
| TC-034 | Xóa danh mục | Bảo vệ danh mục còn sản phẩm | Có danh mục rỗng và danh mục đang được tham chiếu | Gửi yêu cầu xóa từng danh mục | ID danh mục rỗng/đang dùng | Danh mục đang được dùng không bị xóa; danh mục rỗng xử lý theo quy tắc controller và quan hệ DB | Medium | Database/Boundary | Not Run |
| TC-035 | Voucher Admin | Tạo/sửa mã voucher và validation giới hạn | Admin; DB thử | Tạo voucher hợp lệ; thử code trùng, ngày đảo, giá trị giảm/ngưỡng/giới hạn ngoài miền | Code mới/trùng, thời gian và hạn mức | Mã hợp lệ lưu; vi phạm validation/unique bị từ chối; dữ liệu usage hiện theo truy vấn | High | Functional/Database | Not Run |
| TC-036 | Quản lý người dùng | Đổi role và chặn nâng quyền/tự đổi quyền trái phép | Hai Admin trở lên và Customer thử | Customer thử POST UpdateRole; Admin đổi role user; Admin tự đổi role; thử hạ Admin cuối cùng | UserId, Customer/Staff/Admin | Chỉ Admin được quản lý; role phải thuộc tập cho phép; không tự đổi quyền hoặc hạ Admin cuối cùng; thay đổi hợp lệ có transaction | Critical | Security/Authorization | Not Run |

### 7.6. Đánh giá sản phẩm (TC-037–TC-039)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-037 | Đánh giá | Customer đánh giá dòng hàng đủ điều kiện | A có dòng đơn của mình ở trạng thái đủ điều kiện theo `ProductReviews` và chưa review | Gửi form review với điểm hợp lệ | Điểm 1, 3 hoặc 5 và nội dung cho phép | Review được lưu một lần và hiển thị ở đúng sản phẩm | Medium | Functional/Database | Not Run |
| TC-038 | Đánh giá | Chặn đánh giá đơn người khác/chưa đủ trạng thái | A và B có dòng đơn; A có dòng chưa đạt trạng thái đủ điều kiện | A gửi review cho dòng B và dòng chưa hoàn tất của A | ID dòng hàng không sở hữu/đang Shipping | Server từ chối; không phát sinh review tương ứng | High | Security/Business Rule | Not Run |
| TC-039 | Đánh giá | Kiểm tra điểm ngoài miền và gửi trùng | Dòng đủ điều kiện chưa có review | Gửi điểm 0, 6; gửi lặp review cùng dòng | `0`, `6`, request trùng | Điểm sai không lưu; ràng buộc/service ngăn review trùng theo source | Medium | Negative/Boundary | Not Run |

### 7.7. Chat khách–Staff (TC-040–TC-044)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-040 | Chat | Khách gửi tin và nhận phản hồi realtime | App, SQLite và SignalR hoạt động; Staff đăng nhập | Guest gửi tin; Staff nhận hội thoại và trả lời; quan sát hai client | Nội dung trong giới hạn chat | Tin được lưu và hiển thị đúng hội thoại; client nhận cập nhật realtime nếu kết nối còn hoạt động | High | Integration/Realtime | Not Run |
| TC-041 | Chat | Tách hội thoại giữa Guest/Customer | Hai phiên độc lập gửi tin; có Customer đã đăng nhập | Gửi tin từ mỗi phiên; mở state/history tương ứng | Hai session và một user khác nhau | Mỗi danh tính chỉ đọc hội thoại thuộc mình; ID phiên không cho phép đọc chéo | Critical | Security/Authorization | Not Run |
| TC-042 | Chat Staff | Chặn role không phải Staff và thao tác sai quyền | Guest, Customer, Staff A/B | Mở inbox bằng Customer; Staff A claim; Staff B claim cùng thread; thử gửi khi chưa claim | Cùng conversation ID | Customer không đọc inbox; claim cạnh tranh có một bên được nhận và bên còn lại conflict; chỉ Staff có quyền xử lý mới gửi được | High | Security/Concurrency | Not Run |
| TC-043 | Chat | Tin trùng, rỗng/quá dài và giới hạn gửi | Phiên chat hợp lệ | Gửi cùng client message ID hai lần; gửi rỗng/quá giới hạn và vượt rate limit | ID lặp, text boundary và payload sai | Tin lặp không nhân đôi; dữ liệu ngoài validation/rate limit bị từ chối | Medium | Negative/Boundary | Not Run |
| TC-044 | Chat ảnh | Gửi ảnh hợp lệ và từ chối ảnh giả/quá cỡ | Guest và Staff có hội thoại | Gửi JPG/PNG; thử file giả extension, định dạng khác và vượt giới hạn | Ảnh thật; file sai; file > giới hạn source | Chỉ ảnh được chuẩn hóa hợp lệ được lưu; ảnh chỉ đọc theo quyền hội thoại và Staff role | High | Security/File | Not Run |

### 7.8. Blog và kiểm thử bảo mật tổng hợp (TC-045–TC-047)

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-045 | Blog | Đọc bài hợp lệ và truy cập slug không tồn tại | Nội dung blog trong output app | Mở `/Blog`; mở slug hợp lệ và slug lạ | Slug đã có/chưa có | Danh sách/bài hợp lệ hiển thị; slug lạ trả Not Found | Low | Functional | Not Run |
| TC-046 | Bảo mật | Kiểm tra anti-forgery ở POST thay đổi dữ liệu | Các form có token trong môi trường thử | Gửi POST thay đổi profile, catalog, voucher hoặc order thiếu/sai token | Request không token | Request bị từ chối ở action có `ValidateAntiForgeryToken`/`AutoValidateAntiforgeryToken` | High | Security/CSRF | Not Run |
| TC-047 | Bảo mật | Kiểm tra dữ liệu đầu vào và không dùng GET để ghi | App và DB thử; có proxy/devtools | Gửi payload HTML/chuỗi đặc biệt vào trường text; gửi GET đến URL thao tác ghi nếu có | `<script>`, chuỗi SQL dạng dữ liệu, GET mutation | Đầu vào được validate/encode theo ngữ cảnh; truy vấn không thực thi chuỗi thành SQL; GET không làm thay đổi dữ liệu | High | Security/Input Validation | Not Run |

### 7.9. Thiết kế bằng mẫu, gửi lại thiết kế và cảnh báo file (TC-048–TC-059)

**PIC GD5-04** | Nguyễn Văn Trường

Văn Trường phụ trách TC-048 đến TC-059 trên nhánh Studio, quyết định phần mã giữ lại khi tích hợp, kiểm tra file theo từng dòng giỏ và đối chiếu kết quả sau sửa. TC-055 và TC-056 cần ghi riêng kết quả khi chạy.

Dùng bộ file thử tại `C:\Temp\kiemthu\mau`. Ghi tên mẫu, quy cách, số mặt và mã dòng giỏ để phân biệt các thiết kế cùng sản phẩm. Kế hoạch bổ sung mẫu Tên nổi bật ở TC-048 và bước đối chiếu bản xem trước 2D ở TC-049, TC-056 cho lượt kế tiếp.

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-048 | Ichigo Studio | Trang Studio dẫn sang sản phẩm với mẫu đã chọn | Chưa cần đăng nhập | Mở menu Studio; lọc Custom Badge; chọn lần lượt Viền nổi và Tên nổi bật bằng nút Dùng mẫu này | Viền nổi (`khung-vien`) và Tên nổi bật | Sang `/Products/custom-badge`; khung Studio hiển thị đúng tên của từng mẫu đã chọn | Medium | Functional/UI | Not Run |
| TC-049 | Ichigo Studio | Gắn thiết kế mẫu vào ô file ở trang sản phẩm | Đang ở trang Custom Badge | Chọn 44 mm; Studio tự mở; gõ chữ, mở tab Xem trên sản phẩm, kiểm tra bản xem trước rồi bấm Dùng thiết kế này | Chữ `ICHIGO`, ảnh `anh-vuong.jpg` nếu mẫu cần ảnh | Bản xem trước 2D hiển thị đúng nội dung vừa nhập. Ô Mặt trước ghi "Đã chọn file: ichigo-studio-..."; khung Studio có ảnh thu nhỏ Đã gắn và nút Sửa thiết kế mẫu | High | Functional/UI | Not Run |
| TC-050 | Ichigo Studio | Khôi phục thiết kế mẫu sau bước đăng nhập | Chưa đăng nhập; đã gắn mẫu như TC-049 | Bấm Thêm vào giỏ hàng; đăng nhập Customer | Tài khoản Customer demo | Quay lại trang 44 mm; ô Mặt trước có lại file; thông báo khôi phục hiện dạng toast; dòng "vui lòng chọn lại file" bị ẩn | High | Functional/Integration | Not Run |
| TC-051 | Ichigo Studio | Đổi quy cách khác khổ thì bỏ file Studio, giữ file tự chọn | Đã gắn mẫu ở 44 mm | Đổi sang 58 mm; chọn lại 44 mm, tự chọn file rồi đổi 58 mm | `file-in-huy-hieu-44mm.png` | File Studio bị bỏ, hiện cảnh báo dạng toast màu cam; file tự chọn được giữ | Medium | Functional/Boundary | Not Run |
| TC-052 | Giỏ hàng | Thêm vào giỏ kèm thiết kế mẫu, nhiều thiết kế cho cùng quy cách | Customer đăng nhập | Làm mẫu A, thêm vào giỏ; làm mẫu B cùng 44 mm, thêm vào giỏ | Mẫu Tên nổi bật, Neon | Giỏ có 2 dòng 44 mm, mỗi dòng một file khác nhau, mỗi dòng "Đã đủ 1 thiết kế" | High | Functional/Database | Not Run |
| TC-053 | Giỏ hàng | Thiết kế bằng mẫu và tải file trong giỏ cho sản phẩm 2 mặt | Thêm nhanh Photocard Set 2 mặt từ danh sách | Mặt trước: Thiết kế bằng mẫu; mặt sau: chọn file | `anh-chan-dung.jpg`, `file-in-photocard-55x85mm.png` | Hai file tự tải lên; dòng ghi "Đã đủ 2 thiết kế" | High | Functional/Integration | Not Run |
| TC-054 | Checkout | Chặn gửi yêu cầu khi thiếu thiết kế, mở lại sau khi xóa dòng thiếu | Giỏ có một dòng đủ file và một dòng thiếu file | Bấm Tiếp tục gửi yêu cầu đặt in; xóa dòng thiếu file; bấm lại | Giữ lại dòng đủ file sau khi xóa dòng thiếu | Lần đầu bị chặn; sau khi xóa, nút thành liên kết `/Customer/Checkout` và mở được trang gửi yêu cầu | High | Functional/Regression | Not Run |
| TC-055 | File thiết kế | Xem file trong đơn, header bảo mật và tách quyền | Có đơn vừa tạo từ giỏ có file | Mở chi tiết đơn, bấm tên file PNG; xem Response Headers; dán đường dẫn ở tài khoản `khach2` | Đơn vừa tạo | Ảnh mở trực tiếp; có `Cache-Control: private, no-store`, `Content-Security-Policy: default-src 'none'; img-src 'self'; sandbox`, `X-Content-Type-Options: nosniff`; tài khoản khác nhận 404 | Critical | Security/Authorization | Not Run |
| TC-056 | File thiết kế | Khách gửi lại thiết kế, tạo revision mới | Đơn ở trạng thái RevisionRequired, file bị từ chối có lý do trên SQLite thử. Khi thiếu GD5-08, ghi rõ nếu dùng dữ liệu mô phỏng | Mở chi tiết đơn; chọn file mới hoặc Thiết kế bằng mẫu, đối chiếu bản xem trước; bấm Gửi thiết kế mới; truy vấn OrderItemRevisions | Lý do từ chối mẫu | Bản xem trước khớp file mới. Đơn về Chờ kiểm tra; revision 1 giữ Rejected, revision 2 Pending; báo giá cũ chuyển Superseded | Critical | Functional/Database | Not Run |
| TC-057 | File thiết kế | Hỏi lại khi ảnh tự chọn quá nhỏ so với khổ in | Customer đăng nhập | Chọn ảnh nhỏ ở trang sản phẩm và ở giỏ; thử cả hai nút của hộp hỏi | Huy hiệu 44 mm, ảnh 240 × 240 px ở trang sản phẩm và 200 × 200 px trong giỏ | Hộp "Ảnh này in ra sẽ bị mờ" nêu độ nét ước tính và kích thước nên dùng; ở giỏ, file chỉ tải lên sau khi chọn Vẫn dùng ảnh này; Chọn ảnh khác mở lại hộp chọn file | High | Functional/UX | Not Run |
| TC-058 | File thiết kế | Cảnh báo ảnh hơi nhỏ hoặc lệch tỉ lệ | Customer đăng nhập | Chọn ảnh ở trang Photocard Set 1 mặt | Ảnh 500 × 800 px | Toast màu cam nêu khoảng 215 dpi và kích thước nên dùng 697 × 1051 px; vẫn cho dùng | Medium | Functional/UX | Not Run |
| TC-059 | Thông báo | Thông báo chung và câu kiểm tra dữ liệu tiếng Việt | Customer đăng nhập | Thêm vào giỏ (TempData); xóa dòng giỏ; gửi hồ sơ với họ tên trống và số điện thoại sai | Họ tên rỗng, `abc` | Thông báo hiện dạng toast thống nhất, dòng cũ trong trang bị ẩn; lỗi hồ sơ hiện bằng tiếng Việt | Medium | UI/Localization | Not Run |

<a id="truong-voucher"></a>

### 7.10. Mã ưu đãi ở bước gửi yêu cầu đặt in (TC-060 đến TC-064)

**PIC GD5-17** | Nguyễn Văn Trường

Văn Trường chốt quy tắc kiểm tra mã, rà soát phần lưu mã vào đơn và duyệt TC-060 đến TC-064. Claude hỗ trợ thực thi trên môi trường thử. Khi đối chiếu TC-063, ghi riêng kết quả tạo đơn, giá trị trong SQLite và mức giảm tính lại khi có báo giá.

Ứng với GD5-17-CK01 đến CK05. Dùng 4 mã trong dữ liệu demo: `ICHIGO10` (giảm 10%, tối thiểu 100.000 ₫, tối đa 30.000 ₫), `GIAM50K` (tối thiểu 300.000 ₫), `HETHAN10` (đã hết hạn), `TAMNGUNG` (tạm ngừng). Tài khoản `customer@demo.ichigo.test` có giỏ đủ thiết kế.

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-060 | Voucher checkout | Kiểm tra mã hợp lệ và hiện mức giảm dự kiến | Giỏ có tiền hàng tham khảo từ 100.000 ₫ | Mở `/Customer/Checkout`; nhập `ichigo10` (chữ thường); bấm Kiểm tra mã | `ichigo10` | Báo mã hợp lệ; tóm tắt có dòng "Giảm dự kiến (mã ICHIGO10)" bằng 10% tiền hàng, không quá 30.000 ₫ | High | Functional | Not Run |
| TC-061 | Voucher checkout | Mã không tồn tại, hết hạn, tạm ngừng | Như TC-060 | Lần lượt kiểm tra 3 mã; sau đó gửi yêu cầu với mã `HETHAN10` | `KHONGCO`, `HETHAN10`, `TAMNGUNG` | Mỗi mã báo đúng lý do; không hiện dòng giảm; gửi yêu cầu bị chặn ở ô mã, đơn không được tạo, dữ liệu đã nhập được giữ | High | Negative | Not Run |
| TC-062 | Voucher checkout | Chưa đạt giá trị tối thiểu | Giỏ có tiền hàng dưới 300.000 ₫ | Kiểm tra `GIAM50K` | `GIAM50K` | Báo "Tiền hàng chưa đạt giá trị tối thiểu của mã"; không hiện dòng giảm | Medium | Boundary | Not Run |
| TC-063 | Voucher checkout | Gửi yêu cầu với mã hợp lệ, mã chuyển sang trang báo giá | Như TC-060; địa chỉ giao hàng hợp lệ | Gửi yêu cầu với `ICHIGO10`; mở chi tiết đơn; kiểm tra cột `RequestedVoucherCode` trong SQLite | `ICHIGO10` | Đơn được tạo; chi tiết đơn ghi mã đã chọn; `Orders.RequestedVoucherCode = ICHIGO10`; khi có báo giá, ô mã được điền sẵn và mã được tính lại theo báo giá | High | Integration | Not Run |
| TC-064 | Voucher checkout | Bỏ trống mã và sửa mã sau khi bị báo lỗi | Như TC-061 | Gửi với mã sai, xóa mã rồi gửi lại; thử một lần không nhập mã | Mã rỗng | Bỏ trống thì gửi bình thường; sau khi xóa mã sai thì gửi được; không có mã nào được lưu vào đơn | Medium | Functional | Not Run |

<a id="truong-chat"></a>

### 7.11. Chuyển hội thoại, báo tin mới và trả về hàng chờ (TC-065 đến TC-068)

**PIC GD5-20** | Nguyễn Văn Trường

Văn Trường duyệt kịch bản và kiểm tra logic phân quyền. TC-065 theo dõi khách đăng nhập trong cùng phiên trình duyệt. TC-041 kiểm tra cách ly giữa các phiên độc lập. Với TC-067, ghi rõ lượt dùng một tài khoản nhận lại và lượt dùng hai nhân viên khác nhau.

Bổ sung cho TC-040 đến TC-044 sau lượt rà soát logic GD5-20. Dùng `customer@demo.ichigo.test` và `staff@demo.ichigo.test`, chạy lần lượt trên cùng trình duyệt hoặc hai trình duyệt.

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-065 | Chat | Khách chat khi chưa đăng nhập rồi đăng nhập vẫn giữ hội thoại | Trình duyệt chưa đăng nhập | Mở chat từ trang sản phẩm, gửi 1 tin; đăng nhập Customer; mở lại chat; xem bảng `ChatConversations` | Tin "Hỏi trước khi đăng nhập" | Tin cũ hiện trong khung chat của tài khoản; hội thoại khách vãng lai không còn trong hộp thư Staff; cookie `Ichigo.ChatGuest` bị xóa | High | Functional/Integration | Not Run |
| TC-066 | Chat | Khách thấy số tin mới khi khung chat đang đóng | Customer có hội thoại; Staff đã nhận | Customer đóng khung chat; Staff trả lời; chờ tối đa 30 giây hoặc tải lại trang | 1 tin trả lời của Staff | Nút "Chat với nhân viên" hiện số 1; mở khung thì số biến mất; tải lại trang không hiện lại | Medium | Functional/UI | Not Run |
| TC-067 | Chat Staff | Trả hội thoại về hàng chờ | Staff A đang phụ trách một hội thoại | Staff A bấm Trả về hàng chờ; Staff B (hoặc A) nhận lại | Conversation ID của hội thoại | Hội thoại về trạng thái Chờ nhận; Staff khác nhận được; người không phụ trách gọi `Release` nhận lỗi 409 | Medium | Functional/Authorization | Not Run |
| TC-068 | Chat | Khách thấy trạng thái xử lý câu hỏi | Customer có hội thoại | Quan sát dòng trạng thái khi: chưa ai nhận, Staff đã nhận, Staff đánh dấu đã giải quyết; khách gửi tiếp | Hội thoại thử | Hiện đúng 3 trạng thái; gửi tiếp sau khi đã giải quyết thì hội thoại mở lại và về hàng chờ | Low | UI | Not Run |

### 7.12. Admin/Staff lập Quote và snapshot giao hàng (TC-069 đến TC-074)

Các ca này kiểm tra luồng `/Admin/Quotes` (quyền Admin hoặc Staff), chạy trên SQLite riêng. Staff chỉ được thao tác Quote; không suy ra quyền Staff với các trang Admin khác. Không dùng biểu phí production làm fixture.

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-069 | Admin/Staff Quote | Kiểm tra quyền và anti-forgery | Có Guest, Customer, Staff và Admin; Order đủ điều kiện | Mở danh sách/biên tập bằng từng role; gửi POST thiếu token | Cookie role; POST không token | Chỉ Admin/Staff được lập Quote; Guest/Customer bị chặn; POST thiếu token bị từ chối | Critical | Security/Authorization | Not Run |
| TC-070 | Quote shipping | Quote đầu dùng Order snapshot cho GHN và non-GHN; xử lý phí 0 | Có đơn với snapshot code/fee hợp lệ và latest revision đã duyệt | Gửi Quote đầu; đối chiếu Quote, QuoteItems và tổng | `GHN-*` fee 0; mã khác fee snapshot khác biểu phí hiện hành | Quote giữ đúng code/fee từ Order, kể cả phí 0; total = subtotal − discount + phí | Critical | Integration/Boundary | Not Run |
| TC-071 | Quote shipping | Chặn đơn thiếu snapshot, không fallback | Có đơn lịch sử không có code/fee snapshot và revision đã duyệt | Thử gửi Quote đầu | Snapshot NULL | Không tạo Quote; hiện lỗi cần xử lý snapshot, không đọc biểu phí hiện hành để thay thế | Critical | Negative/Database | Not Run |
| TC-072 | Quote revision | Địa chỉ mới có phí mới, không sửa Order snapshot | Có Quote Sent và cấu hình GHN/ShippingSettings cho địa chỉ khác | Tạo revision với địa chỉ giao hàng mới; so sánh Order, Quote cũ/mới | Địa chỉ resolve sang region khác | Revision mới lưu địa chỉ/code/fee mới; Quote cũ và Order shipping snapshot không đổi | Critical | Integration/History | Not Run |
| TC-073 | Quote revision | Địa chỉ không đổi giữ phí; nhiều revision không ghi đè lịch sử | Có Quote Sent; biểu phí đã đổi sau Quote trước | Tạo revision không đổi địa chỉ, rồi tạo revision tiếp theo | Cùng địa chỉ; fee live khác snapshot Quote | Fee cũ được giữ khi địa chỉ không đổi; version tăng; quote trước Superseded, mỗi version giữ độc lập địa chỉ/phí | High | Regression/History | Not Run |
| TC-074 | Voucher/Payment | Voucher, Accept Quote và Payment dùng cùng revision | Quote Sent có voucher hợp lệ và QuoteItems đầy đủ; test user sở hữu Order | Preview/recheck voucher; Accept; tạo Payment mô phỏng; đối chiếu IDs/tổng | Quote revision Vn | Voucher recheck dùng subtotal/fee của Vn; chỉ Vn được Accepted; Payment.QuoteId/Amount khớp Vn và TotalAmount | Critical | Integration/Financial | Not Run |

**Kiểm thử lại GD5-10 trong đợt 13/12.** Nguyễn Văn Trường phụ trách đối chiếu TC-031 đến TC-034 tại mục 7.5. Claude hỗ trợ chạy trên dữ liệu thử. Văn Trường rà soát kết quả, quyết định các lỗi cần sửa và trực tiếp commit, push phần thay đổi thuộc phạm vi của mình. Xem [kết quả từng ca](TEST_RESULTS.md#truong-1312).

### 7.13. Thông báo trạng thái đơn hàng (GD5-18 / F38)

Chạy `tests/gd5-18/order_notifications.py` sau khi build Debug ứng dụng, với .NET 10, `dotnet-ef` và Python có Playwright. Dùng Chromium của Playwright hoặc đặt `ICHIGO_TEST_CHROME` tới Chrome đã cài. Bộ kiểm thử tự tạo SQLite tạm, chạy migration và đăng nhập bằng các tài khoản thử trên Kestrel.

| Mã ca | Thao tác | Kết quả mong đợi |
|---|---|---|
| GD5-18-TC01 | Nâng DB thử đã có đơn và lịch sử từ migration GD5-08. | Lịch sử giữ nguyên, tạo bảng dấu đã đọc và các khóa hợp lệ. |
| GD5-18-TC02 | Tách phiên Customer A, B, Guest, Staff và Admin. | A/B chỉ xem thông báo của mình. Guest, Staff và Admin bị từ chối ở danh sách, số chưa đọc và POST. |
| GD5-18-TC03 | Đọc lại danh sách, phân trang, thử mã đơn chứa ký tự HTML và một dòng chỉ có ghi chú. | Tối đa 20 mục/trang, sắp theo thời điểm và ID giảm dần. Mã được encode, ghi chú nội bộ vắng khỏi danh sách và GET giữ nguyên DB. |
| GD5-18-TC04 | Gửi POST thiếu token, gửi ID thuộc khách khác hoặc ID lịch sử có trạng thái giữ nguyên. | Thiếu token trả 400. Hai ca còn lại trả 404 và giữ nguyên bảng dấu đã đọc. |
| GD5-18-TC05 | Staff chuyển đơn từ đang sản xuất sang đang giao qua endpoint F28, rồi chuyển tab Customer từ ẩn sang hiện. | Có một thông báo mới. Polling tạm dừng khi ẩn, cập nhật khi hiện và lặp sau 30 giây. |
| GD5-18-TC06 | Gửi hai POST đánh dấu cùng một ID đồng thời, sau đó đăng xuất và đăng nhập lại. | Lưu đúng một dấu đã đọc, giữ thời điểm đọc đầu tiên và số chưa đọc giảm đúng. |
| GD5-18-TC07 | Mở danh sách ở 375, 768 và 1440 px. Dùng bàn phím mở chuông. | Chuông và các thao tác nằm trong màn hình, không có cuộn ngang, trạng thái trống rõ ràng. |

### 7.14. Phí giao hàng qua Giao Hàng Nhanh (TC-075 đến TC-078)

Chạy trên môi trường thử nghiệm của GHN (`dev-online-gateway.ghn.vn`) với Token và ShopId của tài khoản thử, đặt bằng biến môi trường. Chỉ gọi API danh mục địa chỉ và tính phí, không tạo vận đơn. Cách cấu hình ở [GHN-SHIPPING.md](GHN-SHIPPING.md).

| Test Case ID | Module | Nội dung kiểm thử | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào | Kết quả mong đợi | Priority | Test Type | Initial Status |
|---|---|---|---|---|---|---|---|---|---|
| TC-075 | Shipping GHN | Tải danh mục địa chỉ mới từ GHN | Có `Ghn__Token`, `Ghn__ShopId`; Customer có giỏ hợp lệ | Mở `/Customer/Checkout`; mở ô tỉnh/thành; chọn Hồ Chí Minh | Tỉnh Hồ Chí Minh | Ô tỉnh có 34 tỉnh/thành; chọn Hồ Chí Minh thì ô phường/xã có danh sách phường của Hồ Chí Minh; không còn ô tỉnh 63 địa phương cũ | High | Integration | Not Run |
| TC-076 | Shipping GHN | Tính phí theo địa chỉ và cập nhật tổng dự kiến | Như TC-075 | Chọn phường, nhập số nhà và tên đường; lặp lại với Hà Nội và Đà Nẵng | Phường Bến Thành (TP.HCM), Phường Hoàn Kiếm (Hà Nội), một phường của Đà Nẵng | Mỗi địa chỉ có phí GHN riêng; tổng dự kiến bằng tiền hàng cộng phí; chưa có phí thì nút gửi bị khóa | High | Integration | Not Run |
| TC-077 | Shipping GHN | Chặn địa chỉ không hợp lệ ở server | Như TC-075 | Gửi ước tính và gửi yêu cầu với phường thuộc tỉnh khác; ước tính khi chưa nhập địa chỉ | Mã phường TP.HCM với tỉnh Hà Nội; địa chỉ rỗng | Báo phường không thuộc tỉnh; báo cần nhập số nhà, tên đường; không tạo đơn | High | Negative/Security | Not Run |
| TC-078 | Shipping GHN | Lưu phí GHN vào đơn | Như TC-076 | Gửi yêu cầu với địa chỉ hợp lệ; xem trang xác nhận, chi tiết đơn và bảng `Orders` | Phường Bến Thành, 123 Nguyễn Huệ | Đơn lưu `ShippingRegionCodeSnapshot = GHN-<mã phường>`, phí bằng phí GHN tính lại ở server, tỉnh và phường theo tên GHN | High | Integration/Database | Not Run |

## 8. Kiểm thử bảo mật

Các TC-008–TC-012, TC-016, TC-019, TC-025, TC-030, TC-036, TC-041–TC-044 và TC-046–TC-047 tập trung vào xác thực, quyền role, quyền sở hữu dữ liệu, CSRF, upload riêng tư, validation và truy vấn. Chạy bằng tài khoản thử tách role; so sánh cả response HTTP lẫn dữ liệu SQLite sau request. Không dùng dữ liệu cá nhân thật và không kết luận an toàn tuyệt đối chỉ dựa trên bộ ca này.

## 9. Tiêu chí bắt đầu và kết thúc

### 9.1. Bắt đầu

- Source/commit cần kiểm thử được xác định; build ứng dụng thành công theo quy trình nhóm.
- Có database SQLite dùng riêng, migration tương ứng đã được áp dụng, dữ liệu chuẩn bị và cách khôi phục.
- Có tài khoản thử theo role; cấu hình phí ship, sản phẩm/quy cách, quote/payment, đơn hàng và file cần cho ca đã chuẩn bị.
- Host chạy ở cấu hình đã ghi; thư mục upload riêng, anti-forgery và Identity hoạt động.
- Không còn lỗi chặn khiến không thể thực thi luồng trong phạm vi; mọi giới hạn được ghi nhận.

### 9.2. Kết thúc đợt

- Tất cả test case trong đợt được ghi Passed, Failed, Blocked hoặc Not Run kèm người chạy, ngày, môi trường và bằng chứng.
- Lỗi Critical/High được phân loại và có quyết định xử lý/miễn trừ của nhóm; lỗi Blocked/Not Run có lý do.
- Luồng ưu tiên cao được thực thi lại sau sửa lỗi; không suy diễn tiêu chí này thành kết quả hiện tại.
- QA/Integration tổng hợp rủi ro còn lại để nhóm quyết định sẵn sàng nghiệm thu.

## 10. Phân công kiểm thử

Theo `PROJECT_PLAN.md`, GD6 (kiểm thử và tổng hợp kết quả) do **Minh Phát, Gia Khang và cả nhóm** phụ trách. Minh Phát lập kế hoạch và tổng hợp; Gia Khang hỗ trợ QA/Integration; thành viên phụ trách module phối hợp chuẩn bị dữ liệu, giải thích quy tắc và xử lý lỗi. `PROJECT_PLAN.md` không chỉ định người chạy từng module, vì vậy nhóm cần xác nhận phân công ca cụ thể trước đợt thực thi. Không thay đổi người phụ trách đã ghi trong kế hoạch dự án.

## 11. Quản lý lỗi

Mỗi lỗi được ghi vào công cụ theo dõi của nhóm hoặc `TEST_RESULTS.md` với tối thiểu: Bug ID, Test Case ID, module, tiêu đề/mô tả, commit và môi trường, tiền điều kiện, bước tái hiện, kết quả thực tế, kết quả mong đợi, ảnh/log/response đã loại bỏ bí mật, severity (Critical/High/Medium/Low), người phụ trách theo phân công dự án và trạng thái (New/Assigned/In Progress/Fixed/Retest/Closed/Deferred). Lỗi sửa xong cần chạy lại ca gốc và regression liên quan; không ghi Closed nếu chưa xác minh.

## 12. Quản lý kết quả kiểm thử

Khi thực thi, cập nhật trạng thái trong bản ghi kết quả tương ứng:

- **Passed:** kết quả thực tế khớp mong đợi, có bằng chứng.
- **Failed:** kết quả khác mong đợi, tạo bug liên kết.
- **Blocked:** không thể chạy do phụ thuộc/môi trường/lỗi chặn; nêu lý do.
- **Not Run:** chưa thực thi.

Mọi case trong bảng mục 7 bắt đầu bằng **Not Run**. Không đánh dấu từ nội dung tài liệu cũ hoặc kết quả của commit khác; ghi commit SHA và thời điểm chạy. `docs/TEST_RESULTS.md` là nơi nhóm ghi kết quả sau khi thực thi.

## 13. Lịch trình kiểm thử

`PROJECT_PLAN.md` đặt kiểm thử và tổng hợp kết quả tại **Giai đoạn 6 (GĐ6)**, sau phát triển/tích hợp GĐ4–GĐ5; rà soát độc lập và sửa lỗi ở GĐ7. Tài liệu không cho ngày bắt đầu/kết thúc cụ thể. Lịch dự kiến cần nhóm xác nhận:

| Đợt | Nội dung | Mốc |
|---|---|---|
| Chuẩn bị | Chốt commit, cấu hình database, seed, role, file và smoke check môi trường | Đầu GĐ6 |
| Chức năng chính | Chạy catalog, tài khoản, giỏ, checkout, order/quote/payment và quyền | Trong GĐ6 |
| Quản trị và tích hợp | Chạy Admin, review, chat, bảo mật và responsive; ghi bug | Trong GĐ6 |
| Regression/tổng hợp | Chạy lại ca lỗi đã sửa, ghi kết quả và rủi ro còn lại | Cuối GĐ6, chuyển đầu vào GĐ7 |

## 14. Ghi chú nhất quán tài liệu và source

1. **Staff đơn hàng:** source có luồng Admin/Staff lập và gửi Quote ở `/Admin/Quotes`, yêu cầu revision mới nhất đã duyệt. Luồng Staff duyệt thiết kế và cập nhật trạng thái đơn vẫn chưa có; không suy ra từ khả năng lập Quote.
2. **Dashboard và pre-order:** kế hoạch ghi GD5-11/GD5-12 chưa làm; model hoặc ERD không được coi là bằng chứng có giao diện/luồng thực thi. Dashboard, batch UI, gom đơn và CSV chưa được test trong phiên bản này.
3. **Mockup 2D:** yêu cầu/quy trình nhắc xem mockup; source hiện có upload file riêng, nhưng không tìm thấy chức năng dựng mockup 2D. TC upload không bao hàm mockup.
4. **Thanh toán:** source cho phép mô phỏng outcome; có adapter VNPay/MoMo. Giữ ca mô phỏng để hồi quy và kiểm thử sandbox riêng trước khi kết luận giao dịch thật.
5. **Hủy đơn:** business workflow/REQUIREMENTS chỉ nêu hủy theo điều kiện đã thống nhất, không đặc tả đầy đủ chi tiết từng trạng thái. Kế hoạch áp dụng quy tắc bảo thủ đã được xác nhận cho GD5-09: chỉ hủy đơn chưa thanh toán, chưa sản xuất, không còn Payment Pending; payment cũ nếu có phải Failed/Cancelled/Expired. Nhóm cần đối chiếu lại implementation và quyết định nghiệp vụ trước nghiệm thu.
6. **Phí ship và cấu hình demo:** có `ShippingRegionResolver` và cấu hình vùng phát triển; kết quả phụ thuộc dữ liệu cấu hình/seed. Cần cố định bộ dữ liệu thử, không coi phí demo là tích hợp vận chuyển ngoài.
7. **Đánh giá:** `PROJECT_PLAN.md` không liệt kê GD5-16 nhưng source và `TEST_RESULTS.md` có module đánh giá; đưa vào phạm vi vì có controller/service thực thi. Điều kiện chính xác cần theo `ProductReviews` hiện tại.
8. **Voucher:** `docs/AGENTS.md` cũ nêu không tự triển khai voucher, nhưng source hiện tại có `VouchersController`, `QuoteVouchers` và customer actions; ghi nhận sự lệch phiên bản tài liệu, kế hoạch kiểm thử theo code hiện hữu và changelog.
9. **Environment/test framework:** hai project `CartChecks`/`CheckoutChecks` là executable target `net10.0` tham chiếu ứng dụng, không khai báo xUnit/NUnit. Không khẳng định một suite tự động theo framework hoặc kết quả đã chạy.
10. `PROJECT_PLAN.md` có một số trạng thái công việc cũ chưa đồng nhất với source/changelog. Kế hoạch này mô tả khả năng dựa trên source có đường xử lý, đồng thời ghi rõ module chưa có luồng. Cần nhóm cập nhật tài liệu tiến độ ở đợt riêng; file này không sửa tài liệu khác.

## Ghi chú cập nhật cho baseline 15/12/2026

TC-069–TC-074 dành cho Quote; TC-075–TC-078 dành cho GHN, không dùng lại mã. Các `Initial Status: Not Run` là trạng thái khi lập kế hoạch, không phủ nhận các kết quả có ngày và baseline trong [TEST_RESULTS.md](TEST_RESULTS.md). `ShippingFees` là bảng lịch sử đã được thay bằng `ShippingSettings`/GHN; fixture phí phải cô lập khỏi production. Ca POST Quote thiếu `Form.Lines` thuộc hồi quy 01D, phải trả validation và không tạo Quote. CheckoutChecks, CartChecks, GD5-18, VNPay/MoMo và security cần báo riêng phạm vi thực thi; không cộng số ca trùng giữa các chế độ.
