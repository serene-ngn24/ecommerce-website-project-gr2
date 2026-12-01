# Kiến trúc hệ thống — Ichigo Printing

| Thông tin | Nội dung |
|---|---|
| Cập nhật | 01/12/2026 |
| Trạng thái | Thiết kế sau phản biện GD2-06, chờ nhóm nghiệm thu |
| Phạm vi | Ứng dụng đặt in theo Make-to-Order kết hợp Pre-order |
| Thiết kế dữ liệu | [DATABASE_DESIGN.md V2.2](DATABASE_DESIGN.md) |

## 1. Nền tảng đã thống nhất

| Thành phần | Công nghệ |
|---|---|
| Ứng dụng web | ASP.NET Core MVC |
| Runtime | .NET 10 LTS |
| Truy cập dữ liệu và migration | Entity Framework Core và EF Core Migrations |
| Cơ sở dữ liệu | SQLite |
| Xác thực và phân quyền | ASP.NET Core Identity, Role-based Authorization và kiểm tra quyền sở hữu ở server |

Bảng trên áp dụng cho thiết kế backend theo quyết định PB-08. README mô tả bản frontend Buổi 1–3 bằng HTML, CSS, JavaScript và localStorage. Trong thiết kế MVC, giỏ hàng cá nhân được quản lý theo tài khoản qua `CartItems`. [README.md](../README.md) · [DATABASE_DESIGN.md, mục 1 và 4](DATABASE_DESIGN.md)

## 2. Tổ chức ứng dụng MVC

Luồng xử lý dữ liệu: `Browser → Controller → Service → DbContext → SQLite`. Với yêu cầu cần trả giao diện, Controller chuyển dữ liệu hiển thị cho View để render phản hồi.

| Thành phần | Trách nhiệm |
|---|---|
| Controller | Tiếp nhận yêu cầu, áp dụng xác thực/phân quyền tại điểm vào, kiểm tra dữ liệu đầu vào và gọi Service. Chọn View hoặc phản hồi phù hợp theo kết quả. |
| View | Hiển thị dữ liệu, biểu mẫu, trạng thái và lỗi. Việc hiển thị hoặc ẩn thao tác trên giao diện chỉ hỗ trợ trải nghiệm. |
| Model và DbContext | Ánh xạ thực thể, khóa, quan hệ và ràng buộc theo V2.2. DbContext truy xuất và ghi dữ liệu qua Entity Framework Core. |
| Service | Áp dụng BR01–BR07, kiểm tra điều kiện nghiệp vụ và quyền sở hữu, điều phối ghi nhiều bảng, quy trình file và tương tác thanh toán khi có. |
| SQLite | Lưu dữ liệu quan hệ và thực thi PK, FK, CHECK, ràng buộc duy nhất và partial index theo thiết kế. |

### Khu vực chức năng và Areas

| Khu vực | Tổ chức chức năng |
|---|---|
| Công khai | Guest và người dùng đã đăng nhập xem nội dung công khai. Guest có thể đăng ký hoặc đăng nhập. |
| Customer | Tài khoản, giỏ, upload thiết kế, checkout, báo giá, thanh toán và theo dõi đơn cá nhân. |
| Staff | Khu vực nghiệp vụ cho tiếp nhận đơn, kiểm duyệt thiết kế, báo giá, tra cứu thanh toán, quản lý đợt và cập nhật tiến độ. |
| Admin | Khu vực quản trị cho danh mục, sản phẩm, quy cách, bảng giá, phí, voucher, tài khoản, phân quyền và thống kê. Admin cũng thực hiện các nghiệp vụ F22–F28 trong phạm vi quyền được cấp. |

Staff và Admin là các khu vực cần kiểm soát quyền theo mục 12.6 của thiết kế CSDL. Cách ánh xạ sang MVC Areas, tên Area, route, cấu trúc thư mục và tên lớp Controller, Service, DbContext hoặc View cụ thể còn chờ nhóm xác nhận. [REQUIREMENTS.md, mục 3–4](REQUIREMENTS.md) · [DATABASE_DESIGN.md, mục 9 và 12.6](DATABASE_DESIGN.md)

### Trách nhiệm nghiệp vụ tại Service

Các dòng dưới đây mô tả ranh giới xử lý theo yêu cầu. Tên lớp và cách nhóm các trách nhiệm vào mã nguồn còn chờ thiết kế triển khai.

| Nhóm nghiệp vụ | Trách nhiệm |
|---|---|
| Danh mục và quy cách | Truy xuất sản phẩm công khai, hỗ trợ tìm kiếm/lọc, cung cấp giá tham khảo và thông tin mockup theo sản phẩm/quy cách. |
| Giỏ, thiết kế và checkout | Kiểm tra Customer sở hữu giỏ, nhận và kiểm tra file theo mặt in, xác minh quy cách/số lượng. Checkout tạo đơn, revision và liên kết file trong cùng transaction. |
| Kiểm duyệt, revision và báo giá | Kiểm tra quyền của người xử lý, ghi kết quả duyệt và lý do nếu từ chối, kiểm tra revision hiện hành, gửi báo giá đủ dòng đơn và ghi xác nhận của Customer sở hữu đơn. |
| Phí, voucher, thanh toán và hủy | Tính phí và mức giảm khi lập báo giá, kiểm tra lại điều kiện trước khi tạo giao dịch theo báo giá đã xác nhận, xác minh kết quả ở server, xử lý idempotency, lượt giữ voucher và đối soát. Kiểm tra điều kiện hủy tại mục 5. |
| Gom đợt và tiến độ | Kiểm tra BR03, BR04 khi gom và khi đóng đợt, xuất theo báo giá/revision đã khóa, cập nhật trạng thái đơn và ghi lịch sử cùng transaction. |
| Quản trị và thống kê | Kiểm tra quyền Admin khi thay đổi cấu hình, sản phẩm, tài khoản và role. Đọc chỉ số quản trị từ dữ liệu giao dịch theo F35. |

Các thao tác đồng thời sử dụng `ConcurrencyToken` tại `Orders`, `CartItems` và `PreOrderBatches` theo thiết kế V2.2. Service kiểm tra quan hệ và điều kiện liên bảng như đủ file, đủ dòng báo giá, revision hiện hành và điều kiện gom. Tác động của lưu file hoặc xử lý với phương thức thanh toán nằm ngoài rollback của SQLite. [DATABASE_DESIGN.md, mục 6–9](DATABASE_DESIGN.md)

## 3. Xác thực, Identity và phân quyền

- Dùng ASP.NET Core Identity với khóa tài khoản `string`, hỗ trợ role `Customer`, `Staff` và `Admin`. `Guest` là người chưa xác thực. Thiết kế sử dụng `UserManager`, `SignInManager` và `RoleManager`, cơ chế băm và lockout của Identity, cùng kiểm tra `IsActive`. Đăng ký thông thường cấp `Customer`. Quyền Staff/Admin được cấp qua quản trị.
- Customer phải đăng nhập **trước khi upload thiết kế hoặc thao tác giỏ hàng cá nhân**, bao gồm thêm dòng giỏ, và trước checkout. Ở phía server, Customer chỉ upload vào chính giỏ hoặc yêu cầu thuộc tài khoản của mình và chỉ thao tác trên đơn của mình. Chỉ Customer sở hữu đơn xác nhận báo giá của đơn đó. [REQUIREMENTS.md, F12, F14–F16 và BR07](REQUIREMENTS.md) · [DATABASE_DESIGN.md, mục 9](DATABASE_DESIGN.md)
- Staff và Admin kiểm duyệt file, lập/gửi báo giá, tra cứu thanh toán, gom và đóng đợt, xuất danh sách và cập nhật tiến độ theo F22–F28 và quyền được cấp. Kiểm tra role cho từng thao tác và phạm vi dữ liệu khi truy xuất đơn hoặc file để xử lý. Quản trị tài khoản, role, cấu hình và thống kê F35 thuộc Admin. [REQUIREMENTS.md, F22–F35](REQUIREMENTS.md) · [user-roles.md](user-roles.md)
- Thiết kế dùng mô hình bảy bảng Identity dự kiến. `SchemaVersion`, `MaxLengthForKeys` và schema do cấu hình runtime/design-time sinh ra phải được xác nhận và đối chiếu khi chuẩn bị migration. [DATABASE_DESIGN.md, mục 4.7](DATABASE_DESIGN.md)

## 4. File thiết kế và quyền sở hữu

- File vật lý được lưu trong vùng riêng tư, ngoài vùng phục vụ công khai trực tiếp. SQLite lưu metadata và `StorageKey` do hệ thống tạo. Kiểm tra định dạng, MIME type, nội dung, dung lượng và quyền ở server. File được phục vụ qua luồng đã kiểm tra quyền. Vị trí lưu vật lý, cấu hình lưu trữ, giới hạn dung lượng/định dạng và thời hạn lưu chờ nhóm xác nhận.
- Mỗi `DesignFiles` thuộc đúng một `CartItems` hoặc `OrderItemRevisions`. Service kiểm tra khóa sở hữu, loại bản ghi đích và quyền ở mỗi lần ghi hoặc truy cập. Quyền Customer được xác định qua `CartItems.UserId` hoặc qua revision → dòng đơn → `Orders.UserId`. Staff/Admin chỉ truy cập file đơn theo quyền xử lý. Biết mã bản ghi hoặc `StorageKey` không đủ để được truy cập.
- Khi checkout hoặc tạo revision, có thể tái sử dụng `StorageKey` khi nội dung vật lý giữ nguyên. SQLite ghi liên kết metadata trong transaction nghiệp vụ. `Cascade` từ `CartItems` chỉ áp dụng cho metadata file tạm. Sau khi commit, trước khi xóa vật lý phải xác minh không còn bản ghi nào tham chiếu cùng `StorageKey` và kiểm soát việc tạo tham chiếu đồng thời. Khi rollback, giữ file còn được tham chiếu. File mới tồn dư hoặc lỗi xóa được xử lý theo quy trình dọn dẹp và kiểm tra lại tham chiếu. [DATABASE_DESIGN.md, mục 4.4.1, 6.9 và 9.4](DATABASE_DESIGN.md)

## 5. Vòng đời, pre-order và hủy đơn

1. Khách xem sản phẩm và quy cách. Customer đăng nhập trước khi upload hoặc thao tác giỏ cá nhân, rồi checkout để tạo `PendingReview`. Staff/Admin kiểm duyệt, yêu cầu revision nếu cần, rồi gửi báo giá. Customer xác nhận thiết kế và báo giá trước thanh toán.
2. Khi thanh toán hợp lệ đã được xác minh, đơn vào `Paid`. Staff/Admin kiểm tra BR03, BR04 và gom đơn đủ điều kiện vào đợt `Open` trong thời gian tiếp nhận. Đơn chuyển `Batched`. Khi đóng đợt, hệ thống kiểm tra lại các thành viên đang hoạt động và khóa dữ liệu sản xuất. Chỉ xuất danh sách từ đợt `Closed`, theo báo giá và revision đã khóa. Đơn `Batched` chỉ chuyển `InProduction` khi thuộc đợt `Closed` và đủ điều kiện chuyển sản xuất.
3. Staff/Admin cập nhật tiến độ sản xuất và giao hàng theo quyền. Customer theo dõi đơn của mình. Thay đổi trạng thái và bản ghi `OrderStatusHistory` đi cùng transaction.
4. Customer chỉ được hủy đơn chưa thanh toán của mình nếu đáp ứng điều kiện công bố và đã xác minh không còn giao dịch có khả năng thu tiền. `Pending` hoặc kết quả chưa rõ chặn hủy và giữ lượt voucher. Service kiểm tra lại điều kiện thanh toán khi ghi hủy, dùng transaction và kiểm tra đồng thời với xử lý thanh toán. Nếu tiền thực nhận đến sau hủy, ghi `ReceivedUnapplied`, đặt `ReconciliationStatus = Required` và giữ đơn ở `Cancelled`. Điều kiện hủy và quy trình hoàn tiền/thu thêm chi tiết còn chờ xác nhận. [DATABASE_DESIGN.md, mục 4.5.1 và 7–8](DATABASE_DESIGN.md)

## 6. Xác minh khi triển khai

Giữ 26 bảng và các ràng buộc V2.2. Khi có ứng dụng MVC, kiểm chứng migration, cấu hình EF Core/Identity, thực thi FK và CHECK, khóa ghép, partial unique index, seed data và xử lý đồng thời trên SQLite thực tế. Các tình huống ưu tiên gồm upload/giỏ đúng chủ sở hữu, cleanup file dùng chung, gom và đóng đợt, hủy khi thanh toán đang chờ và callback đến muộn. Phương thức thanh toán hoặc sandbox cụ thể còn chờ xác nhận. Đây là tài liệu thiết kế chờ triển khai và kiểm thử. [DATABASE_DESIGN.md, mục 6.12 và 10–12](DATABASE_DESIGN.md)
