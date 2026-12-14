# DATABASE DESIGN — ICHIGO PRINTING

| Thông tin | Nội dung |
|---|---|
| Tên dự án | Ichigo Printing |
| Học phần | Phát triển ứng dụng WEB/TMĐT |
| Đơn vị | Đại học Kinh tế Thành phố Hồ Chí Minh (UEH) |
| Ngày cập nhật | 08/12/2026 |
| Trạng thái | Nền V2.2 theo GD2-06, bổ sung ưu đãi trực tiếp theo GD5-17 |
| Hệ quản trị cơ sở dữ liệu | SQLite |
| ORM | Entity Framework Core |
| Nền tảng | ASP.NET Core MVC – .NET 10 LTS |
| Xác thực và phân quyền | ASP.NET Core Identity |

---

## Mục lục

1. Tổng quan thiết kế cơ sở dữ liệu
2. Cơ sở và nguyên tắc thiết kế
3. Danh sách các bảng dữ liệu
4. Thiết kế chi tiết từng bảng
5. Quan hệ giữa các thực thể
6. Ràng buộc và tính toàn vẹn dữ liệu
7. Quản lý trạng thái nghiệp vụ
8. Quy tắc nghiệp vụ
9. Bảo mật và phân quyền
10. Chiến lược migration
11. Chiến lược seed data
12. Sơ đồ ERD, kiểm tra thiết kế và giới hạn

---

## 1. Tổng quan thiết kế cơ sở dữ liệu

### 1.1. Giới thiệu

Ichigo Printing là website thương mại điện tử cung cấp dịch vụ đặt in K-pop goods theo thiết kế cá nhân hóa, hướng đến người hâm mộ K-pop, fanclub và fansite.

Hệ thống hoạt động theo mô hình sản xuất theo yêu cầu (Make-to-Order) kết hợp đặt hàng trước (Pre-order). Các yêu cầu đặt in được tiếp nhận, kiểm duyệt thiết kế, lập báo giá, xác nhận thanh toán và tổng hợp theo từng đợt trước khi chuyển thông tin đến xưởng sản xuất tại Hàn Quốc.

Cơ sở dữ liệu được thiết kế theo mô hình quan hệ nhằm hỗ trợ xuyên suốt quy trình đặt in, từ lựa chọn sản phẩm, tùy chỉnh quy cách đến quản lý thiết kế, báo giá, thanh toán, sản xuất và giao hàng.

### 1.2. Mục tiêu thiết kế

- Đáp ứng các yêu cầu chức năng và quy tắc nghiệp vụ của Ichigo Printing.
- Quản lý tập trung dữ liệu sản phẩm, khách hàng và giao dịch.
- Hỗ trợ nhiều quy cách in trên cùng một sản phẩm.
- Quản lý nhiều phiên bản thiết kế và báo giá.
- Bảo đảm chỉ các đơn hàng đủ điều kiện mới được đưa vào đợt pre-order.
- Ngăn việc sử dụng nhầm phiên bản thiết kế cũ trong quá trình sản xuất.
- Bảo toàn lịch sử giao dịch khi thông tin sản phẩm, giá và quy cách thay đổi.
- Bảo đảm tính toàn vẹn, nhất quán và bảo mật dữ liệu.
- Tạo nền tảng triển khai backend bằng ASP.NET Core MVC và Entity Framework Core.

### 1.3. Phạm vi thiết kế

Cơ sở dữ liệu bao gồm bảy nhóm chức năng:

- Nhóm A: Danh mục, sản phẩm và quy cách in.
- Nhóm B: Thông tin và hoạt động của khách hàng.
- Nhóm C: Giỏ hàng, đơn hàng và phiên bản yêu cầu đặt in.
- Nhóm D: Thiết kế và báo giá.
- Nhóm E: Thanh toán, phí vận chuyển và khuyến mãi.
- Nhóm F: Pre-order và tiến độ đơn hàng.
- Nhóm G: Tài khoản và phân quyền.

Các chức năng tích hợp trực tiếp API với xưởng sản xuất, chỉnh sửa đồ họa chuyên sâu, quản lý kho hàng phức tạp, marketplace và tự động hóa logistics không thuộc phạm vi thiết kế hiện tại.

F36 và F37 được xem xét trong các giai đoạn mở rộng theo kế hoạch của nhóm.

### 1.4. Công nghệ sử dụng

Nền tảng backend đã thống nhất theo PB-08 và được mô tả trong [ARCHITECTURE.md](ARCHITECTURE.md). Phương thức thanh toán hoặc sandbox cụ thể còn chờ xác nhận.

| Thành phần | Công nghệ | Vai trò |
|---|---|---|
| Framework | ASP.NET Core MVC | Xây dựng ứng dụng web |
| Runtime | .NET 10 LTS | Nền tảng thực thi |
| ORM | Entity Framework Core | Ánh xạ đối tượng và truy xuất dữ liệu |
| Database | SQLite | Lưu trữ dữ liệu quan hệ |
| Authentication | ASP.NET Core Identity | Xác thực tài khoản |
| Authorization | Role-based Authorization | Kiểm soát quyền truy cập |
| Migration | EF Core Migrations | Quản lý thay đổi cấu trúc database |
| ERD | dbdiagram.io | Biểu diễn mô hình dữ liệu |

### 1.5. Luồng xử lý dữ liệu

Browser → Controller → Service → DbContext → SQLite.

Trong đó:

- Controller tiếp nhận yêu cầu từ người dùng.
- Service xử lý quy tắc nghiệp vụ, kiểm tra dữ liệu và điều phối transaction.
- DbContext quản lý các thực thể và thực hiện truy xuất dữ liệu thông qua Entity Framework Core.
- SQLite lưu trữ dữ liệu và thực thi các ràng buộc quan hệ.
- ASP.NET Core Identity hỗ trợ xác thực và phân quyền người dùng.

Luồng xử lý thống nhất với [ARCHITECTURE.md, mục 2](ARCHITECTURE.md). Service áp dụng quy tắc nghiệp vụ và kiểm tra quyền sở hữu. SQLite thực thi các ràng buộc dữ liệu theo mục 6.

---

## 2. Cơ sở và nguyên tắc thiết kế

### 2.1. Tài liệu tham chiếu

| Tài liệu | Nội dung tham chiếu |
|---|---|
| REQUIREMENTS.md | Yêu cầu chức năng, phi chức năng và quy tắc nghiệp vụ |
| business-workflow.md | Quy trình đặt in, kiểm duyệt, báo giá và pre-order |
| user-roles.md | Vai trò và quyền hạn người dùng |
| PROJECT_PLAN.md | Phạm vi và kế hoạch phát triển |
| README.md | Tổng quan và hiện trạng dự án |
| Bảng phân công Giai đoạn 2 | Yêu cầu GD2-03 và GD2-04 |

Repository tham chiếu:

https://github.com/serene-ngn24/ecommerce-website-project-gr2

Tài liệu nghiệp vụ:

- https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/main/docs/REQUIREMENTS.md
- https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/main/docs/business-workflow.md
- https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/main/docs/user-roles.md
- https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/main/docs/PROJECT_PLAN.md

Tài liệu kỹ thuật:

- https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations
- https://learn.microsoft.com/en-us/ef/core/saving/concurrency
- https://learn.microsoft.com/en-us/ef/core/saving/transactions
- https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0
- https://www.sqlite.org/foreignkeys.html
- https://www.sqlite.org/partialindex.html

Repository tham chiếu được sử dụng để xác định nghiệp vụ và dữ liệu của giai đoạn trước. Cấu trúc JavaScript và localStorage không được xem là mô hình cơ sở dữ liệu chính thức của phiên bản ASP.NET Core MVC.

### 2.2. Nguyên tắc thiết kế

- Sử dụng mô hình cơ sở dữ liệu quan hệ.
- Áp dụng chuẩn hóa dữ liệu phù hợp, hướng đến dạng chuẩn thứ ba (3NF).
- Mỗi bảng phải có khóa chính xác định duy nhất bản ghi.
- Sử dụng khóa ngoại để bảo đảm tính toàn vẹn tham chiếu.
- Hạn chế lưu trữ dữ liệu trùng lặp không cần thiết.
- Sử dụng snapshot khi cần bảo toàn lịch sử giao dịch.
- Quản lý phiên bản thiết kế và báo giá thay vì ghi đè dữ liệu lịch sử.
- Hạn chế xóa cứng dữ liệu đã phát sinh giao dịch.
- Sử dụng transaction cho các thao tác liên quan đến nhiều bảng.
- Phân biệt ràng buộc database, kiểm tra nghiệp vụ tại Service và kiểm soát quyền truy cập.
- Tận dụng ASP.NET Core Identity thay vì xây dựng lại hệ thống tài khoản.
- Ưu tiên khả năng triển khai, bảo trì và kiểm thử phù hợp với quy mô đồ án.

### 2.3. Quy ước đặt tên

| Thành phần | Quy ước | Ví dụ |
|---|---|---|
| Tên bảng | PascalCase, ưu tiên danh từ số nhiều | Products |
| Tên thuộc tính | PascalCase | ProductName |
| Khóa chính | Id hoặc tổ hợp thuộc tính | Id; UserId, ProductId |
| Khóa ngoại | Tên thực thể tham chiếu + Id | ProductId |
| Thời điểm tạo | CreatedAt | CreatedAt |
| Thời điểm cập nhật | UpdatedAt | UpdatedAt |
| Trạng thái hoạt động | IsActive | IsActive |
| Trạng thái nghiệp vụ | Status hoặc tên trạng thái cụ thể | ReviewStatus |
| Dữ liệu lịch sử | Hậu tố Snapshot | ProductNameSnapshot |

Các bảng do ASP.NET Core Identity quản lý giữ nguyên quy ước của framework.

### 2.4. Quy ước kiểu dữ liệu

| Kiểu dữ liệu C# | Kiểu SQLite | Mục đích |
|---|---|---|
| int | INTEGER | Khóa chính, số lượng và số phiên bản |
| long | INTEGER | Giá trị tiền tệ, dung lượng file |
| string | TEXT | Văn bản và mã định danh tài khoản |
| bool | INTEGER | Giá trị đúng hoặc sai |
| DateTime | TEXT | Ngày giờ |
| DateTimeOffset | TEXT | Thời điểm đặc thù của Identity |
| enum | INTEGER | Trạng thái nghiệp vụ |
| int? | INTEGER NULL | Số nguyên hoặc khóa ngoại tùy chọn |
| long? | INTEGER NULL | Giá trị số nguyên dài tùy chọn |
| string? | TEXT NULL | Chuỗi tùy chọn |
| DateTime? | TEXT NULL | Thời điểm tùy chọn |

Quy ước bổ sung:

- Tiền tệ nghiệp vụ được lưu dưới dạng số nguyên VNĐ.
- Không sử dụng float hoặc double để lưu giá trị tiền.
- Ngày giờ nghiệp vụ được chuẩn hóa theo UTC.
- Khi đọc DateTime từ SQLite, ứng dụng cần bảo đảm quy ước UTC được áp dụng nhất quán.
- Các enum phải có giá trị số nguyên được xác định rõ và không tự ý thay đổi sau khi có dữ liệu.
- Khóa tài khoản Identity dự kiến sử dụng string/TEXT.
- Giới hạn độ dài chuỗi được kiểm tra tại ứng dụng và bổ sung CHECK constraint nếu cần thực thi tại SQLite.
- Không sử dụng các kiểu dữ liệu hoặc tính năng dành riêng cho SQL Server như rowversion.

### 2.5. Ký hiệu sử dụng

| Ký hiệu | Ý nghĩa |
|---|---|
| PK | Primary Key – Khóa chính |
| FK | Foreign Key – Khóa ngoại |
| UQ | Unique – Ràng buộc duy nhất |
| AK | Alternate Key – Khóa thay thế |
| NN | Not Null – Không chấp nhận NULL |
| NULL | Được phép không có giá trị |
| CHECK | Ràng buộc kiểm tra điều kiện |
| INDEX | Chỉ mục |
| DEFAULT | Giá trị mặc định |
| 1:N | Quan hệ một-nhiều |
| 1:0..1 | Quan hệ một-một tùy chọn |
| N:M | Quan hệ nhiều-nhiều |

### 2.6. Phương pháp quản lý dữ liệu lịch sử

Thiết kế sử dụng snapshot và phiên bản dữ liệu để phân biệt thông tin hiện tại với thông tin đã được xác nhận trong giao dịch.

Ví dụ:

- ProductOptions lưu giá tham khảo hiện tại.
- OrderItemRevisions lưu quy cách và giá tham khảo tại từng thời điểm khách gửi yêu cầu.
- Quotes lưu giá trị tài chính của từng phiên bản báo giá.
- QuoteItems liên kết báo giá với đúng phiên bản yêu cầu đặt in.
- PreOrderBatchItems lưu báo giá được sử dụng làm căn cứ sản xuất.

Nhờ đó, thay đổi dữ liệu danh mục không làm thay đổi nội dung giao dịch đã xác nhận.

---

## 3. Danh sách các bảng dữ liệu

### 3.1. Tổng quan số lượng bảng

| Nhóm bảng | Số lượng |
|---|---:|
| Bảng nghiệp vụ bắt buộc | 12 |
| Bảng nghiệp vụ bổ sung | 11 |
| Tổng số bảng nghiệp vụ | 23 |
| Bảng ASP.NET Core Identity dự kiến | 7 |
| Tổng cộng hiện hành | 30 |

Số lượng trên chưa bao gồm các bảng nội bộ do Entity Framework Core sử dụng để quản lý migration.

Số bảng Identity chính thức phụ thuộc vào cấu hình SchemaVersion và các chức năng xác thực được lựa chọn khi tạo project.

### 3.2. Danh sách bảng nghiệp vụ

| STT | Tên bảng | Mục đích | Phân loại |
|---:|---|---|---|
| 1 | Categories | Quản lý danh mục sản phẩm | Bắt buộc |
| 2 | Products | Quản lý thông tin sản phẩm | Bắt buộc |
| 3 | ProductOptions | Quản lý quy cách in và giá tham khảo | Bắt buộc |
| 4 | UserAddresses | Quản lý địa chỉ giao hàng | Bổ sung |
| 5 | ProductViewHistory | Quản lý lịch sử xem sản phẩm | Bổ sung |
| 6 | ProductReviews | Quản lý đánh giá sản phẩm | Bổ sung |
| 7 | CartItems | Quản lý chi tiết giỏ hàng | Bắt buộc |
| 8 | Orders | Quản lý thông tin đơn hàng | Bắt buộc |
| 9 | OrderItems | Quản lý các sản phẩm thuộc đơn hàng | Bắt buộc |
| 10 | OrderItemRevisions | Quản lý phiên bản yêu cầu đặt in | Bổ sung |
| 11 | DesignFiles | Quản lý file thiết kế và kiểm duyệt | Bắt buộc |
| 12 | Quotes | Quản lý các phiên bản báo giá | Bắt buộc |
| 13 | QuoteItems | Quản lý chi tiết báo giá | Bổ sung |
| 14 | Payments | Quản lý giao dịch thanh toán | Bắt buộc |
| 15 | ShippingFees | Quản lý cấu hình phí vận chuyển | Bắt buộc |
| 16 | Vouchers | Quản lý mã giảm giá | Bổ sung |
| 17 | PreOrderBatches | Quản lý đợt pre-order | Bắt buộc |
| 18 | PreOrderBatchItems | Quản lý thành phần và lịch sử gom đơn | Bổ sung |
| 19 | OrderStatusHistory | Quản lý lịch sử trạng thái đơn hàng | Bắt buộc |
| 20 | ProductOptionPromotions | Lưu ưu đãi trực tiếp theo từng quy cách và thời gian | GD5-17 |
| 21 | ChatConversations | Hội thoại của khách hoặc khách vãng lai | Bổ sung |
| 22 | ChatMessages | Tin nhắn và ngữ cảnh sản phẩm | Bổ sung |
| 23 | ChatMessageImages | Ảnh đính kèm tin nhắn | Bổ sung |

### 3.3. Danh sách bảng ASP.NET Core Identity

| STT | Tên bảng | Mục đích |
|---:|---|---|
| 24 | AspNetUsers | Quản lý tài khoản người dùng |
| 25 | AspNetRoles | Quản lý vai trò |
| 26 | AspNetUserRoles | Quản lý quan hệ người dùng và vai trò |
| 27 | AspNetUserClaims | Quản lý claims của người dùng |
| 28 | AspNetRoleClaims | Quản lý claims của vai trò |
| 29 | AspNetUserLogins | Quản lý liên kết đăng nhập bên ngoài |
| 30 | AspNetUserTokens | Quản lý token của người dùng |

### 3.4. Cơ sở bổ sung các bảng nghiệp vụ

| Bảng | Lý do bổ sung |
|---|---|
| UserAddresses | Hỗ trợ khách hàng lưu và quản lý nhiều địa chỉ giao hàng |
| ProductViewHistory | Đáp ứng chức năng lưu lịch sử xem sản phẩm |
| ProductReviews | Đáp ứng chức năng đánh giá sản phẩm đủ điều kiện đã mua |
| OrderItemRevisions | Bảo toàn phiên bản thiết kế và quy cách, hỗ trợ BR04 |
| QuoteItems | Lưu giá và revision tương ứng với từng sản phẩm trong báo giá |
| Vouchers | Quản lý mã giảm giá, thời hạn và điều kiện áp dụng |
| PreOrderBatchItems | Lưu lịch sử gom đơn và xác định báo giá được khóa để sản xuất |

Các bảng bổ sung được lựa chọn nhằm đáp ứng yêu cầu nghiệp vụ và bảo toàn dữ liệu, không mở rộng tùy tiện phạm vi hệ thống.

---

## 4. Thiết kế chi tiết từng bảng

## 4.1. Nhóm A – Danh mục và sản phẩm

### 4.1.1. Bảng Categories

**Mục đích:** Quản lý danh mục sản phẩm, hỗ trợ phân loại và tổ chức thông tin sản phẩm trên website.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã danh mục, sinh tự động |
| Name | string | TEXT | - | Không | Tên danh mục, tối đa 100 ký tự |
| Slug | string | TEXT | UQ | Không | Định danh đường dẫn, tối đa 150 ký tự |
| Description | string? | TEXT | - | Có | Mô tả danh mục |
| IsActive | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo theo UTC |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- UQ: Slug.
- Name và Slug không được để trống.
- Slug được chuẩn hóa về chữ thường trước khi lưu.
- Categories (1) – (N) Products.
- Delete behavior: Restrict đối với Products.

**Quy tắc nghiệp vụ**

- Admin được tạo, cập nhật và ngừng kích hoạt danh mục.
- Danh mục không hoạt động không được hiển thị trong khu vực mua sắm.
- Việc ngừng kích hoạt không làm mất dữ liệu sản phẩm hoặc lịch sử giao dịch.

**Yêu cầu liên quan:** F02, F30.

### 4.1.2. Bảng Products

**Mục đích:** Lưu thông tin sản phẩm và dịch vụ đặt in.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã sản phẩm, sinh tự động |
| CategoryId | int | INTEGER | FK | Không | Tham chiếu Categories.Id |
| Name | string | TEXT | - | Không | Tên sản phẩm, tối đa 200 ký tự |
| Slug | string | TEXT | UQ | Không | Định danh đường dẫn, tối đa 220 ký tự |
| Description | string | TEXT | - | Không | Mô tả sản phẩm |
| ImagePath | string | TEXT | - | Không | Đường dẫn ảnh đại diện |
| MockupFrontPath | string? | TEXT | - | Có | Mẫu mockup mặt trước |
| MockupBackPath | string? | TEXT | - | Có | Mẫu mockup mặt sau |
| IsFeatured | bool | INTEGER | - | Không | Sản phẩm nổi bật, mặc định false |
| IsActive | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: CategoryId → Categories.Id.
- UQ: Slug.
- INDEX: CategoryId.
- INDEX: IsActive, IsFeatured.
- Name, Slug, Description và ImagePath không được để trống.
- Products (1) – (N) ProductOptions.
- Products (1) – (N) OrderItems.
- Products (1) – (N) ProductViewHistory.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi sản phẩm thuộc một danh mục.
- Sản phẩm có thể có nhiều quy cách in.
- Giá tham khảo được quản lý tại ProductOptions, không lưu trực tiếp tại Products.
- Chỉ sản phẩm thuộc danh mục đang hoạt động, có trạng thái hoạt động và có quy cách hợp lệ mới được đặt in.
- Mockup hỗ trợ hiển thị bản xem trước thiết kế 2D.
- Nếu các quy cách cần mockup khác nhau, sử dụng đường dẫn mockup tương ứng trong ProductOptions.
- Ưu tiên ngừng kích hoạt sản phẩm đã phát sinh giao dịch thay vì xóa cứng.
- Sản phẩm liên quan có thể được xác định từ các sản phẩm cùng danh mục.

**Yêu cầu liên quan:** F01, F02, F03, F04, F13, F29.

### 4.1.3. Bảng ProductOptions

**Mục đích:** Quản lý tổ hợp quy cách in và giá tham khảo của từng sản phẩm.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã quy cách in |
| ProductId | int | INTEGER | FK | Không | Tham chiếu Products.Id |
| Size | string | TEXT | - | Không | Kích thước, tối đa 100 ký tự |
| Material | string | TEXT | - | Không | Chất liệu, tối đa 100 ký tự |
| PrintSides | int | INTEGER | - | Không | Số mặt in, nhận 1 hoặc 2 |
| ReferencePrice | long | INTEGER | - | Không | Giá tham khảo trên một đơn vị, VNĐ |
| MockupFrontPath | string? | TEXT | - | Có | Mockup mặt trước riêng của quy cách |
| MockupBackPath | string? | TEXT | - | Có | Mockup mặt sau riêng của quy cách |
| IsActive | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: ProductId → Products.Id.
- AK: Id, ProductId.
- UQ: ProductId, Size, Material, PrintSides.
- INDEX: ProductId, IsActive.
- CHECK: PrintSides IN (1, 2).
- CHECK: ReferencePrice >= 0.
- Size và Material không được để trống.
- ProductOptions (1) – (N) CartItems.
- ProductOptions (1) – (N) OrderItemRevisions.
- ProductOptions (1) – (N) ProductOptionPromotions.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi dòng biểu diễn một tổ hợp quy cách in hoàn chỉnh.
- Size và Material được chuẩn hóa trước khi lưu để hạn chế trùng lặp.
- Khách hàng chỉ được chọn quy cách đang hoạt động.
- Giá tham khảo không phải giá thanh toán chính thức.
- Không thay đổi trực tiếp các thông số định danh của quy cách đã phát sinh giao dịch nếu việc thay đổi làm sai ý nghĩa quy cách cũ.
- Có thể ngừng kích hoạt quy cách cũ và tạo quy cách mới khi cần.
- Thay đổi giá tham khảo không làm thay đổi snapshot hoặc báo giá đã được xác nhận.

**Ví dụ minh họa**

| Product | Size | Material | PrintSides | ReferencePrice |
|---|---|---|---:|---:|
| Fabric Slogan | 20 × 60 cm | Microfiber | 1 | 120000 |
| Fabric Slogan | 20 × 60 cm | Microfiber | 2 | 150000 |
| Fabric Slogan | 30 × 70 cm | Microfiber | 2 | 180000 |

Các thông số và mức giá trên chỉ phục vụ minh họa cấu trúc dữ liệu.

**Yêu cầu liên quan:** F03, F04, F11, F13, F14, F24, F31, BR01, BR02, BR04.

### 4.1.4. Bảng ProductOptionPromotions

Mỗi dòng áp dụng giá ưu đãi trực tiếp cho một quy cách. Một mã chương trình có thể dùng cho nhiều quy cách.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã dòng ưu đãi |
| ProductOptionId | int | INTEGER | FK | Không | Tham chiếu ProductOptions.Id, xóa Restrict |
| CampaignCode | string | TEXT | - | Không | Mã chương trình, từ 1 đến 64 ký tự sau khi bỏ khoảng trắng đầu cuối |
| PromotionPrice | long | INTEGER | - | Không | Giá ưu đãi nguyên VNĐ, từ 0 đến dưới ReferencePrice của quy cách |
| StartsAtUtc | DateTime | INTEGER | - | Không | Thời điểm bắt đầu, UTC theo .NET ticks (100 ns từ 01/01/0001) |
| EndsAtUtc | DateTime | INTEGER | - | Không | Thời điểm kết thúc, UTC theo cùng cách lưu và lớn hơn StartsAtUtc |

- Chỉ mục `(ProductOptionId, StartsAtUtc, EndsAtUtc)` hỗ trợ tra cứu lịch ưu đãi. SQLite dùng trigger để chặn các khoảng thời gian chồng nhau của cùng một quy cách và kiểm tra giá khi thêm hoặc cập nhật ưu đãi.
- Khoảng hiệu lực bao gồm lúc bắt đầu và kết thúc ngay trước `EndsAtUtc`. Hai chương trình có thể nối tiếp cùng một mốc. Chỉ quy cách đang hoạt động của sản phẩm và danh mục đang hoạt động được đưa vào catalog.
- Khi hạ `ProductOptions.ReferencePrice`, SQLite chặn mức giá bằng hoặc thấp hơn giá ưu đãi của chương trình đang chạy hoặc đã lên lịch. Ưu đãi đã hết hạn được giữ làm lịch sử. Khi rebuild một trong hai bảng trong migration sau, kiểm tra và tạo lại các trigger liên quan.
- Mỗi quy cách dùng giá ưu đãi còn hiệu lực hoặc dùng `ReferencePrice` tại thời điểm đọc. Thẻ dùng giá hiện hành thấp nhất và cao nhất. Giá gốc và tỷ lệ giảm chỉ hiện trên thẻ khi mọi quy cách đang hoạt động có cùng tỷ lệ giảm. Lọc giá và thông số trên cùng một quy cách. Sắp xếp theo đầu thấp của khoảng giá hiển thị ở cả hai chiều.
- Giá catalog là giá tham khảo cho dịch vụ đặt in. Voucher được áp dụng ở bước báo giá. Số tiền thanh toán theo giá trị đã xác nhận trong báo giá, kể cả khi ưu đãi catalog hết hạn.

---

## 4.2. Nhóm B – Khách hàng

### 4.2.1. Bảng UserAddresses

**Mục đích:** Quản lý địa chỉ giao hàng của khách hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã địa chỉ |
| UserId | string | TEXT | FK | Không | Tham chiếu AspNetUsers.Id |
| RecipientName | string | TEXT | - | Không | Họ tên người nhận |
| PhoneNumber | string | TEXT | - | Không | Số điện thoại người nhận |
| ProvinceOrCity | string | TEXT | - | Không | Tỉnh hoặc thành phố |
| Ward | string | TEXT | - | Không | Phường, xã hoặc đơn vị hành chính tương ứng |
| AddressLine | string | TEXT | - | Không | Địa chỉ chi tiết |
| IsDefault | bool | INTEGER | - | Không | Mặc định false |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: UserId → AspNetUsers.Id.
- INDEX: UserId.
- Partial Unique Index: UserId WHERE IsDefault = 1.
- AspNetUsers (1) – (N) UserAddresses.
- Delete behavior: Restrict đối với tài khoản.

**Quy tắc nghiệp vụ**

- Khách hàng chỉ được quản lý địa chỉ của mình.
- Một khách hàng có thể có nhiều địa chỉ nhưng tối đa một địa chỉ mặc định.
- Việc thay đổi địa chỉ mặc định được thực hiện trong cùng transaction.
- Địa chỉ giao hàng được sao chép vào Orders khi checkout.
- Thay đổi hoặc xóa UserAddresses không làm thay đổi địa chỉ đã lưu của đơn hàng.

**Yêu cầu liên quan:** F08, F15, F18.

### 4.2.2. Bảng ProductViewHistory

**Mục đích:** Lưu lịch sử xem sản phẩm gần đây của khách hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| UserId | string | TEXT | PK, FK | Không | Tham chiếu AspNetUsers.Id |
| ProductId | int | INTEGER | PK, FK | Không | Tham chiếu Products.Id |
| LastViewedAt | DateTime | TEXT | - | Không | Thời điểm xem gần nhất |

**Ràng buộc và quan hệ**

- Composite PK: UserId, ProductId.
- FK: UserId → AspNetUsers.Id.
- FK: ProductId → Products.Id.
- INDEX: UserId, LastViewedAt.
- INDEX: ProductId.
- AspNetUsers (N) – (M) Products thông qua ProductViewHistory.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi tài khoản chỉ có một bản ghi lịch sử cho mỗi sản phẩm.
- Khi xem lại sản phẩm, hệ thống cập nhật LastViewedAt thay vì tạo dòng mới.
- Có thể giới hạn tần suất cập nhật để giảm thao tác ghi lên SQLite.
- Khách hàng chỉ được truy cập lịch sử của mình.
- Lịch sử đã mua được truy xuất từ Orders và OrderItems, không tạo bảng riêng.

**Yêu cầu liên quan:** F09.

### 4.2.3. Bảng ProductReviews

**Mục đích:** Lưu đánh giá của khách hàng đối với sản phẩm đủ điều kiện đã mua.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã đánh giá |
| OrderItemId | int | INTEGER | FK, UQ | Không | Tham chiếu OrderItems.Id |
| Rating | int | INTEGER | - | Không | Điểm đánh giá từ 1 đến 5 |
| Comment | string? | TEXT | - | Có | Nội dung nhận xét |
| IsVisible | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: OrderItemId → OrderItems.Id.
- UQ: OrderItemId.
- CHECK: Rating BETWEEN 1 AND 5.
- OrderItems (1) – (0..1) ProductReviews.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Một OrderItem có tối đa một đánh giá.
- Người đánh giá được xác định từ Orders.UserId.
- Sản phẩm được đánh giá được xác định từ OrderItems.ProductId.
- Không lưu thêm UserId và ProductId để tránh dư thừa và sai lệch dữ liệu.
- Khách hàng chỉ được đánh giá sản phẩm thuộc đơn hàng của mình.
- Phương án đề xuất là chỉ cho phép đánh giá khi đơn hàng có trạng thái Completed.
- Điểm đánh giá trung bình được tính từ các đánh giá đang hiển thị.
- Việc ẩn đánh giá không làm mất dữ liệu đã lưu.

**Yêu cầu liên quan:** F03, F10, BR07.

---

## 4.3. Nhóm C – Giỏ hàng và đơn hàng

### 4.3.1. Bảng CartItems

**Mục đích:** Quản lý yêu cầu đặt in trước khi khách hàng gửi đơn hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã dòng giỏ hàng |
| UserId | string | TEXT | FK | Không | Tham chiếu AspNetUsers.Id |
| ProductOptionId | int | INTEGER | FK | Không | Tham chiếu ProductOptions.Id |
| Quantity | int | INTEGER | - | Không | Số lượng đặt in |
| CustomerNote | string? | TEXT | - | Có | Yêu cầu của khách hàng |
| ConcurrencyToken | string | TEXT | - | Không | Kiểm soát thay đổi đồng thời |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm thêm vào giỏ |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: UserId → AspNetUsers.Id.
- FK: ProductOptionId → ProductOptions.Id.
- INDEX: UserId.
- INDEX: ProductOptionId.
- CHECK: Quantity > 0.
- Không đặt UQ trên UserId, ProductOptionId.
- CartItems (1) – (N) DesignFiles.
- Delete behavior: Restrict đối với tài khoản và quy cách; Cascade đối với file tạm trong giỏ hàng.

**Quy tắc nghiệp vụ**

- Hai dòng giỏ hàng cùng quy cách nhưng khác thiết kế được quản lý độc lập.
- Khách hàng chỉ được thao tác trên giỏ hàng của mình.
- Giá hiển thị là giá tham khảo.
- Khi thay đổi quy cách, hệ thống kiểm tra lại sự phù hợp của file thiết kế.
- Checkout phải kiểm tra sản phẩm, quy cách, số lượng và các mặt in bắt buộc.
- Các dòng giỏ hàng được checkout phải được chuyển thành đơn hàng trong cùng transaction.
- Kiểm tra token phiên bản giỏ hàng để tránh checkout dữ liệu đã bị thay đổi.
- Chỉ xóa những dòng giỏ hàng thực sự được chuyển vào đơn hàng.
- Không cần bảng Carts riêng trong phạm vi hiện tại.

**Yêu cầu liên quan:** F11–F15, BR01.

### 4.3.2. Bảng Orders

**Mục đích:** Quản lý thông tin chung của đơn đặt in và trạng thái xử lý.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã định danh đơn hàng |
| OrderCode | string | TEXT | UQ | Không | Mã đơn hàng nghiệp vụ |
| UserId | string | TEXT | FK | Không | Tham chiếu AspNetUsers.Id |
| CheckoutToken | string | TEXT | - | Không | Mã chống gửi checkout trùng |
| RecipientName | string | TEXT | - | Không | Snapshot họ tên người nhận |
| PhoneNumber | string | TEXT | - | Không | Snapshot số điện thoại |
| Email | string | TEXT | - | Không | Email liên hệ |
| ProvinceOrCity | string | TEXT | - | Không | Snapshot tỉnh hoặc thành phố |
| Ward | string | TEXT | - | Không | Snapshot phường, xã |
| AddressLine | string | TEXT | - | Không | Snapshot địa chỉ chi tiết |
| ShippingRegionCodeSnapshot | string? | TEXT | - | Có với đơn cũ | Mã khu vực tại checkout; đơn mới bắt buộc lưu |
| ShippingFeeAmountSnapshot | long? | INTEGER | - | Có với đơn cũ | Phí từ ShippingFees tại checkout; đơn mới bắt buộc lưu và không âm |
| RequestedVoucherCode | string? | TEXT | - | Có | Mã voucher khách đề nghị, tối đa 128 ký tự; chưa áp dụng |
| Status | OrderStatus | INTEGER | - | Không | Trạng thái nghiệp vụ |
| CustomerNote | string? | TEXT | - | Có | Ghi chú của khách hàng |
| HoldReason | string? | TEXT | - | Có | Lý do tạm dừng xử lý |
| EstimatedDeliveryAt | DateTime? | TEXT | - | Có | Thời điểm giao hàng dự kiến |
| TrackingNumber | string? | TEXT | - | Có | Mã theo dõi vận chuyển |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |
| CompletedAt | DateTime? | TEXT | - | Có | Thời điểm hoàn tất |
| CancelledAt | DateTime? | TEXT | - | Có | Thời điểm hủy |
| CancellationReason | string? | TEXT | - | Có | Lý do hủy |
| ConcurrencyToken | string | TEXT | - | Không | Token kiểm soát cập nhật đồng thời |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: UserId → AspNetUsers.Id.
- UQ: OrderCode.
- UQ: UserId, CheckoutToken.
- INDEX: UserId, CreatedAt.
- INDEX: Status, CreatedAt.
- CHECK: Hai snapshot giao hàng cùng NULL (đơn cũ) hoặc cùng có giá trị; mã khu vực không rỗng, phí không âm.
- CHECK: RequestedVoucherCode nếu có phải được trim, viết hoa và dài không quá 128 ký tự.
- Trạng thái Completed yêu cầu CompletedAt có giá trị.
- Trạng thái Cancelled yêu cầu CancelledAt và CancellationReason có giá trị.
- Trạng thái OnHold yêu cầu HoldReason có nội dung.
- Orders (1) – (N) OrderItems.
- Orders (1) – (N) Quotes.
- Orders (1) – (N) PreOrderBatchItems.
- Orders (1) – (N) OrderStatusHistory.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi đơn hàng thuộc một tài khoản và phải có ít nhất một OrderItem.
- Checkout tạo yêu cầu đặt in với trạng thái PendingReview.
- Checkout mới phải lưu snapshot khu vực và phí đọc từ ShippingFees đang hoạt động. Hai trường cho phép NULL ở schema để bảo toàn đơn cũ thiếu dữ liệu lịch sử đáng tin cậy; không backfill phí 0. Staff mặc định dùng snapshot này khi lập Quote và chỉ tính lại nếu quy trình đổi thông tin giao hàng được nhóm chốt.
- RequestedVoucherCode là đề nghị của khách, không phải VoucherId, VoucherCodeSnapshot, mức giảm hoặc lượt đã sử dụng. GD5-08 kiểm tra lại khi lập báo giá.
- Checkout chưa phát sinh yêu cầu thanh toán ngay.
- Snapshot địa chỉ không tự thay đổi theo hồ sơ khách hàng.
- Trong phương án cơ sở, thông tin giao hàng của Orders được cố định sau checkout; nhu cầu chỉnh sửa được xử lý theo quy trình của nhân viên.
- Không thay đổi địa chỉ làm ảnh hưởng báo giá hoặc dữ liệu đã khóa một cách trực tiếp.
- Báo giá và thanh toán được quản lý tại Quotes và Payments.
- Không lưu CurrentQuoteId hoặc LockedQuoteId trong Orders.
- Không lưu PreOrderBatchId trực tiếp trong Orders.
- CheckoutToken và transaction ngăn tạo nhiều đơn từ cùng một yêu cầu.
- Khi nhận lại cùng CheckoutToken, hệ thống trả kết quả đơn đã tạo hoặc báo xung đột nếu nội dung yêu cầu không tương ứng.
- Orders được sử dụng làm thực thể kiểm soát đồng thời chính của nghiệp vụ đặt in.
- Mọi lần chuyển trạng thái phải được ghi vào OrderStatusHistory trong cùng transaction.
- Không xóa cứng đơn hàng đã phát sinh giao dịch.

**Yêu cầu liên quan:** F15–F22, F27, F28, BR01–BR07.

### 4.3.3. Bảng OrderItems

**Mục đích:** Xác định từng sản phẩm thuộc đơn hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã chi tiết đơn hàng |
| OrderId | int | INTEGER | FK | Không | Tham chiếu Orders.Id |
| ProductId | int | INTEGER | FK | Không | Tham chiếu Products.Id |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: OrderId → Orders.Id.
- FK: ProductId → Products.Id.
- AK: Id, OrderId.
- AK: Id, ProductId.
- INDEX: OrderId.
- INDEX: ProductId.
- OrderItems (1) – (N) OrderItemRevisions.
- OrderItems (1) – (N) QuoteItems.
- OrderItems (1) – (0..1) ProductReviews.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Một đơn hàng có thể chứa nhiều sản phẩm.
- Cùng một sản phẩm có thể xuất hiện nhiều lần nếu có yêu cầu thiết kế khác nhau.
- ProductId xác định sản phẩm gốc và không bị thay đổi tùy tiện.
- Mỗi OrderItem phải có ít nhất một OrderItemRevision.
- Quy cách, số lượng và file thiết kế được quản lý theo revision.
- Không xóa OrderItem đã có dữ liệu thiết kế hoặc báo giá.
- Phương án cơ sở cố định danh sách OrderItems tại checkout; bổ sung hoặc loại bỏ sản phẩm sau checkout cần được nhóm xác nhận riêng.

**Yêu cầu liên quan:** F15, F16, F20, F24, F35, BR04.

### 4.3.4. Bảng OrderItemRevisions

**Mục đích:** Quản lý phiên bản đầy đủ của yêu cầu đặt in, bao gồm quy cách, số lượng, giá tham khảo và bộ file thiết kế.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã revision |
| OrderItemId | int | INTEGER | FK | Không | Xác định chi tiết đơn hàng |
| ProductId | int | INTEGER | FK | Không | Thành phần khóa ngoại tổng hợp |
| ProductOptionId | int | INTEGER | FK | Không | Xác định quy cách in |
| RevisionNumber | int | INTEGER | - | Không | Số phiên bản yêu cầu |
| ProductNameSnapshot | string | TEXT | - | Không | Tên sản phẩm tại thời điểm tạo |
| SizeSnapshot | string | TEXT | - | Không | Kích thước tại thời điểm tạo |
| MaterialSnapshot | string | TEXT | - | Không | Chất liệu tại thời điểm tạo |
| PrintSidesSnapshot | int | INTEGER | - | Không | Số mặt in |
| ReferenceUnitPriceSnapshot | long | INTEGER | - | Không | Giá tham khảo tại thời điểm tạo |
| Quantity | int | INTEGER | - | Không | Số lượng đặt in |
| CustomerNote | string? | TEXT | - | Có | Yêu cầu riêng của revision |
| ReviewStatus | DesignReviewStatus | INTEGER | - | Không | Kết quả duyệt tổng thể |
| RejectionReason | string? | TEXT | - | Có | Lý do từ chối revision |
| ReviewedByUserId | string? | TEXT | FK | Có | Người kiểm duyệt |
| ReviewedAt | DateTime? | TEXT | - | Có | Thời điểm kiểm duyệt |
| CreatedByUserId | string | TEXT | FK | Không | Người tạo revision |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |

**Ràng buộc và quan hệ**

- PK: Id.
- Composite FK: OrderItemId, ProductId → OrderItems(Id, ProductId).
- Composite FK: ProductOptionId, ProductId → ProductOptions(Id, ProductId).
- FK: CreatedByUserId → AspNetUsers.Id.
- FK: ReviewedByUserId → AspNetUsers.Id.
- UQ: OrderItemId, RevisionNumber.
- AK: Id, OrderItemId.
- INDEX: ReviewStatus.
- CHECK: RevisionNumber > 0.
- CHECK: Quantity > 0.
- CHECK: ReferenceUnitPriceSnapshot >= 0.
- CHECK: PrintSidesSnapshot IN (1, 2).
- Approved hoặc Rejected yêu cầu người duyệt và thời điểm duyệt.
- Rejected yêu cầu RejectionReason có nội dung.
- OrderItemRevisions (1) – (N) DesignFiles.
- OrderItemRevisions (1) – (N) QuoteItems.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Revision đầu tiên được tạo khi checkout và có RevisionNumber bằng 1.
- Revision có RevisionNumber lớn nhất trong cùng OrderItem là phiên bản hiện hành.
- Mọi thay đổi file, quy cách hoặc số lượng ảnh hưởng đến xác nhận phải tạo revision mới.
- Revision mới có trạng thái Pending.
- Snapshot và thành phần file của revision đã được gửi không bị ghi đè.
- Kết quả kiểm duyệt cũ không tự động áp dụng cho revision mới.
- Chỉ phê duyệt revision khi đủ file bắt buộc, các file được duyệt và quy cách được xác nhận phù hợp.
- Revision bị từ chối được giữ lại; khách gửi lại thông qua revision mới.
- Revision mới làm mất hiệu lực báo giá dựa trên revision cũ.
- Đối với đơn đã thanh toán, không tự động tạo báo giá mới hoặc thu tiền lại khi chưa giải quyết giao dịch cũ.
- Không cho phép sửa trực tiếp revision thuộc đợt đã khóa.

**Yêu cầu liên quan:** F12, F16, F23, F24, BR01, BR03, BR04.

---

## 4.4. Nhóm D – Thiết kế và báo giá

### 4.4.1. Bảng DesignFiles

**Mục đích:** Quản lý file thiết kế, mặt in, phiên bản và kết quả kiểm duyệt.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã file thiết kế |
| CartItemId | int? | INTEGER | FK | Có | File tạm thuộc CartItems |
| OrderItemRevisionId | int? | INTEGER | FK | Có | File thuộc revision chính thức |
| Side | PrintSide | INTEGER | - | Không | Front hoặc Back |
| VersionNumber | int | INTEGER | - | Không | Số phiên bản |
| OriginalFileName | string | TEXT | - | Không | Tên file gốc |
| StorageKey | string | TEXT | - | Không | Mã lưu trữ nội bộ |
| ContentType | string | TEXT | - | Không | Loại nội dung file |
| FileSize | long | INTEGER | - | Không | Dung lượng tính bằng byte |
| ContentHash | string | TEXT | - | Không | SHA-256 của file |
| ReviewStatus | DesignReviewStatus | INTEGER | - | Không | Trạng thái kiểm duyệt |
| RejectionReason | string? | TEXT | - | Có | Lý do từ chối |
| UploadedByUserId | string | TEXT | FK | Không | Người upload file gốc |
| ReviewedByUserId | string? | TEXT | FK | Có | Người kiểm duyệt |
| UploadedAt | DateTime | TEXT | - | Không | Thời điểm upload file gốc |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo bản ghi |
| ReviewedAt | DateTime? | TEXT | - | Có | Thời điểm kiểm duyệt |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: CartItemId → CartItems.Id.
- FK: OrderItemRevisionId → OrderItemRevisions.Id.
- FK: UploadedByUserId → AspNetUsers.Id.
- FK: ReviewedByUserId → AspNetUsers.Id.
- UQ: CartItemId, Side, VersionNumber.
- UQ: OrderItemRevisionId, Side.
- INDEX: StorageKey.
- CHECK: (CartItemId IS NULL) <> (OrderItemRevisionId IS NULL).
- CHECK: VersionNumber > 0.
- CHECK: FileSize > 0.
- Side chỉ nhận Front hoặc Back.
- ReviewStatus chỉ nhận Pending, Approved hoặc Rejected.
- Rejected yêu cầu RejectionReason có nội dung.
- Approved và Rejected yêu cầu ReviewedByUserId, ReviewedAt có giá trị.
- File thuộc giỏ hàng có trạng thái Pending và chưa có thông tin kiểm duyệt chính thức.

**Kiểm tra quyền sở hữu tại Service**

- Mỗi bản ghi `DesignFiles` có đúng một khóa sở hữu có giá trị: `CartItemId` hoặc `OrderItemRevisionId`. Ngoài CHECK tại database, Service xác minh loại và bản ghi đích trước khi tạo hoặc liên kết file.
- Với thao tác của Customer, Service xác minh tài khoản đã đăng nhập là chủ của `CartItems` hoặc chủ của đơn qua revision → `OrderItems` → `Orders`. `UploadedByUserId` và `StorageKey` không thay thế kiểm tra chủ sở hữu. Staff/Admin chỉ truy cập file của đơn trong phạm vi xử lý được cấp.

**Quản lý file trong giỏ hàng**

- File được quản lý theo từng mặt in và phiên bản upload.
- File có VersionNumber lớn nhất theo từng mặt được xem là file hiện hành của CartItem.
- Khi checkout, các file hiện hành được sử dụng để tạo bản ghi DesignFiles chính thức thuộc revision đầu tiên.
- Việc tạo đơn, tạo revision, liên kết file và xóa dữ liệu giỏ hàng được thực hiện trong cùng transaction.
- Có thể tái sử dụng StorageKey mà không sao chép nội dung file vật lý.
- Chỉ xem file tạm là ứng viên dọn dẹp sau khi transaction đã commit. Kiểm tra lại tham chiếu vật lý theo quy tắc lưu trữ bên dưới.

**Quản lý file trong đơn hàng**

- Mỗi revision có tối đa một file Front và một file Back.
- Revision in một mặt yêu cầu đúng một file Front.
- Revision in hai mặt yêu cầu đủ Front và Back.
- VersionNumber của DesignFiles chính thức tương ứng với RevisionNumber của revision sở hữu.
- Khi thay đổi file hoặc quy cách, tạo revision mới cùng các bản ghi DesignFiles tương ứng.
- File vật lý không đổi có thể tái sử dụng nhưng kết quả kiểm duyệt phải được đánh giá lại.
- Kiểm duyệt từng file và kiểm duyệt tổng thể revision có trách nhiệm khác nhau.
- Kết quả kiểm duyệt tổng thể không được Approved khi còn file bắt buộc chưa duyệt hoặc bị từ chối.
- Sau khi revision được phê duyệt hoặc từ chối, không thay đổi trực tiếp bộ file đã được ghi nhận.
- Khi xuất sản xuất, truy xuất file qua revision được khóa trong báo giá.

**Quản lý lưu trữ**

- SQLite lưu metadata và StorageKey, không lưu toàn bộ file nhị phân.
- File thiết kế được lưu tại vùng riêng tư.
- Không sử dụng trực tiếp tên file người dùng làm đường dẫn lưu trữ.
- Kiểm tra định dạng, nội dung, dung lượng và quyền truy cập tại ứng dụng.
- StorageKey không bắt buộc duy nhất giữa các bản ghi vì cùng file vật lý có thể được sử dụng trong nhiều revision.
- Các bản ghi dùng chung StorageKey phải tương ứng cùng nội dung file.
- Cascade khi xóa CartItems chỉ xóa metadata file tạm. Trước khi xóa file vật lý, kiểm tra toàn bộ `DesignFiles` còn tham chiếu cùng `StorageKey` và kiểm soát việc tạo tham chiếu đồng thời để không xóa file còn dùng. Khi rollback, giữ file còn được tham chiếu. File mới tồn dư hoặc lần xóa thất bại được xử lý qua quy trình dọn dẹp và kiểm tra lại tham chiếu.
- Không sử dụng StorageKey làm cơ chế xác thực duy nhất.

**Delete behavior**

- CartItems → DesignFiles: Cascade.
- OrderItemRevisions → DesignFiles: Restrict.
- AspNetUsers → DesignFiles: Restrict.

**Yêu cầu liên quan:** F12, F13, F16, F23, F27, BR03, BR04, NFR06, NFR08.

### 4.4.2. Bảng Quotes

**Mục đích:** Quản lý các phiên bản báo giá và giá trị tài chính được khách hàng xác nhận.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã báo giá |
| OrderId | int | INTEGER | FK | Không | Tham chiếu Orders.Id |
| VersionNumber | int | INTEGER | - | Không | Số phiên bản báo giá |
| Status | QuoteStatus | INTEGER | - | Không | Trạng thái báo giá |
| Subtotal | long | INTEGER | - | Không | Tổng tiền hàng |
| DiscountAmount | long | INTEGER | - | Không | Tiền giảm giá, mặc định 0 |
| ShippingFeeId | int? | INTEGER | FK | Có | Cấu hình phí vận chuyển |
| ShippingRegionCodeSnapshot | string | TEXT | - | Không | Snapshot khu vực vận chuyển |
| ShippingFeeAmount | long | INTEGER | - | Không | Phí vận chuyển thực tế |
| RecipientNameSnapshot | string? | TEXT | - | Có | Tên người nhận tại phiên bản Quote; NULL với Quote lịch sử chưa snapshot |
| PhoneNumberSnapshot | string? | TEXT | - | Có | Số điện thoại giao hàng tại phiên bản Quote |
| ProvinceOrCitySnapshot | string? | TEXT | - | Có | Tỉnh/thành giao hàng tại phiên bản Quote |
| WardSnapshot | string? | TEXT | - | Có | Phường/xã giao hàng tại phiên bản Quote |
| AddressLineSnapshot | string? | TEXT | - | Có | Địa chỉ chi tiết tại phiên bản Quote |
| VoucherId | int? | INTEGER | FK | Có | Voucher được áp dụng |
| VoucherCodeSnapshot | string? | TEXT | - | Có | Snapshot mã voucher |
| TotalAmount | long | INTEGER | - | Không | Tổng tiền thanh toán |
| CreatedByUserId | string | TEXT | FK | Không | Nhân viên lập báo giá |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| SentAt | DateTime? | TEXT | - | Có | Thời điểm gửi báo giá |
| AcceptedAt | DateTime? | TEXT | - | Có | Thời điểm khách xác nhận |
| RejectedAt | DateTime? | TEXT | - | Có | Thời điểm từ chối |
| ExpiresAt | DateTime? | TEXT | - | Có | Thời hạn hiệu lực trước thanh toán |
| SupersededAt | DateTime? | TEXT | - | Có | Thời điểm mất hiệu lực do thay thế |
| Note | string? | TEXT | - | Có | Ghi chú báo giá |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: OrderId → Orders.Id.
- FK: ShippingFeeId → ShippingFees.Id.
- FK: VoucherId → Vouchers.Id.
- FK: CreatedByUserId → AspNetUsers.Id.
- UQ: OrderId, VersionNumber.
- AK: Id, OrderId.
- INDEX: OrderId, Status.
- Partial Unique Index: OrderId WHERE Status IN (0, 1, 2).
- CHECK: VersionNumber > 0.
- CHECK: Subtotal >= 0.
- CHECK: DiscountAmount BETWEEN 0 AND Subtotal.
- CHECK: ShippingFeeAmount >= 0.
- CHECK: TotalAmount >= 0.
- CHECK: TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount.
- VoucherId và VoucherCodeSnapshot phải cùng NULL hoặc cùng có giá trị.
- Các cột địa chỉ Quote cùng NULL đối với bản ghi lịch sử chưa có snapshot, hoặc cùng được lưu cho Quote mới; không cập nhật lại Quote cũ.
- Nếu không có voucher, DiscountAmount bằng 0 trong phạm vi mô hình khuyến mãi hiện tại.
- Accepted yêu cầu AcceptedAt có giá trị.
- Superseded yêu cầu SupersededAt có giá trị.
- Quotes (1) – (N) QuoteItems.
- Quotes (1) – (N) Payments.
- Quotes (1) – (N) PreOrderBatchItems.
- Delete behavior: Restrict.

**Công thức**

TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount.

Subtotal được xác định từ tổng LineTotal của toàn bộ QuoteItems.

**Quy tắc nghiệp vụ**

- Một đơn hàng có thể có nhiều phiên bản báo giá.
- Tối đa một báo giá ở nhóm trạng thái Draft, Sent hoặc Accepted tại một thời điểm.
- Báo giá phải bao gồm toàn bộ OrderItems của đơn hàng.
- Chỉ sử dụng revision hiện hành đã được phê duyệt khi gửi báo giá.
- Khách hàng chỉ xác nhận báo giá hợp lệ thuộc đơn hàng của mình.
- Khi báo giá được gửi, thông tin tài chính và QuoteItems không bị ghi đè.
- Điều chỉnh báo giá đã gửi phải tạo phiên bản mới.
- Báo giá cũ được chuyển Superseded trước khi tạo báo giá mới trong cùng transaction.
- Quote đầu lấy `ShippingRegionCodeSnapshot` và `ShippingFeeAmountSnapshot` từ Order; thiếu snapshot thì chặn, không fallback sang biểu phí hiện hành.
- Nếu địa chỉ không đổi giữa các phiên bản, giữ phí đã snapshot ở Quote trước. Nếu địa chỉ đổi, phiên bản mới lưu riêng địa chỉ và phí được resolve từ cấu hình/vùng phí hiện hành; không ghi đè snapshot của Order hay Quote cũ.
- Báo giá chưa thanh toán hết hạn được chuyển Expired khi hệ thống xử lý hoặc rà soát hiệu lực.
- Không làm mất hiệu lực báo giá đã được thanh toán hợp lệ chỉ vì thời gian ExpiresAt đã qua.
- Không thay thế báo giá đang có giao dịch thanh toán chưa được giải quyết.
- Không thay đổi giá trị báo giá đã xác nhận khi giá tham khảo, voucher hoặc phí vận chuyển được cập nhật.
- Trước khi tạo Payment, hệ thống kiểm tra lại hiệu lực báo giá, voucher, phí vận chuyển và điều kiện giao dịch.
- Nếu các điều kiện thương mại thay đổi, không tự sửa tổng tiền đã xác nhận; yêu cầu lập và xác nhận báo giá mới.
- Báo giá có tổng tiền bằng 0 không được tự động ghi nhận đã thanh toán. Chính sách xử lý trường hợp này cần được xác nhận trước khi mở rộng.

**Yêu cầu liên quan:** F15–F19, F24, BR01–BR04.

### 4.4.3. Bảng QuoteItems

**Mục đích:** Lưu giá chính thức của từng sản phẩm và xác định revision được sử dụng làm căn cứ báo giá.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã chi tiết báo giá |
| QuoteId | int | INTEGER | FK | Không | Mã báo giá |
| OrderId | int | INTEGER | FK | Không | Thành phần khóa ngoại tổng hợp |
| OrderItemId | int | INTEGER | FK | Không | Mã chi tiết đơn hàng |
| OrderItemRevisionId | int | INTEGER | FK | Không | Revision làm căn cứ báo giá |
| UnitPrice | long | INTEGER | - | Không | Giá chính thức trên một đơn vị |
| LineTotal | long | INTEGER | - | Không | Thành tiền |
| Note | string? | TEXT | - | Có | Ghi chú lập giá |

**Ràng buộc và quan hệ**

- PK: Id.
- Composite FK: QuoteId, OrderId → Quotes(Id, OrderId).
- Composite FK: OrderItemId, OrderId → OrderItems(Id, OrderId).
- Composite FK: OrderItemRevisionId, OrderItemId → OrderItemRevisions(Id, OrderItemId).
- UQ: QuoteId, OrderItemId.
- INDEX: OrderItemRevisionId.
- CHECK: UnitPrice >= 0.
- CHECK: LineTotal >= 0.
- Delete behavior: Restrict.

**Công thức**

LineTotal = UnitPrice × OrderItemRevisions.Quantity.

Công thức được kiểm tra tại Service vì Quantity nằm ở bảng khác.

**Quy tắc nghiệp vụ**

- Mỗi báo giá có tối đa một QuoteItem tương ứng với mỗi OrderItem.
- QuoteItem phải tham chiếu revision thuộc đúng OrderItem và đúng đơn hàng.
- Không báo giá thiếu sản phẩm thuộc đơn.
- Revision được báo giá phải là revision hiện hành và đã duyệt.
- UnitPrice có thể khác giá tham khảo.
- Quy cách, số lượng và bộ file được truy xuất từ revision tương ứng.
- Không cần lặp lại toàn bộ snapshot trong QuoteItems.
- Sau khi báo giá được gửi, QuoteItems không được chỉnh sửa trực tiếp.
- Báo giá mới phải có bộ QuoteItems tương ứng mới.

**Yêu cầu liên quan:** F16, F23, F24, F27, BR01–BR04.

---

## 4.5. Nhóm E – Thanh toán và khuyến mãi

### 4.5.1. Bảng Payments

**Mục đích:** Quản lý các lần thực hiện thanh toán, kết quả giao dịch đã xác minh và các trường hợp cần đối soát.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã thanh toán |
| QuoteId | int | INTEGER | FK | Không | Tham chiếu Quotes.Id |
| PaymentCode | string | TEXT | UQ | Không | Mã giao dịch nội bộ |
| Provider | string | TEXT | - | Không | Đơn vị hoặc phương thức thanh toán |
| ProviderTransactionId | string? | TEXT | - | Có | Mã giao dịch của nhà cung cấp |
| IdempotencyKey | string | TEXT | UQ | Không | Mã chống xử lý trùng |
| Amount | long | INTEGER | - | Không | Số tiền yêu cầu thanh toán |
| ReceivedAmount | long? | INTEGER | - | Có | Số tiền thực nhận đã xác minh |
| Currency | string | TEXT | - | Không | Mặc định VND |
| ReceivedCurrency | string? | TEXT | - | Có | Đơn vị tiền tệ thực nhận |
| Status | PaymentStatus | INTEGER | - | Không | Kết quả giao dịch |
| ReconciliationStatus | ReconciliationStatus | INTEGER | - | Không | Trạng thái đối soát |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo giao dịch |
| ExpiresAt | DateTime? | TEXT | - | Có | Thời hạn phiên thanh toán |
| PaidAt | DateTime? | TEXT | - | Có | Thời điểm nhà cung cấp ghi nhận thanh toán |
| VerifiedAt | DateTime? | TEXT | - | Có | Thời điểm xác minh kết quả |
| FailureReason | string? | TEXT | - | Có | Lý do giao dịch thất bại |
| ReconciliationNote | string? | TEXT | - | Có | Nội dung đối soát |
| ResolvedAt | DateTime? | TEXT | - | Có | Thời điểm xử lý đối soát |
| ResolvedByUserId | string? | TEXT | FK | Có | Người xử lý đối soát |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: QuoteId → Quotes.Id.
- FK: ResolvedByUserId → AspNetUsers.Id.
- UQ: PaymentCode.
- UQ: IdempotencyKey.
- UQ: Provider, ProviderTransactionId khi ProviderTransactionId có giá trị.
- INDEX: QuoteId, Status.
- INDEX: ReconciliationStatus.
- INDEX: CreatedAt.
- Partial Unique Index: QuoteId WHERE Status = 0.
- Partial Unique Index: QuoteId WHERE Status = 1.
- CHECK: Amount > 0.
- CHECK: Currency = 'VND'.
- CHECK: ReceivedAmount IS NULL OR ReceivedAmount >= 0.
- Succeeded yêu cầu ReceivedAmount = Amount, ReceivedCurrency = Currency và VerifiedAt có giá trị.
- ReceivedUnapplied yêu cầu số tiền, đơn vị tiền tệ thực nhận và thời điểm xác minh có giá trị.
- Trạng thái đối soát Resolved yêu cầu ResolvedAt, ResolvedByUserId và ReconciliationNote có giá trị.
- Quotes (1) – (N) Payments.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi Payment thuộc đúng một phiên bản báo giá.
- Một báo giá có thể phát sinh nhiều lần thử thanh toán.
- Phương án hiện tại không hỗ trợ trả góp hoặc chia nhiều giao dịch để thanh toán một báo giá.
- Chỉ cho phép một giao dịch Pending và một giao dịch Succeeded trên mỗi báo giá.
- Amount được xác định từ TotalAmount của báo giá hợp lệ.
- Không tin tưởng thông tin thanh toán chỉ được gửi từ trình duyệt khách hàng.
- Xác minh mã giao dịch, số tiền, đơn vị tiền tệ và kết quả từ phương thức thanh toán.
- Callback trùng không được tạo thêm bản ghi hoặc ghi nhận doanh thu nhiều lần.
- Nếu hai giao dịch thực sự thu tiền, giao dịch không được phân bổ cho báo giá phải được lưu dưới trạng thái ReceivedUnapplied.
- Thanh toán sai số tiền hoặc đến sau khi báo giá mất hiệu lực phải được ghi nhận và chuyển đối soát.
- Không sửa một giao dịch đã nhận tiền thành Failed chỉ vì báo giá hoặc đơn hàng thay đổi.
- Chỉ chuyển đơn sang Paid khi giao dịch Succeeded thuộc báo giá hiện hành đã được xác nhận.
- Đơn còn vấn đề đối soát chưa giải quyết không được gom sản xuất.
- Giao dịch `Pending` hoặc kết quả chưa rõ được xử lý theo mục 8.6 trước khi hủy đơn. Nếu tiền thực nhận đến sau hủy, ghi `ReceivedUnapplied` và chuyển đối soát.
- Không giải phóng lượt voucher hoặc tạo lần thanh toán mới chỉ dựa vào thời gian hết hạn cục bộ nếu giao dịch trước vẫn có thể thành công.
- Nếu giao dịch đã được xác nhận hết hiệu lực hoặc thất bại, hệ thống có thể tạo lần thanh toán mới.
- Không tự động chuyển số tiền của báo giá cũ sang báo giá mới.
- Chính sách hoàn tiền hoặc thu thêm sau thay đổi thiết kế cần được nhóm xác nhận.

**Yêu cầu liên quan:** F19, F25, F35, BR02, BR03, BR04, BR06.

### 4.5.2. Bảng ShippingFees

**Mục đích:** Quản lý cấu hình phí vận chuyển theo khu vực giao hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã cấu hình phí |
| RegionCode | string | TEXT | UQ | Không | Mã khu vực vận chuyển |
| RegionName | string | TEXT | - | Không | Tên khu vực |
| Description | string? | TEXT | - | Có | Mô tả phạm vi áp dụng |
| FeeAmount | long | INTEGER | - | Không | Mức phí tính bằng VNĐ |
| IsActive | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- UQ: RegionCode.
- CHECK: FeeAmount >= 0.
- INDEX: IsActive.
- ShippingFees (1) – (N) Quotes.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Admin quản lý mã khu vực và mức phí tương ứng.
- Việc ánh xạ địa chỉ giao hàng sang RegionCode được thực hiện tại Service theo cấu hình thống nhất.
- Không áp dụng mức phí mặc định tùy ý nếu không xác định được khu vực.
- ShippingFeeAmount và ShippingRegionCodeSnapshot được lưu trong Quotes.
- Mức phí đã được xác nhận không tự thay đổi khi Admin cập nhật ShippingFees.
- Cấu hình phí đã được sử dụng được ưu tiên ngừng kích hoạt thay vì xóa.
- Mức phí và danh sách khu vực cụ thể cần sử dụng dữ liệu được nhóm xác nhận.

**Yêu cầu liên quan:** F18, F32, BR02.

### 4.5.3. Bảng Vouchers

**Mục đích:** Quản lý chương trình giảm giá bằng voucher, thời gian hiệu lực và giới hạn sử dụng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã voucher |
| Code | string | TEXT | UQ | Không | Mã giảm giá |
| Name | string | TEXT | - | Không | Tên chương trình |
| Description | string? | TEXT | - | Có | Mô tả chương trình |
| DiscountType | DiscountType | INTEGER | - | Không | Phần trăm hoặc số tiền cố định |
| DiscountValue | long | INTEGER | - | Không | Giá trị giảm |
| MinimumOrderAmount | long | INTEGER | - | Không | Giá trị tiền hàng tối thiểu |
| MaximumDiscountAmount | long? | INTEGER | - | Có | Mức giảm tối đa |
| UsageLimit | int? | INTEGER | - | Có | Giới hạn toàn hệ thống |
| PerUserLimit | int? | INTEGER | - | Có | Giới hạn trên mỗi khách hàng |
| StartAt | DateTime | TEXT | - | Không | Thời điểm bắt đầu |
| EndAt | DateTime | TEXT | - | Không | Thời điểm kết thúc |
| IsPublic | bool | INTEGER | - | Không | Cho phép hiển thị công khai |
| IsActive | bool | INTEGER | - | Không | Mặc định true |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- UQ: Code.
- Code được chuẩn hóa về chữ hoa và kiểm tra không phân biệt hoa thường.
- CHECK: DiscountType IN (0, 1).
- CHECK: DiscountValue > 0.
- CHECK: DiscountType <> 0 OR DiscountValue <= 100.
- CHECK: MinimumOrderAmount >= 0.
- MaximumDiscountAmount, UsageLimit và PerUserLimit nếu có giá trị phải lớn hơn 0.
- CHECK: EndAt > StartAt.
- INDEX: IsActive, StartAt, EndAt.
- Vouchers (1) – (N) Quotes.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi báo giá sử dụng tối đa một voucher.
- Voucher được áp dụng trên tiền hàng, không giảm phí vận chuyển trong phương án cơ sở.
- Voucher phải đang hoạt động, nằm trong thời gian hiệu lực và đáp ứng điều kiện giá trị đơn.
- Voucher giảm phần trăm được tính theo Subtotal, làm tròn xuống đến đơn vị VNĐ.
- Voucher giảm cố định sử dụng DiscountValue làm mức giảm cơ sở.
- Mức giảm thực tế không vượt quá Subtotal và MaximumDiscountAmount nếu có.
- Mã voucher và mức giảm thực tế được snapshot trong Quotes.
- Việc thay đổi cấu hình voucher không được sửa giá trị báo giá đã xác nhận.
- IsPublic hỗ trợ hiển thị chương trình giảm giá trên trang chủ.
- Chỉ tính các lượt sử dụng hợp lệ từ báo giá đã được thanh toán.
- Giao dịch Pending được xem là lượt giữ chỗ cho voucher khi kiểm tra giới hạn sử dụng.
- Kiểm tra và giữ lượt voucher phải được thực hiện trong cùng write transaction với việc tạo Payment.
- Lượt giữ chỉ được giải phóng khi kết quả giao dịch được xác định an toàn.
- Không tạo thêm VoucherRedemptions trong phương án cơ sở để giảm số lượng bảng.
- Trường hợp tích hợp thanh toán phức tạp có thể cần mở rộng mô hình giữ chỗ voucher.

**Yêu cầu liên quan:** F01, F17, F18, F33, BR02.

---

## 4.6. Nhóm F – Pre-order và tiến độ

### 4.6.1. Bảng PreOrderBatches

**Mục đích:** Quản lý thông tin và trạng thái các đợt gom đơn sản xuất.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã đợt pre-order |
| BatchCode | string | TEXT | UQ | Không | Mã đợt nghiệp vụ |
| Name | string | TEXT | - | Không | Tên đợt |
| Description | string? | TEXT | - | Có | Mô tả đợt |
| OpenAt | DateTime | TEXT | - | Không | Thời điểm bắt đầu |
| CloseAt | DateTime | TEXT | - | Không | Thời hạn dự kiến đóng đợt |
| Status | BatchStatus | INTEGER | - | Không | Trạng thái đợt |
| CreatedByUserId | string | TEXT | FK | Không | Người tạo |
| ClosedByUserId | string? | TEXT | FK | Có | Người đóng đợt |
| CreatedAt | DateTime | TEXT | - | Không | Thời điểm tạo |
| UpdatedAt | DateTime? | TEXT | - | Có | Thời điểm cập nhật |
| ClosedAt | DateTime? | TEXT | - | Có | Thời điểm đóng thực tế |
| ExportedAt | DateTime? | TEXT | - | Có | Thời điểm xuất danh sách gần nhất |
| ExportedByUserId | string? | TEXT | FK | Có | Người xuất danh sách gần nhất |
| ConcurrencyToken | string | TEXT | - | Không | Kiểm soát cập nhật đồng thời |

**Ràng buộc và quan hệ**

- PK: Id.
- UQ: BatchCode.
- FK: CreatedByUserId → AspNetUsers.Id.
- FK: ClosedByUserId → AspNetUsers.Id.
- FK: ExportedByUserId → AspNetUsers.Id.
- CHECK: CloseAt > OpenAt.
- Closed yêu cầu ClosedAt và ClosedByUserId có giá trị.
- ExportedAt chỉ có giá trị khi đợt đã Closed.
- INDEX: Status, OpenAt, CloseAt.
- PreOrderBatches (1) – (N) PreOrderBatchItems.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Staff và Admin có quyền phù hợp được tạo, mở và đóng đợt.
- Đợt chỉ tiếp nhận đơn trong trạng thái Open và trong thời gian tiếp nhận hợp lệ.
- Không thêm đơn vào đợt đã Closed hoặc Cancelled.
- Khi đóng đợt, hệ thống kiểm tra lại toàn bộ đơn đang được gom.
- Không đóng đợt thành công nếu tồn tại đơn không đáp ứng điều kiện sản xuất; nhân viên phải xử lý các trường hợp ngoại lệ trước.
- Danh sách sản xuất chỉ được xuất từ đợt đã Closed.
- Dữ liệu thành viên và báo giá của đợt đã đóng không được thay đổi trực tiếp.
- Trạng thái sản xuất và giao hàng được quản lý tại Orders.
- Không giả định số lượng sản phẩm tối thiểu hoặc số đơn tối thiểu nếu nhóm chưa quy định.
- Thao tác thêm đơn, gỡ đơn, đóng đợt phải kiểm tra và cập nhật ConcurrencyToken của đợt.
- Đợt chỉ được hủy khi chưa đóng và các thành viên đang hoạt động đã được xử lý an toàn.

**Yêu cầu liên quan:** F05, F26, F27, BR03, BR04.

### 4.6.2. Bảng PreOrderBatchItems

**Mục đích:** Quản lý các đơn hàng thuộc đợt pre-order, lịch sử thêm hoặc gỡ đơn và báo giá được sử dụng làm căn cứ sản xuất.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã bản ghi gom đơn |
| PreOrderBatchId | int | INTEGER | FK | Không | Tham chiếu PreOrderBatches.Id |
| OrderId | int | INTEGER | FK | Không | Mã đơn hàng |
| QuoteId | int | INTEGER | FK | Không | Báo giá làm căn cứ sản xuất |
| AddedAt | DateTime | TEXT | - | Không | Thời điểm thêm đơn |
| AddedByUserId | string | TEXT | FK | Không | Người thêm đơn |
| RemovedAt | DateTime? | TEXT | - | Có | Thời điểm gỡ đơn |
| RemovedByUserId | string? | TEXT | FK | Có | Người gỡ đơn |
| RemovedReason | string? | TEXT | - | Có | Lý do gỡ đơn |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: PreOrderBatchId → PreOrderBatches.Id.
- FK: OrderId → Orders.Id.
- Composite FK: QuoteId, OrderId → Quotes(Id, OrderId).
- FK: AddedByUserId → AspNetUsers.Id.
- FK: RemovedByUserId → AspNetUsers.Id.
- INDEX: PreOrderBatchId, RemovedAt.
- INDEX: QuoteId.
- Partial Unique Index: OrderId WHERE RemovedAt IS NULL.
- Nếu RemovedAt có giá trị, RemovedReason phải có nội dung.
- RemovedByUserId có thể NULL đối với thao tác tự động của hệ thống.
- Nếu RemovedAt bằng NULL thì RemovedByUserId và RemovedReason phải bằng NULL.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mỗi đơn chỉ thuộc tối đa một đợt đang có hiệu lực.
- Đơn phải đáp ứng BR03 và BR04 trước khi được thêm vào đợt.
- QuoteId phải là báo giá hiện hành đã được xác nhận và thanh toán hợp lệ.
- Không cho phép gom trùng đơn.
- Nếu một đơn mất điều kiện sản xuất trước khi đợt đóng, hệ thống gỡ đơn hoặc tạm chặn đợt để xử lý.
- Khi gỡ đơn, cập nhật thông tin RemovedAt và RemovedReason thay vì xóa bản ghi.
- Khi đưa đơn vào đợt khác, tạo bản ghi PreOrderBatchItems mới.
- Khi đóng đợt, các bản ghi đang hoạt động được xem là thành viên đã khóa.
- Không thay đổi QuoteId hoặc gỡ thành viên trực tiếp sau khi đợt đã đóng.
- Danh sách sản xuất phải truy xuất đúng báo giá, revision và file thiết kế được khóa.
- Một đơn hàng không được tự động chia sang nhiều đợt sản xuất trong phạm vi thiết kế hiện tại.

**Luồng truy xuất dữ liệu sản xuất**

PreOrderBatches → PreOrderBatchItems → Quotes → QuoteItems → OrderItemRevisions → DesignFiles.

Chỉ lấy các PreOrderBatchItems có RemovedAt bằng NULL thuộc đợt đã Closed.

**Yêu cầu liên quan:** F26, F27, BR03, BR04.

### 4.6.3. Bảng OrderStatusHistory

**Mục đích:** Lưu lịch sử chuyển trạng thái và cập nhật tiến độ của đơn hàng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ràng buộc và ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã lịch sử |
| OrderId | int | INTEGER | FK | Không | Tham chiếu Orders.Id |
| PreviousStatus | OrderStatus? | INTEGER | - | Có | Trạng thái trước |
| NewStatus | OrderStatus | INTEGER | - | Không | Trạng thái sau |
| ChangedByUserId | string? | TEXT | FK | Có | Người thực hiện |
| ChangedAt | DateTime | TEXT | - | Không | Thời điểm cập nhật |
| Note | string? | TEXT | - | Có | Ghi chú hoặc lý do cập nhật |

**Ràng buộc và quan hệ**

- PK: Id.
- FK: OrderId → Orders.Id.
- FK: ChangedByUserId → AspNetUsers.Id.
- INDEX: OrderId, ChangedAt.
- PreviousStatus có thể NULL đối với sự kiện tạo đơn đầu tiên.
- ChangedByUserId có thể NULL nếu hệ thống tự động cập nhật.
- Delete behavior: Restrict.

**Quy tắc nghiệp vụ**

- Mọi lần chuyển trạng thái đều phải được lưu lịch sử.
- Cập nhật Orders.Status và tạo OrderStatusHistory trong cùng transaction.
- Cho phép PreviousStatus bằng NewStatus khi nhân viên bổ sung ghi chú tiến độ mà không thay đổi trạng thái.
- Bản ghi cập nhật cùng trạng thái phải có nội dung ghi chú.
- Không chỉnh sửa hoặc xóa lịch sử trạng thái thông qua các chức năng nghiệp vụ thông thường.
- Khách hàng chỉ được xem lịch sử thuộc đơn hàng của mình.
- Nội dung ghi chú hiển thị cho khách không chứa bí mật kỹ thuật hoặc dữ liệu riêng tư không liên quan.

**Yêu cầu liên quan:** F20, F21, F22, F28, BR05, BR06.

### 4.6.4. Bảng OrderNotificationReads (GD5-18 / F38)

Bảng bổ sung lưu thời điểm khách hàng đánh dấu đã đọc. Danh sách thông báo lấy từ `OrderStatusHistory` của đơn thuộc tài khoản đang đăng nhập, gồm dòng tạo đơn và các lần chuyển trạng thái.

| Thuộc tính | Kiểu SQLite | Ràng buộc |
|---|---|---|
| UserId | TEXT | FK đến AspNetUsers.Id, thuộc khóa chính ghép |
| OrderStatusHistoryId | INTEGER | FK đến OrderStatusHistory.Id, thuộc khóa chính ghép và có index riêng |
| ReadAt | TEXT | Bắt buộc, thời điểm UTC |

Khóa chính `(UserId, OrderStatusHistoryId)` bảo đảm mỗi khách chỉ có một dấu đã đọc cho một dòng lịch sử. Hai khóa ngoại dùng Restrict. Ứng dụng kiểm tra `Orders.UserId` trong câu lệnh ghi và giữ thời điểm đọc đầu tiên nếu yêu cầu được gửi lại.

---

## 4.7. Nhóm G – ASP.NET Core Identity

ASP.NET Core Identity được sử dụng để quản lý tài khoản, mật khẩu, vai trò và thông tin xác thực.

Thiết kế tham chiếu mô hình Identity sử dụng khóa string, hỗ trợ role và chưa mở rộng bảng passkey.

Các thuộc tính dưới đây mô tả cấu trúc dự kiến. Cấu trúc vật lý cuối cùng phải đối chiếu với model snapshot và migration do phiên bản Identity được cấu hình tạo ra.

### 4.7.1. Bảng AspNetUsers

**Mục đích:** Quản lý tài khoản người dùng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| Id | string | TEXT | PK | Không | Mã tài khoản |
| UserName | string? | TEXT | - | Có | Tên đăng nhập |
| NormalizedUserName | string? | TEXT | UQ | Có | Tên đăng nhập chuẩn hóa |
| Email | string? | TEXT | - | Có | Địa chỉ email |
| NormalizedEmail | string? | TEXT | - | Có | Email chuẩn hóa |
| EmailConfirmed | bool | INTEGER | - | Không | Trạng thái xác nhận email |
| PasswordHash | string? | TEXT | - | Có | Mật khẩu đã băm |
| SecurityStamp | string? | TEXT | - | Có | Dấu xác thực bảo mật |
| ConcurrencyStamp | string? | TEXT | - | Có | Kiểm soát đồng thời |
| PhoneNumber | string? | TEXT | - | Có | Số điện thoại |
| PhoneNumberConfirmed | bool | INTEGER | - | Không | Trạng thái xác nhận số điện thoại |
| TwoFactorEnabled | bool | INTEGER | - | Không | Xác thực hai yếu tố |
| LockoutEnd | DateTimeOffset? | TEXT | - | Có | Thời điểm kết thúc khóa tạm thời |
| LockoutEnabled | bool | INTEGER | - | Không | Cho phép khóa tài khoản |
| AccessFailedCount | int | INTEGER | - | Không | Số lần đăng nhập thất bại |
| FullName | string? | TEXT | - | Có | Họ tên, thuộc tính mở rộng đề xuất |
| IsActive | bool | INTEGER | - | Không | Trạng thái tài khoản, mặc định true |

**Ràng buộc**

- PK: Id.
- UQ: NormalizedUserName theo cấu hình Identity.
- INDEX: NormalizedEmail.
- Email hợp lệ và duy nhất ở cấp ứng dụng nếu được dùng làm thông tin đăng nhập.
- Có thể bổ sung unique index cho NormalizedEmail khi nhóm chốt mỗi email chỉ có một tài khoản.
- Không lưu mật khẩu dạng plaintext.
- IsActive được kiểm tra trong luồng đăng nhập và kiểm soát truy cập.
- Không thay thế cơ chế SecurityStamp và Lockout của Identity.

### 4.7.2. Bảng AspNetRoles

**Mục đích:** Quản lý các vai trò trong hệ thống.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| Id | string | TEXT | PK | Không | Mã vai trò |
| Name | string? | TEXT | - | Có | Tên vai trò |
| NormalizedName | string? | TEXT | UQ | Có | Tên vai trò chuẩn hóa |
| ConcurrencyStamp | string? | TEXT | - | Có | Kiểm soát đồng thời |

Vai trò nghiệp vụ dự kiến:

- Customer.
- Staff.
- Admin.

Guest là người dùng chưa xác thực, không phải role bắt buộc trong database.

### 4.7.3. Bảng AspNetUserRoles

**Mục đích:** Quản lý quan hệ nhiều-nhiều giữa tài khoản và vai trò.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| UserId | string | TEXT | PK, FK | Không | Tham chiếu AspNetUsers.Id |
| RoleId | string | TEXT | PK, FK | Không | Tham chiếu AspNetRoles.Id |

- Composite PK: UserId, RoleId.
- AspNetUsers (1) – (N) AspNetUserRoles.
- AspNetRoles (1) – (N) AspNetUserRoles.
- Không cho phép gán trùng cùng một role cho tài khoản.

### 4.7.4. Bảng AspNetUserClaims

**Mục đích:** Lưu các claims được gắn với người dùng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã claim |
| UserId | string | TEXT | FK | Không | Mã tài khoản |
| ClaimType | string? | TEXT | - | Có | Loại claim |
| ClaimValue | string? | TEXT | - | Có | Giá trị claim |

- FK: UserId → AspNetUsers.Id.
- AspNetUsers (1) – (N) AspNetUserClaims.

### 4.7.5. Bảng AspNetRoleClaims

**Mục đích:** Lưu các claims được gắn với vai trò.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| Id | int | INTEGER | PK | Không | Mã claim |
| RoleId | string | TEXT | FK | Không | Mã vai trò |
| ClaimType | string? | TEXT | - | Có | Loại claim |
| ClaimValue | string? | TEXT | - | Có | Giá trị claim |

- FK: RoleId → AspNetRoles.Id.
- AspNetRoles (1) – (N) AspNetRoleClaims.

### 4.7.6. Bảng AspNetUserLogins

**Mục đích:** Quản lý liên kết đăng nhập thông qua nhà cung cấp bên ngoài nếu chức năng này được sử dụng.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| LoginProvider | string | TEXT | PK | Không | Nhà cung cấp đăng nhập |
| ProviderKey | string | TEXT | PK | Không | Mã người dùng tại nhà cung cấp |
| ProviderDisplayName | string? | TEXT | - | Có | Tên hiển thị |
| UserId | string | TEXT | FK | Không | Mã tài khoản nội bộ |

- Composite PK: LoginProvider, ProviderKey.
- FK: UserId → AspNetUsers.Id.
- AspNetUsers (1) – (N) AspNetUserLogins.

### 4.7.7. Bảng AspNetUserTokens

**Mục đích:** Lưu các token được Identity quản lý.

| Thuộc tính | Kiểu C# | Kiểu SQLite | Khóa | Nullable | Ý nghĩa |
|---|---|---|---|---|---|
| UserId | string | TEXT | PK, FK | Không | Mã tài khoản |
| LoginProvider | string | TEXT | PK | Không | Nhà cung cấp token |
| Name | string | TEXT | PK | Không | Tên token |
| Value | string? | TEXT | - | Có | Giá trị token |

- Composite PK: UserId, LoginProvider, Name.
- FK: UserId → AspNetUsers.Id.
- AspNetUsers (1) – (N) AspNetUserTokens.

### 4.7.8. Nguyên tắc quản lý Identity

- Sử dụng UserManager, SignInManager và RoleManager.
- Không tự xây dựng bảng lưu mật khẩu riêng.
- Không tự xây dựng thuật toán password hashing.
- Không tạo các bảng Customer, Staff hoặc Admin riêng chỉ để phân quyền.
- Không công khai PasswordHash, SecurityStamp hoặc token.
- Khách đăng ký thông thường chỉ được cấp role Customer.
- Role Staff và Admin được cấp thông qua quy trình quản trị.
- Không cho phép tự lựa chọn role quản trị khi đăng ký.
- Cấu hình xóa dữ liệu nội bộ Identity giữ theo framework nếu phù hợp.
- Tài khoản đã phát sinh giao dịch được ưu tiên vô hiệu hóa thay vì xóa cứng.
- Các bảng nghiệp vụ tham chiếu AspNetUsers sử dụng Restrict.
- Kiểm tra SchemaVersion và MaxLengthForKeys tại runtime và design-time trước khi tạo migration.

**Yêu cầu liên quan:** F06, F07, F08, F34, BR07, NFR04, NFR05.

---

## 5. Quan hệ giữa các thực thể

### 5.1. Quan hệ nghiệp vụ chính

| Bảng cha | Bảng con | Khóa ngoại tại bảng con | Quan hệ |
|---|---|---|---|
| Categories | Products | CategoryId | 1:N |
| Products | ProductOptions | ProductId | 1:N |
| AspNetUsers | UserAddresses | UserId | 1:N |
| AspNetUsers | ProductViewHistory | UserId | 1:N |
| Products | ProductViewHistory | ProductId | 1:N |
| OrderItems | ProductReviews | OrderItemId | 1:0..1 |
| AspNetUsers | CartItems | UserId | 1:N |
| ProductOptions | CartItems | ProductOptionId | 1:N |
| ProductOptions | ProductOptionPromotions | ProductOptionId | 1:N |
| AspNetUsers | Orders | UserId | 1:N |
| Orders | OrderItems | OrderId | 1:N |
| Products | OrderItems | ProductId | 1:N |
| OrderItems | OrderItemRevisions | OrderItemId, ProductId | 1:N |
| ProductOptions | OrderItemRevisions | ProductOptionId, ProductId | 1:N |
| CartItems | DesignFiles | CartItemId | 1:N |
| OrderItemRevisions | DesignFiles | OrderItemRevisionId | 1:N |
| Orders | Quotes | OrderId | 1:N |
| ShippingFees | Quotes | ShippingFeeId | 1:N |
| Vouchers | Quotes | VoucherId | 1:N |
| Quotes | QuoteItems | QuoteId, OrderId | 1:N |
| OrderItems | QuoteItems | OrderItemId, OrderId | 1:N |
| OrderItemRevisions | QuoteItems | OrderItemRevisionId, OrderItemId | 1:N |
| Quotes | Payments | QuoteId | 1:N |
| PreOrderBatches | PreOrderBatchItems | PreOrderBatchId | 1:N |
| Orders | PreOrderBatchItems | OrderId | 1:N |
| Quotes | PreOrderBatchItems | QuoteId, OrderId | 1:N |
| Orders | OrderStatusHistory | OrderId | 1:N |

### 5.2. Quan hệ ghi nhận người thực hiện

| Bảng con | Khóa ngoại tham chiếu AspNetUsers |
|---|---|
| OrderItemRevisions | CreatedByUserId |
| OrderItemRevisions | ReviewedByUserId |
| DesignFiles | UploadedByUserId |
| DesignFiles | ReviewedByUserId |
| Quotes | CreatedByUserId |
| Payments | ResolvedByUserId |
| PreOrderBatches | CreatedByUserId |
| PreOrderBatches | ClosedByUserId |
| PreOrderBatches | ExportedByUserId |
| PreOrderBatchItems | AddedByUserId |
| PreOrderBatchItems | RemovedByUserId |
| OrderStatusHistory | ChangedByUserId |

Mỗi quan hệ trên có cardinality một-nhiều. Khóa ngoại nullable hoặc bắt buộc được xác định tại mục 4.

### 5.3. Quan hệ Identity

| Bảng cha | Bảng con | Khóa ngoại | Quan hệ |
|---|---|---|---|
| AspNetUsers | AspNetUserRoles | UserId | 1:N |
| AspNetRoles | AspNetUserRoles | RoleId | 1:N |
| AspNetUsers | AspNetUserClaims | UserId | 1:N |
| AspNetRoles | AspNetRoleClaims | RoleId | 1:N |
| AspNetUsers | AspNetUserLogins | UserId | 1:N |
| AspNetUsers | AspNetUserTokens | UserId | 1:N |

### 5.4. Quan hệ nhiều-nhiều

| Thực thể thứ nhất | Thực thể thứ hai | Bảng liên kết |
|---|---|---|
| AspNetUsers | AspNetRoles | AspNetUserRoles |
| AspNetUsers | Products | ProductViewHistory |
| Quotes | OrderItemRevisions | QuoteItems |
| PreOrderBatches | Orders | PreOrderBatchItems |

Quan hệ giữa PreOrderBatches và Orders là nhiều-nhiều xét theo lịch sử. Tại một thời điểm, mỗi Order chỉ có tối đa một bản ghi gom đơn đang hoạt động.

### 5.5. Quan hệ tùy chọn

| Khóa ngoại | Cho phép NULL | Ý nghĩa |
|---|---|---|
| DesignFiles.CartItemId | Có | Không sử dụng khi file thuộc revision |
| DesignFiles.OrderItemRevisionId | Có | Không sử dụng khi file thuộc giỏ hàng |
| Quotes.ShippingFeeId | Có | Cho phép lưu báo giá không tham chiếu cấu hình phí nếu nghiệp vụ hợp lệ |
| Quotes.VoucherId | Có | Báo giá có thể không sử dụng voucher |
| OrderItemRevisions.ReviewedByUserId | Có | Revision có thể chưa được duyệt |
| DesignFiles.ReviewedByUserId | Có | File có thể chưa được duyệt |
| Payments.ResolvedByUserId | Có | Chưa phát sinh đối soát hoặc chưa xử lý |
| PreOrderBatches.ClosedByUserId | Có | Đợt chưa đóng |
| PreOrderBatches.ExportedByUserId | Có | Chưa xuất danh sách |
| PreOrderBatchItems.RemovedByUserId | Có | Chưa gỡ đơn hoặc gỡ tự động |
| OrderStatusHistory.ChangedByUserId | Có | Hành động tự động của hệ thống |

Đối với các quan hệ một-nhiều thông thường, thực thể cha có thể tồn tại khi chưa có bản ghi con. Riêng các yêu cầu như Order phải có ít nhất một OrderItem, revision phải đủ file và báo giá phải đầy đủ QuoteItems được kiểm tra tại tầng Service.

---

## 6. Ràng buộc và tính toàn vẹn dữ liệu

### 6.1. Khóa chính tổng hợp

| Bảng | Composite Primary Key |
|---|---|
| ProductViewHistory | UserId, ProductId |
| AspNetUserRoles | UserId, RoleId |
| AspNetUserLogins | LoginProvider, ProviderKey |
| AspNetUserTokens | UserId, LoginProvider, Name |

Các bảng nghiệp vụ còn lại sử dụng Id làm khóa chính.

### 6.2. Alternate Keys và Composite Foreign Keys

| Bảng cha | Alternate Key |
|---|---|
| ProductOptions | Id, ProductId |
| OrderItems | Id, ProductId |
| OrderItems | Id, OrderId |
| OrderItemRevisions | Id, OrderItemId |
| Quotes | Id, OrderId |

| Bảng con | Composite Foreign Key | Bảng tham chiếu |
|---|---|---|
| OrderItemRevisions | OrderItemId, ProductId | OrderItems(Id, ProductId) |
| OrderItemRevisions | ProductOptionId, ProductId | ProductOptions(Id, ProductId) |
| QuoteItems | QuoteId, OrderId | Quotes(Id, OrderId) |
| QuoteItems | OrderItemId, OrderId | OrderItems(Id, OrderId) |
| QuoteItems | OrderItemRevisionId, OrderItemId | OrderItemRevisions(Id, OrderItemId) |
| PreOrderBatchItems | QuoteId, OrderId | Quotes(Id, OrderId) |

Các khóa ngoại tổng hợp giúp ngăn việc liên kết:

- Quy cách in thuộc sản phẩm khác.
- Báo giá với sản phẩm thuộc đơn hàng khác.
- Revision không thuộc OrderItem tương ứng.
- Đợt gom đơn với báo giá của đơn hàng khác.

Các alternate key phải được cấu hình tại EF Core và thực thi thành khóa duy nhất hợp lệ trong SQLite.

### 6.3. Unique Constraints

| Bảng | Thuộc tính duy nhất |
|---|---|
| Categories | Slug |
| Products | Slug |
| ProductOptions | ProductId, Size, Material, PrintSides |
| ProductReviews | OrderItemId |
| Orders | OrderCode |
| Orders | UserId, CheckoutToken |
| OrderItemRevisions | OrderItemId, RevisionNumber |
| DesignFiles | CartItemId, Side, VersionNumber |
| DesignFiles | OrderItemRevisionId, Side |
| Quotes | OrderId, VersionNumber |
| QuoteItems | QuoteId, OrderItemId |
| Payments | PaymentCode |
| Payments | IdempotencyKey |
| Payments | Provider, ProviderTransactionId |
| ShippingFees | RegionCode |
| Vouchers | Code |
| PreOrderBatches | BatchCode |

Đối với các khóa duy nhất có thuộc tính nullable, cần kiểm tra hành vi UNIQUE của SQLite và áp dụng partial index khi cần.

### 6.4. Partial Unique Indexes

| Bảng | Thuộc tính | Điều kiện |
|---|---|---|
| UserAddresses | UserId | IsDefault = 1 |
| Quotes | OrderId | Status IN (0, 1, 2) |
| Payments | QuoteId | Status = 0 |
| Payments | QuoteId | Status = 1 |
| PreOrderBatchItems | OrderId | RemovedAt IS NULL |

Giải thích:

- Mỗi khách hàng có tối đa một địa chỉ mặc định.
- Mỗi đơn có tối đa một báo giá thuộc nhóm trạng thái đang hoạt động.
- Mỗi báo giá có tối đa một giao dịch Pending.
- Mỗi báo giá có tối đa một giao dịch Succeeded được phân bổ hợp lệ.
- Mỗi đơn có tối đa một bản ghi gom đơn đang hoạt động.

Các giá trị số nguyên trong điều kiện index phải thống nhất với enum tại mục 7.

### 6.5. Check Constraints

| Nhóm dữ liệu | Điều kiện |
|---|---|
| Số lượng đặt in | Quantity > 0 |
| Giá tham khảo | ReferencePrice >= 0 |
| Số mặt in | PrintSides IN (1, 2) |
| Điểm đánh giá | Rating BETWEEN 1 AND 5 |
| Phiên bản | VersionNumber > 0 hoặc RevisionNumber > 0 |
| Dung lượng file | FileSize > 0 |
| Chủ sở hữu file | Chỉ một trong CartItemId và OrderItemRevisionId có giá trị |
| Giá trị báo giá | TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount |
| Giảm giá | DiscountAmount BETWEEN 0 AND Subtotal |
| Thanh toán | Amount > 0 |
| Thời hạn voucher | EndAt > StartAt |
| Thời hạn đợt gom | CloseAt > OpenAt |
| Boolean | Giá trị thuộc tập 0, 1 |
| Enum | Giá trị thuộc tập trạng thái hợp lệ |
| Kiểm duyệt từ chối | Phải có lý do từ chối |
| Hủy đơn | Phải có thời điểm và lý do hủy |

Các điều kiện phụ thuộc trạng thái và nullable phải sử dụng CHECK phù hợp để tránh trường hợp biểu thức SQL nhận NULL nhưng không bị từ chối.

### 6.6. Chiến lược Index

Các chỉ mục được sử dụng cho:

- Tìm sản phẩm theo danh mục và trạng thái hoạt động.
- Truy xuất quy cách theo sản phẩm.
- Truy xuất đơn hàng theo khách hàng, trạng thái và thời điểm tạo.
- Xác định revision và báo giá theo số phiên bản.
- Truy xuất giao dịch theo báo giá và trạng thái.
- Truy xuất các đợt đang tiếp nhận đơn.
- Truy xuất thành viên của từng đợt.
- Sắp xếp lịch sử trạng thái và lịch sử xem sản phẩm.

Không tạo chỉ mục trùng lặp nếu primary key, unique constraint hoặc composite index hiện có đã đáp ứng truy vấn.

Các chỉ mục bổ sung phục vụ tìm kiếm và lọc giá được điều chỉnh sau khi kiểm tra truy vấn thực tế.

### 6.7. Delete Behavior

| Quan hệ | Hành vi xóa |
|---|---|
| Categories → Products | Restrict |
| Products → ProductOptions | Restrict |
| Products → OrderItems | Restrict |
| Products → ProductViewHistory | Restrict |
| AspNetUsers → Bảng nghiệp vụ | Restrict |
| ProductOptions → CartItems | Restrict |
| ProductOptions → OrderItemRevisions | Restrict |
| Orders → OrderItems | Restrict |
| Orders → Quotes | Restrict |
| Orders → OrderStatusHistory | Restrict |
| Orders → PreOrderBatchItems | Restrict |
| OrderItems → OrderItemRevisions | Restrict |
| OrderItems → QuoteItems | Restrict |
| OrderItems → ProductReviews | Restrict |
| OrderItemRevisions → DesignFiles | Restrict |
| OrderItemRevisions → QuoteItems | Restrict |
| CartItems → DesignFiles | Cascade |
| Quotes → QuoteItems | Restrict |
| Quotes → Payments | Restrict |
| Quotes → PreOrderBatchItems | Restrict |
| ShippingFees → Quotes | Restrict |
| Vouchers → Quotes | Restrict |
| PreOrderBatches → PreOrderBatchItems | Restrict |

Các quan hệ nội bộ Identity giữ theo cấu hình framework đã được kiểm tra.

Cascade chỉ được sử dụng có chủ đích đối với file tạm trong giỏ hàng và các dữ liệu phụ trợ phù hợp của Identity.

### 6.8. Phân chia trách nhiệm kiểm tra

| Quy tắc | Database | Service/Authorization |
|---|---|---|
| Khóa chính và khóa ngoại | Có | Kiểm tra bổ sung |
| Không trùng mã nghiệp vụ | Có | Có |
| Số lượng và giá trị hợp lệ | Có | Có |
| Kiểu trạng thái hợp lệ | Có | Có |
| Chuyển trạng thái đúng quy trình | Không trực tiếp | Có |
| Kiểm tra đầy đủ file theo số mặt in | Không trực tiếp | Có |
| Kiểm tra revision hiện hành | Không trực tiếp | Có |
| Kiểm tra tính đầy đủ của QuoteItems | Không trực tiếp | Có |
| Kiểm tra tổng tiền liên bảng | Không trực tiếp | Có |
| Xác minh kết quả thanh toán | Không | Có |
| Kiểm tra giới hạn voucher | Một phần | Có |
| Điều kiện gom đơn BR03 | Một phần | Có |
| Không sử dụng file cũ BR04 | Một phần | Có |
| Phân quyền và quyền sở hữu | Không trực tiếp | Có |
| Khóa dữ liệu giao dịch | Một phần | Có |

### 6.9. Transaction Management

Các thao tác sau phải được thực hiện bằng transaction phù hợp:

- Checkout và chuyển dữ liệu giỏ hàng thành đơn hàng.
- Tạo revision mới và làm mất hiệu lực báo giá không còn phù hợp.
- Kiểm duyệt file và cập nhật trạng thái tổng thể.
- Gửi, xác nhận hoặc thay thế báo giá.
- Tạo giao dịch và giữ lượt voucher.
- Xử lý kết quả thanh toán.
- Thêm hoặc gỡ đơn khỏi đợt pre-order.
- Đóng và khóa đợt sản xuất.
- Hủy đơn hàng.
- Cập nhật trạng thái và ghi lịch sử.
- Thay đổi địa chỉ mặc định.

Các thao tác kiểm tra rồi ghi dữ liệu phải được bảo vệ khỏi race condition.

Đối với file vật lý và cổng thanh toán bên ngoài, transaction SQLite không thể tự động rollback các tác động bên ngoài database. Vì vậy, cần áp dụng staging file, xử lý bù, idempotency và đối soát phù hợp.

Không giữ transaction ghi SQLite trong thời gian chờ gọi dịch vụ bên ngoài.

### 6.10. Concurrency Control

- Orders sử dụng ConcurrencyToken làm token do ứng dụng quản lý.
- PreOrderBatches sử dụng token riêng cho các thao tác gom và đóng đợt.
- CartItems sử dụng token để phát hiện thay đổi giỏ hàng đồng thời.
- Token được tạo mới mỗi khi thực hiện thay đổi nghiệp vụ liên quan.
- Các thao tác thay đổi revision, báo giá, thanh toán, gom đơn và hủy đơn phải kiểm tra token của Orders.
- Thao tác thêm, gỡ và đóng đợt phải kiểm tra token của PreOrderBatches.
- Khi phát hiện xung đột, hệ thống nạp lại dữ liệu và kiểm tra điều kiện trước khi thử lại.
- Các thao tác kiểm tra giới hạn voucher sử dụng write transaction phù hợp với SQLite.
- Callback thanh toán được xử lý bằng mã giao dịch duy nhất và chuyển trạng thái có điều kiện.
- Không sử dụng database-generated rowversion của SQL Server.

### 6.11. Chuẩn hóa và snapshot

Các bảng được tổ chức nhằm hạn chế nhóm dữ liệu lặp, phụ thuộc bộ phận và phụ thuộc bắc cầu không cần thiết.

Một số thuộc tính được lưu có chủ đích để bảo toàn lịch sử:

- Địa chỉ giao hàng trong Orders.
- Quy cách và giá tham khảo trong OrderItemRevisions.
- Mã voucher, mức giảm và phí vận chuyển trong Quotes.
- Giá và thành tiền chính thức trong QuoteItems.

Các thuộc tính khóa tổng hợp được lặp lại tại OrderItemRevisions, QuoteItems và PreOrderBatchItems nhằm thực thi tính toàn vẹn tham chiếu, không phải sự dư thừa tùy tiện.

### 6.12. Khả năng tương thích SQLite

- Bật thực thi khóa ngoại trên các kết nối SQLite.
- Kiểm tra cấu hình Foreign Keys=True khi triển khai.
- Sử dụng INTEGER để lưu tiền VNĐ.
- Quản lý DateTime nghiệp vụ theo UTC.
- Không sử dụng schema hoặc sequence riêng của SQL Server.
- Cấu hình rõ ràng alternate key, composite foreign key và partial unique index.
- Kiểm tra migration có thao tác rebuild bảng.
- Ưu tiên đưa các ràng buộc chính vào initial migration.
- Thực hiện kiểm thử với SQLite thực tế, không chỉ dùng EF Core InMemory provider.

**Xác minh khi triển khai V2.2 (PB-05).** Kiểm tra SQL và schema sau initial migration trên SQLite thực tế, gồm thực thi FK, alternate key/composite FK, CHECK và partial unique index. Đối chiếu cấu hình EF Core/Identity tại runtime và design-time, kiểm tra migration có rebuild bảng, chạy seed dữ liệu demo và các ca theo mục 11.8 và 12.3. Ghi lại kết quả và giới hạn triển khai khi có ứng dụng và môi trường kiểm thử. Các bước này chưa được thực hiện trong GD2-06.

---

## 7. Quản lý trạng thái nghiệp vụ

### 7.1. OrderStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | PendingReview | Chờ kiểm tra yêu cầu đặt in |
| 1 | RevisionRequired | Cần điều chỉnh thiết kế hoặc quy cách |
| 2 | AwaitingQuoteConfirmation | Chờ khách xác nhận báo giá |
| 3 | AwaitingPayment | Chờ thanh toán |
| 4 | Paid | Đã thanh toán hợp lệ |
| 5 | Batched | Đã đưa vào đợt gom đơn |
| 6 | InProduction | Đang sản xuất |
| 7 | Shipping | Đang vận chuyển |
| 8 | Completed | Đã hoàn tất |
| 9 | Cancelled | Đã hủy |
| 10 | OnHold | Tạm dừng do vấn đề cần xử lý |

### 7.2. DesignReviewStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | Pending | Chờ kiểm duyệt |
| 1 | Approved | Đã duyệt |
| 2 | Rejected | Bị từ chối |

Enum được sử dụng cho DesignFiles và OrderItemRevisions.

### 7.3. QuoteStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | Draft | Báo giá nháp |
| 1 | Sent | Đã gửi khách hàng |
| 2 | Accepted | Khách hàng đã xác nhận |
| 3 | Rejected | Khách hàng từ chối |
| 4 | Superseded | Bị thay thế hoặc mất hiệu lực |
| 5 | Expired | Hết hiệu lực trước thanh toán |

### 7.4. PaymentStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | Pending | Đang chờ kết quả thanh toán |
| 1 | Succeeded | Đã xác minh và phân bổ hợp lệ cho báo giá |
| 2 | Failed | Giao dịch thất bại |
| 3 | Cancelled | Giao dịch được xác nhận đã hủy |
| 4 | Expired | Phiên thanh toán được xác nhận hết hiệu lực |
| 5 | ReceivedUnapplied | Đã nhận tiền nhưng chưa thể phân bổ hợp lệ |

ReceivedUnapplied được sử dụng cho giao dịch trùng thực tế, sai số tiền, sai đơn vị tiền tệ hoặc thanh toán đến muộn.

### 7.5. ReconciliationStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | None | Không phát sinh yêu cầu đối soát |
| 1 | Required | Cần kiểm tra hoặc xử lý |
| 2 | Resolved | Đã xử lý và ghi nhận kết quả |

Việc đối soát không làm mất thông tin số tiền đã thực nhận.

### 7.6. BatchStatus

| Giá trị | Trạng thái | Ý nghĩa |
|---:|---|---|
| 0 | Draft | Đợt đang chuẩn bị |
| 1 | Open | Đang tiếp nhận đơn |
| 2 | Closed | Đã đóng và khóa dữ liệu |
| 3 | Cancelled | Đã hủy |

Không lưu trạng thái sản xuất riêng tại PreOrderBatches trong phương án cơ sở để tránh trùng lặp với trạng thái đơn hàng.

### 7.7. PrintSide

| Giá trị | Trạng thái |
|---:|---|
| 0 | Front |
| 1 | Back |

### 7.8. DiscountType

| Giá trị | Loại giảm giá |
|---:|---|
| 0 | Percentage |
| 1 | FixedAmount |

### 7.9. Luồng trạng thái đơn hàng

#### 7.9.1. Luồng trạng thái chính

Luồng trạng thái chính của đơn hàng:

`PendingReview → AwaitingQuoteConfirmation → AwaitingPayment → Paid → Batched → InProduction → Shipping → Completed`

Ý nghĩa từng bước:

1. **PendingReview – Chờ kiểm duyệt:** Đơn hàng được tạo sau checkout và chờ Staff/Admin tiếp nhận, kiểm tra yêu cầu đặt in cùng thiết kế.
2. **RevisionRequired – Cần chỉnh sửa:** Staff/Admin xác định thiết kế hoặc quy cách chưa đạt yêu cầu. Khách hàng cần cập nhật revision theo nội dung được yêu cầu.
3. **AwaitingQuoteConfirmation – Chờ khách xác nhận báo giá:** Thiết kế đã được duyệt và báo giá hợp lệ đã được gửi cho khách hàng (`QuoteStatus = Sent`).
4. **AwaitingPayment – Chờ thanh toán:** Khách hàng đã xác nhận báo giá (`QuoteStatus = Accepted`). Đơn hàng chờ thanh toán theo báo giá đã xác nhận.
5. **Paid – Đã thanh toán:** Thanh toán đã được xác minh thành công, đúng báo giá và đủ điều kiện phân bổ (`PaymentStatus = Succeeded`).
6. **Batched – Đã gom vào đợt:** Staff/Admin đưa đơn hàng đủ điều kiện theo BR03 và BR04 vào một đợt đang mở.
7. **InProduction – Đang sản xuất:** Đợt gom đơn đã đóng, dữ liệu sản xuất đã được khóa và đơn hàng đủ điều kiện chuyển sản xuất.
8. **Shipping – Đang vận chuyển:** Đơn hàng đã chuyển sang giai đoạn giao hàng.
9. **Completed – Hoàn tất:** Đơn hàng được xác nhận đã hoàn tất.

`RevisionRequired` là nhánh xử lý khi thiết kế hoặc quy cách cần chỉnh sửa, không phải bước bắt buộc đối với mọi đơn hàng. Sau khi khách hàng gửi revision mới, đơn quay lại `PendingReview` để kiểm duyệt lại.

#### 7.9.2. Luồng điều chỉnh báo giá

Khi báo giá cần điều chỉnh nhưng chưa phát sinh thay đổi thiết kế hoặc quy cách, đơn hàng có thể tiếp tục ở trạng thái `AwaitingQuoteConfirmation` với phiên bản báo giá mới.

Báo giá cũ không còn phù hợp phải được chuyển sang `Superseded`. Báo giá mới được gửi cho khách hàng và sử dụng trạng thái `Sent`.

Khi khách hàng xác nhận báo giá mới, báo giá chuyển sang `Accepted` và đơn hàng chuyển sang `AwaitingPayment`.

#### 7.9.3. Luồng thay đổi thiết kế hoặc quy cách

Khi phát hiện thiết kế hoặc quy cách cần chỉnh sửa:

`PendingReview → RevisionRequired → PendingReview`

Đối với đơn đang ở `AwaitingQuoteConfirmation` hoặc `AwaitingPayment`, nếu phát sinh yêu cầu thay đổi cần kiểm duyệt lại, đơn có thể quay về `PendingReview`.

Quá trình này phải tạo revision mới, kiểm duyệt lại thiết kế và đánh giá hiệu lực của báo giá trước đó theo BR04. Không sử dụng kết quả Approved của revision cũ để thay thế kết quả kiểm duyệt revision hiện hành.

#### 7.9.4. Luồng tạm giữ và xử lý ngoại lệ

`OnHold` được sử dụng khi đơn hàng phát sinh vấn đề khiến quy trình không thể tiếp tục an toàn.

Các trường hợp có thể áp dụng:

- Đơn `Paid` hoặc `Batched` phát sinh vấn đề về thiết kế, thanh toán hoặc đối soát trước khi dữ liệu sản xuất được khóa.
- Đơn `Batched` không còn đáp ứng điều kiện sản xuất và cần xử lý trước khi đóng đợt.
- Có yêu cầu thay đổi sau thanh toán chưa được giải quyết.

Sau khi vấn đề được xử lý, đơn hàng chỉ được chuyển về trạng thái phù hợp khi các điều kiện nghiệp vụ tương ứng đã được kiểm tra lại.

Việc chuyển khỏi `OnHold` phải xác định rõ trạng thái tiếp tục dựa trên lịch sử và tình trạng nghiệp vụ hiện tại. Không tự động chuyển đơn sang `InProduction` chỉ vì vấn đề tạm giữ đã được giải quyết.

#### 7.9.5. Luồng hủy đơn

`Cancelled` là trạng thái kết thúc dành cho đơn hàng đáp ứng điều kiện hủy theo BR06.

Customer chỉ được hủy đơn thuộc tài khoản của mình khi đơn chưa thanh toán và hệ thống đã xác minh không còn giao dịch có khả năng thu tiền.

Với giao dịch `Pending` hoặc chưa xác định kết quả, phải chờ xác minh trước khi cho phép hủy. Không sử dụng riêng thông báo trên trình duyệt hoặc thời điểm hết hạn cục bộ làm căn cứ xác nhận giao dịch đã thất bại.

Khi đủ điều kiện hủy, Service cập nhật trạng thái, thời điểm, lý do hủy, lịch sử và vô hiệu hóa báo giá chưa thanh toán trong cùng transaction.

Nếu tiền thực nhận đến sau khi đơn đã hủy, giao dịch được ghi nhận bằng `ReceivedUnapplied` và chuyển sang đối soát. Trạng thái đơn vẫn giữ `Cancelled`.

Phương án cơ sở không mặc định cho phép hủy đơn sau khi đã thanh toán hoặc chuyển sản xuất. Chính sách hoàn tiền hoặc xử lý nghĩa vụ thanh toán sau thanh toán cần được nhóm xác nhận riêng.

### 7.10. Bảng quy tắc chuyển trạng thái

| Trạng thái nguồn | Trạng thái đích | Vai trò thực hiện | Điều kiện chuyển |
|---|---|---|---|
| Chưa có trạng thái | PendingReview | Customer / System | Customer checkout hợp lệ; hệ thống tạo đơn hàng và các dữ liệu liên quan |
| PendingReview | RevisionRequired | Staff / Admin | Kiểm tra phát hiện thiết kế hoặc quy cách cần chỉnh sửa |
| RevisionRequired | PendingReview | Customer / System | Khách gửi revision mới hợp lệ; hệ thống ghi nhận để kiểm duyệt lại |
| PendingReview | AwaitingQuoteConfirmation | Staff / Admin | Thiết kế và revision hiện hành được duyệt; báo giá hợp lệ được gửi cho khách |
| AwaitingQuoteConfirmation | AwaitingQuoteConfirmation | Staff / Admin | Báo giá cần điều chỉnh; báo giá cũ được thay thế và phiên bản mới được gửi |
| AwaitingQuoteConfirmation | AwaitingPayment | Customer / System | Customer xác nhận báo giá hợp lệ; Quote chuyển sang Accepted |
| AwaitingQuoteConfirmation | PendingReview | Staff / Admin | Phát sinh yêu cầu thay đổi thiết kế hoặc quy cách cần kiểm duyệt lại |
| AwaitingPayment | PendingReview | Staff / Admin | Phát sinh yêu cầu thay đổi thiết kế hoặc quy cách cần kiểm duyệt lại; báo giá cũ được đánh giá hiệu lực |
| AwaitingPayment | Paid | System | Thanh toán thành công đã được xác minh, đúng báo giá, đúng số tiền và đủ điều kiện phân bổ |
| Paid | Batched | Staff / Admin | Đơn đáp ứng BR03, BR04; đợt đang mở, còn thời gian tiếp nhận và chưa có thành viên đợt đang hoạt động |
| Batched | Paid | Staff / Admin | Đơn được gỡ khỏi đợt đang mở; đơn vẫn đủ điều kiện thanh toán và không còn thành viên đợt đang hoạt động |
| Batched | InProduction | Staff / Admin | Đợt đã Closed, dữ liệu đã khóa và đơn tiếp tục đáp ứng điều kiện sản xuất |
| InProduction | Shipping | Staff / Admin | Sản phẩm đã chuyển sang giai đoạn vận chuyển |
| Shipping | Completed | Staff / Admin | Đơn hàng được xác nhận hoàn tất |
| Paid | OnHold | Staff / Admin | Phát sinh vấn đề cần xử lý trước khi tiếp tục quy trình |
| Batched | OnHold | Staff / Admin | Phát sinh vấn đề nghiệp vụ khiến đơn chưa đủ điều kiện tiếp tục |
| OnHold | Trạng thái phù hợp trước khi tạm giữ | Staff / Admin | Vấn đề đã được giải quyết và các điều kiện của trạng thái tiếp tục đã được kiểm tra lại |
| PendingReview | Cancelled | Customer / System | Customer yêu cầu hủy đơn của mình; Service xác minh đủ điều kiện BR06 |
| RevisionRequired | Cancelled | Customer / System | Customer yêu cầu hủy đơn của mình; Service xác minh đủ điều kiện BR06 |
| AwaitingQuoteConfirmation | Cancelled | Customer / System | Customer yêu cầu hủy đơn của mình; Service xác minh đủ điều kiện BR06 |
| AwaitingPayment | Cancelled | Customer / System | Customer yêu cầu hủy đơn của mình; giao dịch đã được xác minh không còn khả năng thu tiền và đáp ứng BR06 |

**Nguyên tắc phân quyền và kiểm tra:**

- Customer chỉ được thao tác trên đơn hàng thuộc tài khoản của mình. Customer được xác nhận báo giá và yêu cầu hủy đơn khi đáp ứng BR06.
- Staff và Admin thực hiện tiếp nhận, kiểm duyệt, lập báo giá, gom đơn, đóng đợt và cập nhật tiến độ trong phạm vi quyền được cấp theo BR07.
- System xử lý kết quả thanh toán đã được xác minh và các cập nhật trạng thái phát sinh từ kết quả nghiệp vụ tự động.
- Không cho phép Customer tự chuyển trạng thái sang `Paid`, `Batched`, `InProduction`, `Shipping` hoặc `Completed`.
- Không cho phép chuyển sang `Cancelled` chỉ dựa trên việc `Orders.Status` chưa phải `Paid`. Service phải kiểm tra dữ liệu thanh toán và khả năng giao dịch còn được ghi nhận thành công theo BR06.
- Các trạng thái `Completed` và `Cancelled` là trạng thái kết thúc trong phương án cơ sở. Không tự ý chuyển ngược về trạng thái xử lý thông thường.

**Nguyên tắc ghi lịch sử:**

Mỗi lần thay đổi `Orders.Status`, hệ thống phải tạo bản ghi `OrderStatusHistory` tương ứng trong cùng transaction với thao tác cập nhật đơn hàng.

Bản ghi lịch sử cần ghi nhận:

- `OrderId`: Đơn hàng được thay đổi.
- `PreviousStatus`: Trạng thái trước khi thay đổi.
- `NewStatus`: Trạng thái sau khi thay đổi.
- `ChangedByUserId`: Tài khoản thực hiện; có thể null đối với thao tác hệ thống.
- `ChangedAt`: Thời điểm thay đổi.
- `Note`: Lý do hoặc nội dung giải thích thay đổi khi cần thiết.

Nếu cập nhật trạng thái thành công nhưng ghi lịch sử thất bại, toàn bộ transaction phải rollback để tránh dữ liệu đơn hàng và lịch sử không đồng nhất.

Các quy tắc chuyển trạng thái, kiểm tra quyền và điều kiện BR03–BR06 phải được thực thi tại Service phía server. CHECK constraint của database chỉ hỗ trợ kiểm tra tính hợp lệ của dữ liệu, không thay thế việc kiểm tra luồng chuyển trạng thái hoặc quyền thực hiện.

### 7.12. Sơ đồ vòng đời trạng thái đơn hàng

```mermaid
stateDiagram-v2
    [*] --> PendingReview: Checkout hợp lệ

    PendingReview --> RevisionRequired: Cần chỉnh sửa
    RevisionRequired --> PendingReview: Gửi revision mới
    PendingReview --> AwaitingQuoteConfirmation: Gửi báo giá

    AwaitingQuoteConfirmation --> AwaitingQuoteConfirmation: Gửi báo giá phiên bản mới
    AwaitingQuoteConfirmation --> AwaitingPayment: Khách xác nhận báo giá
    AwaitingQuoteConfirmation --> PendingReview: Cần kiểm duyệt lại

    AwaitingPayment --> Paid: Thanh toán xác minh thành công
    AwaitingPayment --> PendingReview: Cần kiểm duyệt lại

    Paid --> Batched: Gom đơn hợp lệ
    Batched --> Paid: Gỡ khỏi đợt đang mở
    Batched --> InProduction: Đợt đã đóng và đủ điều kiện

    InProduction --> Shipping: Chuyển vận chuyển
    Shipping --> Completed: Xác nhận hoàn tất

    Paid --> OnHold: Phát sinh vấn đề
    Batched --> OnHold: Phát sinh vấn đề
    OnHold --> Paid: Giải quyết và đủ điều kiện tiếp tục
    OnHold --> Batched: Giải quyết và đủ điều kiện tiếp tục

    PendingReview --> Cancelled: Hủy hợp lệ theo BR06
    RevisionRequired --> Cancelled: Hủy hợp lệ theo BR06
    AwaitingQuoteConfirmation --> Cancelled: Hủy hợp lệ theo BR06
    AwaitingPayment --> Cancelled: Hủy hợp lệ theo BR06

    Completed --> [*]
    Cancelled --> [*]
```

Sơ đồ trên thể hiện các trạng thái tổng quát của `Orders.Status`. Trạng thái báo giá, thanh toán, kiểm duyệt file và đợt gom đơn vẫn được quản lý độc lập tại các bảng tương ứng. Việc chuyển trạng thái chỉ được thực hiện khi thỏa mãn điều kiện nghiệp vụ và quyền thực hiện.

### 7.11. Nguồn dữ liệu trạng thái chính thức

| Nghiệp vụ | Nguồn dữ liệu |
|---|---|
| Trạng thái tổng quát | Orders |
| Phiên bản hiện hành | OrderItemRevisions |
| Kiểm duyệt từng file | DesignFiles |
| Kiểm duyệt tổng thể | OrderItemRevisions |
| Báo giá | Quotes |
| Thanh toán | Payments |
| Đối soát | Payments.ReconciliationStatus |
| Thành viên đợt gom | PreOrderBatchItems |
| Trạng thái đợt | PreOrderBatches |
| Lịch sử tiến độ | OrderStatusHistory |

Orders.Status là trạng thái tổng quát, không được sử dụng thay thế kết quả kiểm tra thanh toán, kiểm duyệt hoặc điều kiện gom đơn.

---

## 8. Quy tắc nghiệp vụ

### 8.1. BR01 – Checkout và báo giá

**Mục tiêu:** Tách quá trình gửi yêu cầu đặt in khỏi quá trình thanh toán.

**Bảng liên quan**

- CartItems.
- Orders.
- OrderItems.
- OrderItemRevisions.
- DesignFiles.
- Quotes.
- QuoteItems.
- Payments.

**Phương án thực hiện**

1. Kiểm tra quyền sở hữu giỏ hàng.
2. Kiểm tra sản phẩm, quy cách, số lượng và file thiết kế.
3. Tạo Orders và OrderItems.
4. Tạo revision đầu tiên cùng các file thiết kế tương ứng.
5. Khởi tạo trạng thái PendingReview.
6. Nhân viên kiểm duyệt và lập báo giá.
7. Khách hàng xác nhận đúng báo giá và bộ thiết kế.
8. Chỉ cho phép tạo Payment sau khi đáp ứng điều kiện xác nhận.

### 8.2. BR02 – Giá, voucher và phí vận chuyển

**Mục tiêu:** Bảo đảm số tiền thanh toán phản ánh đúng báo giá hợp lệ.

**Bảng liên quan**

- ProductOptions.
- OrderItemRevisions.
- Quotes.
- QuoteItems.
- ShippingFees.
- Vouchers.
- Payments.

**Công thức**

LineTotal = UnitPrice × Quantity.

Subtotal = Tổng LineTotal của QuoteItems.

TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount.

**Phương án thực hiện**

- Phân biệt giá tham khảo và giá chính thức.
- Kiểm tra voucher trước khi tạo giao dịch.
- Kiểm tra phí vận chuyển theo khu vực đã xác định.
- Không thay đổi trực tiếp tổng tiền khách đã xác nhận.
- Nếu điều kiện giá thay đổi, lập báo giá mới và yêu cầu xác nhận lại.
- Số tiền thanh toán phải khớp báo giá hợp lệ.
- Kiểm soát giới hạn voucher trong transaction.

### 8.3. BR03 – Điều kiện gom đơn

**Mục tiêu:** Chỉ chuyển các đơn đáp ứng đầy đủ điều kiện nghiệp vụ vào danh sách sản xuất.

**Điều kiện chính từ tài liệu nghiệp vụ**

- Thiết kế đã được duyệt.
- Báo giá đã được khách xác nhận.
- Thanh toán đã được xác nhận thành công.

**Điều kiện kiểm tra kỹ thuật bổ sung**

- Đơn hàng tồn tại và không bị hủy.
- Đơn không còn vấn đề đối soát chưa được giải quyết.
- Mỗi OrderItem có revision hiện hành.
- Tất cả revision hiện hành đều Approved.
- Tất cả file bắt buộc thuộc các revision hiện hành đều Approved.
- Báo giá Accepted thuộc đúng đơn hàng.
- QuoteItems bao phủ đầy đủ các OrderItems.
- QuoteItems tham chiếu đúng revision hiện hành.
- Payment Succeeded thuộc đúng báo giá.
- Số tiền thực nhận khớp tổng tiền báo giá.
- Kết quả thanh toán đã được xác minh.
- Đơn chưa có bản ghi gom đơn đang hoạt động.
- Đợt đang mở và còn trong thời gian tiếp nhận.

**Bảng liên quan**

- Orders.
- OrderItems.
- OrderItemRevisions.
- DesignFiles.
- Quotes.
- QuoteItems.
- Payments.
- PreOrderBatches.
- PreOrderBatchItems.

**Logic đề xuất**

    IsEligibleForBatch(Order, Batch):

        Kiểm tra Order tồn tại

        Kiểm tra Order.Status phù hợp

        Kiểm tra Batch.Status = Open

        Kiểm tra thời gian tiếp nhận hợp lệ

        Kiểm tra chưa có thành viên đợt đang hoạt động

        Lấy revision hiện hành của từng OrderItem

        Kiểm tra tất cả revision đã Approved

        Kiểm tra đủ file và tất cả file đã Approved

        Lấy báo giá Accepted của Order

        Kiểm tra QuoteItems bao phủ đúng các revision hiện hành

        Kiểm tra Payment Succeeded thuộc Quote

        Kiểm tra số tiền và kết quả xác minh

        Kiểm tra không còn vấn đề đối soát

        Nếu tất cả điều kiện hợp lệ:

            Tạo PreOrderBatchItem

            Cập nhật Order.Status = Batched

            Ghi OrderStatusHistory

        Ngược lại:

            Từ chối gom đơn và ghi rõ lý do

Quá trình kiểm tra và cập nhật phải được thực hiện trong cùng transaction.

Khi đóng đợt, kiểm tra lại các điều kiện nghiệp vụ tương ứng với những thành viên đã được gom. Khi kiểm tra thành viên đã tồn tại, không áp dụng lại điều kiện chưa có bản ghi gom đơn như đối với thao tác thêm mới.

### 8.4. BR04 – Không sử dụng file thiết kế cũ

**Mục tiêu:** Bảo đảm dữ liệu sản xuất phản ánh đúng phiên bản thiết kế và quy cách đã được xác nhận.

**Bảng liên quan**

- OrderItems.
- OrderItemRevisions.
- DesignFiles.
- Quotes.
- QuoteItems.
- Payments.
- PreOrderBatchItems.

**Nguyên tắc**

- Không ghi đè phiên bản yêu cầu đặt in đã được lưu.
- Mỗi thay đổi ảnh hưởng đến sản xuất phải tạo revision mới.
- Revision mới phải được kiểm duyệt lại.
- Báo giá phải tham chiếu chính xác revision được xác nhận.
- Không sử dụng thanh toán của báo giá cũ để tự động xác nhận báo giá mới.
- Dữ liệu đã khóa trong đợt sản xuất không được chỉnh sửa trực tiếp.

**Quy trình thay đổi thiết kế trước thanh toán**

1. Kiểm tra đơn có được phép chỉnh sửa hay không.
2. Kiểm tra không có giao dịch thanh toán đang chờ giải quyết.
3. Tạo OrderItemRevision mới.
4. Tạo bộ bản ghi DesignFiles tương ứng.
5. Đặt trạng thái kiểm duyệt Pending.
6. Chuyển báo giá không còn phù hợp sang Superseded.
7. Cập nhật đơn trở về trạng thái chờ kiểm duyệt.
8. Ghi lịch sử và kiểm duyệt lại trước khi lập báo giá mới.

**Trường hợp một mặt thiết kế thay đổi**

Nếu sản phẩm có hai mặt và khách chỉ thay đổi mặt trước:

- Tạo revision mới.
- File Front sử dụng nội dung mới.
- File Back có thể tái sử dụng StorageKey nếu nội dung không đổi.
- Tạo bản ghi DesignFiles mới cho cả hai mặt.
- Kiểm tra và xác nhận lại bộ thiết kế theo quy cách hiện hành.

**Trường hợp quy cách thay đổi nhưng file không đổi**

- Tạo revision mới với snapshot quy cách mới.
- Có thể tái sử dụng file vật lý.
- Không tự động sao chép kết quả Approved của revision cũ.
- Báo giá trước đó phải được đánh giá lại.

**Trường hợp thay đổi sau thanh toán**

- Không cho phép khách chỉnh sửa trực tiếp.
- Chuyển yêu cầu đến nhân viên xử lý.
- Không tự động thu tiền lần nữa.
- Không xóa hoặc thay đổi sai bản chất giao dịch đã thành công.
- Chặn chuyển sản xuất nếu yêu cầu thay đổi chưa được giải quyết.
- Chỉ tạo revision và báo giá mới sau khi có phương án xử lý nghĩa vụ thanh toán phù hợp.
- Nếu đơn thuộc đợt đang mở và mất điều kiện sản xuất, phải gỡ đơn hoặc tạm chặn việc đóng đợt.
- Nếu đợt đã đóng, không chỉnh sửa trực tiếp dữ liệu đã khóa.

**Ví dụ minh họa**

| Revision | Quy cách | Thiết kế | Trạng thái |
|---|---|---|---|
| Revision 1 | 20 × 60 cm | File A | Rejected |
| Revision 2 | 20 × 60 cm | File B | Approved |
| Revision 3 | 30 × 70 cm | File B | Pending |

Revision 3 là phiên bản hiện hành. Vì vậy, việc Revision 2 đã được duyệt không đủ để xác nhận điều kiện sản xuất cho Revision 3.

**Truy xuất danh sách sản xuất**

    PreOrderBatchItems

        → Quotes

        → QuoteItems

        → OrderItemRevisions

        → DesignFiles

Khi xuất dữ liệu, hệ thống sử dụng báo giá và revision đã khóa, không truy vấn tùy ý file mới nhất của sản phẩm.

### 8.5. BR05 – Tiến độ sản xuất

- Staff hoặc Admin cập nhật tiến độ theo quyền được cấp.
- Trạng thái đơn hàng được lưu tại Orders.
- Thay đổi trạng thái và ghi chú được lưu tại OrderStatusHistory.
- Thời điểm giao hàng dự kiến được lưu tại EstimatedDeliveryAt.
- TrackingNumber hỗ trợ theo dõi giao hàng.
- Không tích hợp trực tiếp API xưởng hoặc vận chuyển trong phạm vi hiện tại.

### 8.6. BR06 – Hủy đơn

- Customer chỉ được hủy đơn chưa thanh toán của mình khi đáp ứng điều kiện công bố và đã xác minh không còn giao dịch có khả năng thu tiền.
- Với `Pending` hoặc kết quả chưa xác định, chờ xác minh kết quả trước khi cho hủy và giữ lượt voucher trong thời gian đó. Kết quả hiển thị trên trình duyệt hoặc thời gian hết hạn cục bộ chưa đủ căn cứ để hủy hoặc giải phóng lượt giữ.
- Khi ghi hủy, Service kiểm tra lại dữ liệu đơn, báo giá và thanh toán trong transaction và áp dụng kiểm tra đồng thời với xử lý kết quả thanh toán theo mục 6.9–6.10. Khi đủ điều kiện, ghi `Cancelled`, thời điểm, lý do, lịch sử và vô hiệu hóa báo giá chưa thanh toán trong cùng transaction.
- Nếu tiền thực nhận đến sau khi đơn đã hủy, ghi `ReceivedUnapplied`, đánh dấu `ReconciliationStatus = Required` và giữ trạng thái đơn `Cancelled`.
- Điều kiện hủy chi tiết, quy trình đối soát và chính sách hoàn tiền/thu thêm còn chờ nhóm xác nhận. Phương án cơ sở chưa mặc định cho phép hủy hoặc hoàn tiền sau khi đơn chuyển sản xuất.

### 8.7. BR07 – Phân quyền

- Guest chỉ truy cập dữ liệu công khai.
- Customer phải đăng nhập trước khi upload thiết kế hoặc thao tác giỏ hàng cá nhân. Các thao tác trên dữ liệu riêng chỉ áp dụng cho dữ liệu thuộc tài khoản của mình.
- Staff và Admin thực hiện các nghiệp vụ F22–F28 trong phạm vi quyền được cấp, gồm tiếp nhận đơn, kiểm duyệt, báo giá, tra cứu thanh toán, gom và đóng đợt, xuất danh sách và cập nhật tiến độ.
- Admin quản lý tài khoản, phân quyền, sản phẩm, cấu hình và xem thống kê quản trị theo F35.
- Các thao tác quan trọng phải được kiểm tra quyền ở phía server.
- Không dựa riêng vào việc ẩn nút hoặc menu trên giao diện.

### 8.8. Ma trận đối chiếu yêu cầu chức năng

| Mã | Chức năng | Bảng hoặc cơ chế hỗ trợ |
|---|---|---|
| F01 | Trang chủ và khuyến mãi | Products, ProductOptions, ProductOptionPromotions |
| F02 | Danh mục sản phẩm | Categories, Products |
| F03 | Chi tiết sản phẩm | Products, ProductOptions, ProductOptionPromotions, ProductReviews |
| F04 | Tìm kiếm, lọc và sắp xếp | Categories, Products, ProductOptions, ProductOptionPromotions |
| F05 | Thông tin pre-order | PreOrderBatches, nội dung tĩnh |
| F06 | Đăng ký | Identity |
| F07 | Đăng nhập và đăng xuất | Identity |
| F08 | Thông tin cá nhân và địa chỉ | AspNetUsers, UserAddresses |
| F09 | Lịch sử xem và mua | ProductViewHistory, Orders, OrderItems |
| F10 | Đánh giá sản phẩm | ProductReviews, OrderItems, Orders |
| F11 | Quy cách in | ProductOptions, CartItems |
| F12 | Upload thiết kế | DesignFiles, OrderItemRevisions |
| F13 | Mockup 2D | Products, ProductOptions, DesignFiles |
| F14 | Giỏ hàng | CartItems, DesignFiles |
| F15 | Checkout | Orders, OrderItems, OrderItemRevisions, DesignFiles |
| F16 | Xác nhận báo giá và thiết kế | Quotes, QuoteItems, OrderItemRevisions |
| F17 | Voucher | Vouchers, Quotes, Payments |
| F18 | Phí giao hàng và tổng tiền | ShippingFees, Quotes, QuoteItems |
| F19 | Thanh toán | Payments, Quotes |
| F20 | Theo dõi đơn hàng | Orders, OrderStatusHistory |
| F21 | Hủy đơn | Orders, Quotes, Payments, OrderStatusHistory |
| F22 | Tiếp nhận và xử lý đơn | Orders, OrderItems |
| F23 | Kiểm duyệt thiết kế | DesignFiles, OrderItemRevisions |
| F24 | Quản lý báo giá | Quotes, QuoteItems |
| F25 | Tra cứu thanh toán | Payments, Quotes |
| F26 | Quản lý đợt pre-order | PreOrderBatches |
| F27 | Gom đơn và xuất danh sách | PreOrderBatchItems, Quotes, QuoteItems, DesignFiles |
| F28 | Cập nhật tiến độ | Orders, OrderStatusHistory |
| F29 | Quản lý sản phẩm | Products, ProductOptions |
| F30 | Quản lý danh mục | Categories |
| F31 | Quản lý bảng giá | ProductOptions |
| F32 | Quản lý phí giao hàng | ShippingFees |
| F33 | Quản lý khuyến mãi | ProductOptionPromotions, Vouchers, Quotes, Payments |
| F34 | Tài khoản và phân quyền | Identity |
| F35 | Thống kê hoạt động | Orders, OrderItems, QuoteItems, Payments, AspNetUsers |
| F36 | Thông báo email | Phát triển sau |
| F37 | Lưu và đặt lại thiết kế | Phát triển sau |

Ma trận phản ánh khả năng hỗ trợ ở cấp thiết kế. Không đồng nghĩa với việc các chức năng đã được lập trình hoặc kiểm thử thành công.

### 8.9. Dữ liệu phục vụ thống kê

| Chỉ số | Nguồn dữ liệu và phương pháp |
|---|---|
| Doanh thu thanh toán hợp lệ | Tổng Payments.Succeeded theo thời điểm xác minh |
| Số đơn hàng | Đếm Orders theo khoảng thời gian |
| Đơn hàng theo trạng thái | Nhóm theo Orders.Status |
| Sản phẩm bán chạy | Tổng Quantity của revision thuộc báo giá đã thanh toán hợp lệ, nhóm theo ProductId |
| Đơn đang sản xuất | Orders có trạng thái InProduction |
| Đơn đang vận chuyển | Orders có trạng thái Shipping |
| Khách hàng | AspNetUsers kết hợp AspNetUserRoles |
| Đơn đã hoàn tất | Orders có trạng thái Completed |
| Giá trị giảm giá | Quotes đã thanh toán hợp lệ |
| Giao dịch cần đối soát | Payments có ReconciliationStatus = Required |
| Đợt gom đơn | PreOrderBatches, PreOrderBatchItems |

Các chỉ số doanh thu không cộng trùng callback hoặc giao dịch ReceivedUnapplied. Nếu sau này triển khai hoàn tiền, cần điều chỉnh định nghĩa doanh thu và số tiền thực thu ròng.

Không cần tạo bảng Dashboard hoặc Statistics riêng trong phạm vi hiện tại.

---

## 9. Bảo mật và phân quyền

### 9.1. Ma trận quyền truy cập

| Chức năng | Guest | Customer | Staff | Admin |
|---|:---:|:---:|:---:|:---:|
| Xem sản phẩm công khai | Có | Có | Có | Có |
| Đăng ký tài khoản | Có | - | - | - |
| Quản lý hồ sơ cá nhân | Không | Có | Có | Có |
| Quản lý giỏ hàng cá nhân | Không | Giỏ của mình | Không theo role Staff | Không theo role Admin |
| Upload thiết kế cá nhân | Không | Giỏ/đơn của mình | Không theo role Staff | Không theo role Admin |
| Tạo yêu cầu đặt in | Không | Có | Không theo role Staff | Không theo role Admin |
| Xem đơn hàng cá nhân | Không | Đơn của mình | Không theo role Staff | Không theo role Admin |
| Tra cứu và xử lý yêu cầu đặt in (F22) | Không | Không | Theo quyền nghiệp vụ | Theo quyền nghiệp vụ |
| Xác nhận báo giá của khách | Không | Có | Không thay khách | Không thay khách |
| Kiểm duyệt thiết kế | Không | Không | Có | Có |
| Lập báo giá | Không | Không | Có | Có |
| Tra cứu thanh toán | Không | Đơn của mình | Có | Có |
| Quản lý đợt pre-order | Không | Không | Có | Có |
| Gom đơn, đóng đợt và xuất danh sách (F26–F27) | Không | Không | Theo quyền nghiệp vụ | Theo quyền nghiệp vụ |
| Cập nhật tiến độ | Không | Không | Có | Có |
| Quản lý sản phẩm | Không | Không | Không | Có |
| Quản lý voucher và phí ship | Không | Không | Không | Có |
| Quản trị tài khoản và role | Không | Không | Không | Có |
| Xem thống kê quản trị (F35) | Không | Không | Không | Có |

Quyền thao tác trên giỏ hoặc đơn cá nhân dựa trên role Customer và quyền sở hữu. Quyền vận hành của Staff/Admin áp dụng theo F22–F28, độc lập với quyền thao tác cá nhân. Cấu hình Authorization và phạm vi chi tiết của từng thao tác nghiệp vụ cần được đối chiếu khi triển khai.

### 9.2. Bảo vệ tài khoản

- Sử dụng ASP.NET Core Identity để xác thực.
- Mật khẩu được băm bằng cơ chế của framework.
- Áp dụng kiểm soát đăng nhập thất bại và lockout.
- Tài khoản bị vô hiệu hóa phải bị từ chối truy cập chức năng yêu cầu xác thực.
- Không hiển thị thông tin xác thực nhạy cảm.
- Kiểm soát quyền cấp và thu hồi role quản trị.

### 9.3. Kiểm soát quyền sở hữu dữ liệu

- Mọi truy vấn Orders của khách hàng phải kiểm tra UserId.
- Upload thiết kế và thao tác CartItems yêu cầu xác thực Customer trước khi tiếp nhận thao tác và kiểm tra tài khoản sở hữu.
- UserAddresses và ProductViewHistory phải được lọc theo tài khoản.
- Quyền truy cập DesignFiles được xác định qua CartItems hoặc OrderItemRevisions, OrderItems và Orders. Service áp dụng kiểm tra chủ sở hữu và quyền nghiệp vụ theo mục 4.4.1.
- Quote và Payment được kiểm tra quyền thông qua đơn hàng liên quan.
- ProductReviews phải liên kết với OrderItem thuộc khách hàng đủ điều kiện.
- Không sử dụng mã định danh gửi từ trình duyệt làm căn cứ duy nhất để cấp quyền.

### 9.4. Bảo mật upload

- Kiểm tra phần mở rộng, MIME type và nội dung thực tế của file.
- Giới hạn dung lượng theo cấu hình được phê duyệt.
- Sử dụng tên lưu trữ do hệ thống tạo.
- Không cho phép path traversal.
- Không thực thi file do người dùng tải lên.
- File riêng tư không được lưu tại vùng truy cập công khai trực tiếp.
- Chỉ phục vụ file thông qua cơ chế kiểm tra quyền.
- Không ghi đè file đã được xác nhận.
- Kiểm tra ContentHash khi cần đối chiếu file sản xuất.
- Dọn dẹp file mồ côi sau commit và sau khi xác nhận file vật lý không còn tham chiếu theo mục 4.4.1.

### 9.5. Bảo mật giao dịch

- Kiểm tra dữ liệu đầu vào tại server.
- Sử dụng truy vấn tham số hóa thông qua EF Core.
- Áp dụng anti-forgery đối với các thao tác thay đổi dữ liệu từ biểu mẫu xác thực.
- Kiểm tra chữ ký hoặc cơ chế xác thực callback của phương thức thanh toán được chọn.
- Không ghi nhận thanh toán chỉ dựa trên redirect của trình duyệt.
- Không lưu số thẻ đầy đủ, CVV hoặc thông tin thanh toán nhạy cảm không cần thiết.
- Không công khai API key, token hoặc mật khẩu tích hợp trong repository.

### 9.6. Bảo toàn và lưu trữ dữ liệu

- Hạn chế xóa dữ liệu đơn hàng, báo giá và thanh toán.
- Không ghi đè lịch sử thiết kế đã được xác nhận.
- Sao lưu database SQLite cùng các file thiết kế cần thiết.
- Dữ liệu sao lưu phải được bảo vệ và giới hạn quyền truy cập.
- Dữ liệu cá nhân chỉ được lưu và sử dụng trong phạm vi nghiệp vụ cần thiết.
- Chính sách lưu trữ, ẩn danh hoặc xóa dữ liệu được xác định khi nhóm hoàn thiện yêu cầu bảo mật.

### 9.7. Đối chiếu yêu cầu phi chức năng

| Mã | Yêu cầu | Phương án hỗ trợ |
|---|---|---|
| NFR01 | Responsive | Thuộc phạm vi giao diện |
| NFR02 | Hiệu năng | Index, truy vấn phù hợp, không lưu file lớn trực tiếp trong database |
| NFR03 | Input Validation | Constraints và Service validation |
| NFR04 | Authentication | ASP.NET Core Identity |
| NFR05 | Authorization | Role và kiểm tra quyền sở hữu |
| NFR06 | Upload Security | Metadata, vùng lưu trữ riêng tư và kiểm tra file |
| NFR07 | Web Security | Kiểm soát CSRF, IDOR, XSS, SQL Injection |
| NFR08 | Data Integrity | PK, FK, CHECK, transaction và snapshot |
| NFR09 | Usability | Thuộc phạm vi giao diện và phản hồi nghiệp vụ |
| NFR10 | Maintainability | Quy ước đặt tên và tài liệu thiết kế |
| NFR11 | Secret Management | Tách secrets khỏi mã nguồn |
| NFR12 | Backup & Recovery | Sao lưu và phục hồi SQLite cùng file liên quan |

---

## 10. Chiến lược migration

### 10.1. Mục tiêu

EF Core Migrations được sử dụng để quản lý sự thay đổi của cấu trúc cơ sở dữ liệu trong quá trình phát triển.

Migration phải đồng bộ với:

- Models.
- DbContext.
- Cấu hình Identity.
- DATABASE_DESIGN.md.
- ERD.
- Các quy tắc nghiệp vụ đã thống nhất.

### 10.2. Kế hoạch triển khai

| Giai đoạn | Nội dung |
|---|---|
| Giai đoạn 1 | Cấu hình SQLite, Identity và DbContext |
| Giai đoạn 2 | Khởi tạo 19 bảng nghiệp vụ V2.2 và các quan hệ qua `InitialCreate` |
| Giai đoạn 3 | Bổ sung constraints, alternate keys và indexes |
| Giai đoạn 4 | Tạo và kiểm tra initial migration |
| Giai đoạn 5 | Khởi tạo dữ liệu mẫu |
| Giai đoạn 6 | Kiểm thử tính toàn vẹn và nghiệp vụ |
| Giai đoạn 7 | Điều chỉnh migration theo yêu cầu phát sinh |

Các ràng buộc chính cần được đưa vào initial migration khi mô hình đã thống nhất.

### 10.3. Lệnh tham khảo

Sau `InitialCreate`, migration GD5-17 `AddProductOptionPromotions` thêm bảng ưu đãi, chỉ mục và trigger. Có thể áp dụng lên bản sao SQLite V2.2 đã có dữ liệu. Khi hạ migration, bảng ưu đãi và dữ liệu trong bảng đó bị xóa.

Sau khi project ASP.NET Core MVC và DbContext được triển khai, có thể sử dụng .NET CLI:

    dotnet ef migrations add InitialCreate

    dotnet ef database update

    dotnet ef migrations list

Khi có thay đổi schema:

    dotnet ef migrations add UpdateDatabaseSchema

    dotnet ef database update

Tên migration thực tế cần phản ánh đúng nội dung thay đổi.

Không chạy các lệnh trên trong giai đoạn chỉ thiết kế tài liệu nếu project, DbContext và EF Core tools chưa được cấu hình.

### 10.4. Nguyên tắc quản lý migration

- Lưu migration trong repository chung.
- Không chỉnh sửa hoặc xóa migration đã áp dụng trên môi trường dùng chung một cách tùy tiện.
- Kiểm tra SQL được sinh ra trước khi cập nhật dữ liệu quan trọng.
- Kiểm tra schema sau migration.
- Đối chiếu cấu hình Identity tại runtime và design-time.
- Sao lưu database trước các thay đổi có nguy cơ mất dữ liệu.
- Không sử dụng EnsureCreated song song với chiến lược migration cho cùng database.
- Kiểm tra khả năng rebuild bảng của SQLite khi thêm hoặc thay đổi constraints.
- Không reset database có dữ liệu giao dịch quan trọng chỉ để xử lý lỗi migration.

### 10.5. Backup và Recovery

- Sao lưu trước khi áp dụng migration quan trọng.
- Sử dụng phương án sao lưu SQLite nhất quán, tránh sao chép file database đang được ghi một cách thiếu kiểm soát.
- Sao lưu cả dữ liệu file thiết kế cần thiết.
- Kiểm tra bản sao lưu có thể phục hồi trên môi trường riêng.
- Kiểm tra khóa ngoại và tính toàn vẹn sau phục hồi.
- Không commit database chứa dữ liệu cá nhân, giao dịch thật hoặc thông tin nhạy cảm lên repository công khai.

---

## 11. Chiến lược seed data

### 11.1. Mục tiêu

Seed data được sử dụng để:

- Khởi tạo các cấu hình nghiệp vụ cần thiết.
- Cung cấp dữ liệu demo nhất quán.
- Hỗ trợ phát triển giao diện và backend.
- Hỗ trợ kiểm thử BR03 và BR04.
- Hỗ trợ trình diễn hệ thống.

### 11.2. Seed dữ liệu Identity

| Role | Mục đích |
|---|---|
| Customer | Khách hàng đặt in |
| Staff | Nhân viên xử lý đơn |
| Admin | Quản trị viên |

- Tạo role thông qua RoleManager.
- Tạo tài khoản demo thông qua UserManager khi cần.
- Không hardcode mật khẩu thật vào mã nguồn hoặc tài liệu.
- Chỉ tạo tài khoản demo tại môi trường phù hợp.
- Không tự động tạo tài khoản quản trị với mật khẩu công khai trên môi trường phát hành.

### 11.3. Seed danh mục

Danh mục minh họa:

| STT | Name | Slug |
|---:|---|---|
| 1 | Slogan | slogan |
| 2 | Quạt cổ vũ | cheering-fans |
| 3 | Photocard và Postcard | photo-goods |
| 4 | Phụ kiện | accessories |
| 5 | Acrylic Goods | acrylic-goods |

Danh mục chính thức cần được đối chiếu với phạm vi sản phẩm của nhóm.

### 11.4. Seed sản phẩm

| STT | Tên sản phẩm minh họa | Danh mục |
|---:|---|---|
| 1 | Fabric Slogan | Slogan |
| 2 | Towel Slogan | Slogan |
| 3 | Uchiwa Fan | Quạt cổ vũ |
| 4 | Custom Badge | Phụ kiện |
| 5 | Photocard | Photocard và Postcard |
| 6 | Postcard | Photocard và Postcard |
| 7 | Acrylic Standee | Acrylic Goods |
| 8 | Acrylic Keychain | Acrylic Goods |

Ưu tiên các sản phẩm Slogan, Towel và Uchiwa trong giai đoạn đầu. Các sản phẩm còn lại sử dụng theo phạm vi được nhóm xác nhận.

Có thể tận dụng hình ảnh, mô tả và dữ liệu từ repository front-end cũ nếu phù hợp.

### 11.5. Seed ProductOptions

| Sản phẩm | Kích thước | Chất liệu | Số mặt in | Giá tham khảo |
|---|---|---|---:|---:|
| Fabric Slogan | 20 × 60 cm | Microfiber | 1 | 120000 |
| Fabric Slogan | 20 × 60 cm | Microfiber | 2 | 150000 |
| Fabric Slogan | 30 × 70 cm | Microfiber | 2 | 180000 |
| Towel Slogan | 20 × 100 cm | Cotton | 1 | 150000 |
| Uchiwa Fan | 30 cm | PVC | 1 | 85000 |
| Uchiwa Fan | 30 cm | PVC | 2 | 110000 |

Đây là dữ liệu giả định phục vụ demo và kiểm thử, không phải bảng giá hoặc quy cách đã được xưởng xác nhận.

### 11.6. Seed ShippingFees

| RegionCode | RegionName | FeeAmount |
|---|---|---:|
| LOCAL_DEMO | Khu vực nội thành mẫu | 20000 |
| OTHER_DEMO | Khu vực ngoài nội thành mẫu | 35000 |

Các khu vực và mức phí trên chỉ dùng làm dữ liệu minh họa.

Mức phí chính thức cần lấy từ cấu hình nghiệp vụ của nhóm.

### 11.7. Seed Vouchers

| Code | Loại giảm | Giá trị | Đơn tối thiểu | Giới hạn |
|---|---|---:|---:|---:|
| DEMO10 | Percentage | 10 | 200000 | 20 |
| DEMO20K | FixedAmount | 20000 | 300000 | 10 |

- Dữ liệu voucher chỉ sử dụng cho môi trường demo.
- Thiết lập thời điểm bắt đầu và kết thúc phù hợp với thời gian kiểm thử.
- Có thể tạo thêm voucher hết hạn hoặc hết lượt để kiểm tra xử lý ngoại lệ.

### 11.8. Seed dữ liệu kiểm thử nghiệp vụ

| Mã dữ liệu | Tình huống | Kết quả mong đợi |
|---|---|---|
| SEED-01 | Đơn có file đang Pending | Chưa đủ điều kiện sản xuất |
| SEED-02 | Đơn có file bị Rejected | Yêu cầu chỉnh sửa |
| SEED-03 | Revision hiện hành Approved | Có thể lập báo giá |
| SEED-04 | Báo giá Sent chưa xác nhận | Chưa được thanh toán |
| SEED-05 | Báo giá Accepted chưa thanh toán | Chưa được gom đơn |
| SEED-06 | File duyệt, báo giá xác nhận, thanh toán hợp lệ | Đủ điều kiện gom khi đợt hợp lệ |
| SEED-07 | Revision cũ duyệt, revision mới Pending | Không được gom |
| SEED-08 | Báo giá cũ đã thanh toán nhưng có yêu cầu thay đổi chưa giải quyết | Tạm chặn sản xuất |
| SEED-09 | Đợt đã Closed | Không tiếp nhận thêm đơn |
| SEED-10 | Callback thanh toán gửi lại | Không ghi nhận trùng |
| SEED-11 | Giao dịch thực nhận vượt nghĩa vụ thanh toán | Chuyển đối soát |
| SEED-12 | Voucher hết hạn hoặc hết lượt | Không áp dụng |

### 11.9. Nguyên tắc khởi tạo dữ liệu

- Khởi tạo dữ liệu theo đúng thứ tự quan hệ khóa ngoại.
- Sử dụng mã nghiệp vụ ổn định để tránh seed trùng.
- Tách dữ liệu cấu hình cần thiết khỏi dữ liệu kiểm thử.
- Không seed lại dữ liệu demo theo cách ghi đè giao dịch đang tồn tại.
- Có thể sử dụng cơ chế seeding của EF Core hoặc initializer phù hợp với Identity.
- Không sử dụng dữ liệu cá nhân thật trong fixture kiểm thử.
- Kiểm tra môi trường trước khi tạo dữ liệu demo.

---

## 12. Sơ đồ ERD, kiểm tra thiết kế và giới hạn

### 12.1. Sơ đồ ERD

**Trạng thái sau tích hợp 11/12/2026:** DBML đã bổ sung ba bảng Chat của main. PNG hiện lưu là ảnh trước tích hợp và cần xuất lại. Trước tích hợp, hình đã được người dùng xuất từ [nguồn ERD DBML lúc đó](DATABASE_ERD.dbml). Đã kiểm trực quan bảng Orders có đủ ba cột GD5-07 (`ShippingRegionCodeSnapshot`, `ShippingFeeAmountSnapshot`, `RequestedVoucherCode`); DBML cũng có bảng ưu đãi GD5-17. Các CHECK, partial index và quy tắc nghiệp vụ vẫn cần xem phần mô tả bằng văn bản và migration.

> Ảnh docs/images/erd.png được xuất trước tích hợp Chat; chưa đồng bộ với DBML cuối. Không dùng ảnh này làm minh chứng schema tích hợp cho đến khi xuất lại từ DATABASE_ERD.dbml.

*Ảnh ERD trước tích hợp được giữ trong repository để tham khảo lịch sử; chưa thể hiện ba bảng Chat.*

ERD cần thể hiện:

- Toàn bộ các bảng thuộc phạm vi thiết kế.
- Khóa chính.
- Khóa ngoại.
- Thuộc tính quan trọng.
- Composite primary keys.
- Alternate keys phục vụ khóa ngoại tổng hợp.
- Quan hệ một-nhiều và một-một tùy chọn.
- Các bảng trung gian.
- Tính nhất quán với DATABASE_DESIGN.md.

Các partial index, CHECK hoặc quy tắc nghiệp vụ không thể biểu diễn đầy đủ bằng ký hiệu ERD cần được ghi chú hoặc tham chiếu đến các mục tương ứng trong tài liệu.

Trạng thái: Sơ đồ ERD được thực hiện tại nhiệm vụ GD2-04 sau khi mô hình dữ liệu được thống nhất.

### 12.2. Phân nhóm ERD

Sơ đồ được tổ chức theo các nhóm:

- Danh mục và sản phẩm.
- Khách hàng.
- Giỏ hàng và đơn hàng.
- Thiết kế và báo giá.
- Thanh toán và khuyến mãi.
- Pre-order và tiến độ.
- ASP.NET Core Identity.

Orders, OrderItems, OrderItemRevisions, Quotes và QuoteItems là các thực thể trung tâm của mô hình nghiệp vụ.

### 12.3. Các tình huống kiểm tra thiết kế

| Mã | Tình huống | Kết quả mong đợi |
|---|---|---|
| TC01 | Tạo sản phẩm thuộc danh mục không tồn tại | Bị từ chối bởi FK |
| TC02 | Tạo hai quy cách giống nhau | Bị từ chối bởi UQ |
| TC03 | Đặt số lượng bằng 0 | Bị từ chối |
| TC04 | Hai dòng giỏ cùng quy cách nhưng khác thiết kế | Được lưu độc lập |
| TC05 | Gửi checkout nhiều lần cùng token | Không tạo trùng đơn |
| TC06 | Checkout đồng thời với sửa giỏ hàng | Phát hiện xung đột |
| TC07 | Đơn in một mặt có file Front | Được tiếp nhận khi hợp lệ |
| TC08 | Đơn in hai mặt thiếu file Back | Bị từ chối hoặc yêu cầu bổ sung |
| TC09 | File có hai khóa ngoại sở hữu cùng có giá trị | Bị từ chối |
| TC10 | File bị từ chối nhưng không có lý do | Bị từ chối |
| TC11 | Revision mới được tạo | Không ghi đè revision cũ |
| TC12 | Revision cũ Approved, revision mới Pending | Không đủ điều kiện gom |
| TC13 | Thay đổi quy cách nhưng giữ nguyên file | Tạo revision mới và kiểm duyệt lại |
| TC14 | QuoteItem tham chiếu OrderItem thuộc đơn khác | Bị từ chối bởi composite FK |
| TC15 | QuoteItem tham chiếu revision thuộc OrderItem khác | Bị từ chối bởi composite FK |
| TC16 | Báo giá thiếu một sản phẩm | Không được gửi hoặc xác nhận |
| TC17 | Tạo hai báo giá đang hoạt động | Bị từ chối bởi partial unique index |
| TC18 | Xác nhận báo giá đã bị thay thế | Bị từ chối |
| TC19 | Tổng tiền báo giá không đúng công thức | Bị từ chối |
| TC20 | Payment sai số tiền | Không xác nhận đơn Paid |
| TC21 | Callback thanh toán trùng | Chỉ xử lý kết quả một lần |
| TC22 | Hai giao dịch thực sự thu tiền cùng báo giá | Lưu giao dịch bất thường và đối soát |
| TC23 | Thanh toán đến sau khi đơn bị hủy | Lưu tiền thực nhận, không tự khôi phục đơn |
| TC24 | Voucher đã hết hạn | Không áp dụng |
| TC25 | Nhiều khách sử dụng lượt voucher cuối | Không cấp vượt giới hạn khi xử lý giao dịch thông thường |
| TC26 | Đơn chưa thanh toán được đưa vào đợt | Bị từ chối |
| TC27 | Đơn thiếu file đã duyệt được gom | Bị từ chối |
| TC28 | Gom trùng đơn | Bị từ chối bởi partial unique index |
| TC29 | Thêm đơn vào đợt đã đóng | Bị từ chối |
| TC30 | Thêm đơn đồng thời với đóng đợt | Phát hiện xung đột hoặc được tuần tự hóa |
| TC31 | Đơn đã gom bị thay đổi thiết kế trước khi đóng | Chặn sản xuất và xử lý lại thành viên |
| TC32 | Sửa revision sau khi đợt đã khóa | Bị từ chối |
| TC33 | Xuất danh sách sản xuất | Sử dụng đúng Quote và revision đã khóa |
| TC34 | Admin cập nhật giá tham khảo | Báo giá lịch sử không thay đổi |
| TC35 | Khách thay đổi địa chỉ cá nhân | Địa chỉ đơn cũ không thay đổi |
| TC36 | Xóa sản phẩm đã phát sinh giao dịch | Bị Restrict hoặc chuyển ngừng hoạt động |
| TC37 | Khách xem đơn thuộc tài khoản khác | Bị từ chối quyền truy cập |
| TC38 | Khách xem file thiết kế của người khác | Bị từ chối |
| TC39 | Khách chưa đủ điều kiện tạo đánh giá | Bị từ chối |
| TC40 | Ghi trạng thái mới nhưng không ghi lịch sử thành công | Rollback transaction |
| TC41 | Xóa file tạm nhưng file vật lý còn được revision sử dụng | Không xóa file vật lý |
| TC42 | Khôi phục bản sao lưu | Database và file liên quan được kiểm tra nhất quán |

Các tình huống trên là tiêu chí kiểm thử đề xuất. Khi triển khai, kiểm tra thêm việc Guest upload hoặc thao tác giỏ, yêu cầu hủy trong lúc còn giao dịch `Pending`, và cleanup đồng thời với tạo tham chiếu mới. Chưa có kết quả kiểm thử thực tế trong GD2-06.

### 12.4. Giả định thiết kế

| STT | Nội dung | Giả định hiện tại |
|---:|---|---|
| 1 | Địa chỉ khách hàng | Hỗ trợ nhiều địa chỉ |
| 2 | Địa chỉ đơn hàng | Snapshot được cố định sau checkout trong phương án cơ sở |
| 3 | Số mặt in | Một hoặc hai mặt |
| 4 | File thiết kế | Một file cho mỗi mặt trong mỗi revision chính thức |
| 5 | Quản lý phiên bản | Thay đổi ảnh hưởng sản xuất tạo revision mới |
| 6 | Đánh giá | Thực hiện sau khi đơn hoàn tất |
| 7 | Giới hạn đánh giá | Một đánh giá trên mỗi OrderItem |
| 8 | Voucher | Tối đa một voucher trên mỗi báo giá |
| 9 | Phạm vi giảm giá | Tiền hàng, chưa giảm phí vận chuyển |
| 10 | Thanh toán | Thanh toán toàn bộ bằng VNĐ |
| 11 | Tổng tiền bằng 0 | Chưa hỗ trợ hoàn tất giao dịch tự động |
| 12 | Sau thanh toán | Không cho khách tự sửa yêu cầu trực tiếp |
| 13 | Gom đơn | Một đơn thuộc tối đa một đợt đang hoạt động |
| 14 | Chia đợt | Chưa hỗ trợ tách một đơn sang nhiều đợt |
| 15 | Sau khi đóng đợt | Không sửa trực tiếp dữ liệu đã khóa |
| 16 | Giá theo số lượng | Nhân viên xử lý khi lập báo giá |
| 17 | Lưu trữ thiết kế | File riêng tư, SQLite lưu metadata |
| 18 | Giỏ hàng | Quản lý trực tiếp theo tài khoản |
| 19 | Khuyến mãi | Quản lý thông qua voucher |
| 20 | Identity | Mô hình bảy bảng truyền thống, hỗ trợ role |
| 21 | Danh sách sản phẩm trong đơn | Cố định tại checkout |
| 22 | Dữ liệu demo | Không xem là bảng giá chính thức |

Các giả định này là quyết định thiết kế đề xuất, không thay thế các quy tắc nghiệp vụ đã được nhóm phê duyệt.

### 12.5. Các nội dung cần xác nhận trước khi triển khai

- Bảng giá và quy cách in thực tế.
- Phạm vi sản phẩm chính thức.
- Định dạng và dung lượng file được phép upload.
- Thời hạn báo giá.
- Điều kiện hủy đơn chi tiết.
- Chính sách hoàn tiền hoặc thu thêm sau thanh toán.
- Phương thức thanh toán hoặc sandbox được sử dụng.
- Quy trình xử lý giao dịch đến muộn và giao dịch thu tiền trùng.
- Chính sách voucher khi giao dịch kéo dài hoặc hết hạn.
- Chi tiết vận hành đóng đợt và số lượng tối thiểu nếu có. Điều kiện chuyển sản xuất sau khi đóng đợt đã nêu tại mục 7.9.
- Khả năng chia một đơn hàng sang nhiều đợt sản xuất.
- Quy tắc chỉnh sửa địa chỉ và sản phẩm sau khi gửi yêu cầu.
- Chính sách đánh giá sản phẩm.
- Cấu hình lưu trữ file và thời gian lưu dữ liệu.
- Cấu hình Identity SchemaVersion.
- Cấu hình MVC Areas và phạm vi cấp quyền chi tiết của Staff/Admin cho các thao tác nghiệp vụ.

### 12.6. Đối chiếu ARCHITECTURE.md

Các nội dung sau đã được đối chiếu ở cấp tài liệu với [ARCHITECTURE.md](ARCHITECTURE.md) trong GD2-06. Các cấu hình triển khai còn chờ xác nhận hoặc kiểm thử được nêu tại mục 6.12 và 12.5.

| Nội dung | Yêu cầu đối chiếu |
|---|---|
| Framework và runtime | ASP.NET Core MVC, .NET 10 LTS |
| Database | SQLite |
| ORM | Entity Framework Core |
| Identity | Kiểu khóa, role và cấu hình schema |
| DbContext | Cách quản lý các thực thể và relationships |
| Models | Tên bảng, thuộc tính và kiểu dữ liệu |
| Services | Vị trí xử lý Business Rules |
| File Storage | Vị trí và quyền truy cập file thiết kế |
| Transaction | Cơ chế xử lý nghiệp vụ nhiều bảng |
| Concurrency | Token và cơ chế xử lý xung đột |
| Areas | Khu vực Staff và Admin, quyền nghiệp vụ F22–F28 và quyền thống kê F35. Ánh xạ Area và cấu hình quyền chi tiết chờ xác nhận |
| Migration | Quy trình quản lý schema chung |
| Seed Data | Cấu hình và dữ liệu demo thống nhất |

Schema thực tế cần được đối chiếu với Models, DbContext và migration khi triển khai.

### 12.7. Kiểm tra tiêu chí GD2-03

| Tiêu chí | Trạng thái tài liệu |
|---|---|
| Danh sách 12 bảng bắt buộc | Đã mô tả |
| Cơ sở bổ sung các bảng nghiệp vụ | Đã mô tả |
| Mục đích từng bảng | Đã mô tả |
| Thuộc tính và kiểu dữ liệu | Đã mô tả |
| Primary Keys | Đã xác định |
| Foreign Keys | Đã xác định |
| Nullable | Đã xác định |
| Quan hệ giữa các bảng | Đã xác định |
| Unique và Check Constraints | Đã xác định |
| Index và Delete Behavior | Đã xác định |
| Quản lý phiên bản thiết kế | Đã thiết kế |
| Quản lý báo giá và thanh toán | Đã thiết kế |
| BR03 – Điều kiện gom đơn | Đã thiết kế |
| BR04 – Không sử dụng file cũ | Đã thiết kế |
| Phân quyền và bảo mật | Đã đề xuất |
| Chiến lược migration | Đã đề xuất |
| Chiến lược seed data | Đã đề xuất |
| Tình huống kiểm thử | Đã xây dựng tiêu chí |
| Đối chiếu ARCHITECTURE.md | Đã đối chiếu ở cấp tài liệu trong GD2-06 |
| Kiểm thử schema thực tế | Chưa triển khai |
| Phê duyệt thiết kế | Chờ nhóm xác nhận |

### 12.8. Lịch sử hiệu chỉnh thiết kế

| Phiên bản | Nội dung |
|---|---|
| V1.0 | Đề xuất mô hình gồm 18 bảng nghiệp vụ và 7 bảng Identity |
| V2.0 | Bổ sung OrderItemRevisions, PreOrderBatchItems; loại VoucherRedemptions |
| V2.1 | Giữ kiểm duyệt tại DesignFiles, quản lý revision tổng thể, bổ sung khóa tổng hợp |
| V2.2 | Hoàn thiện thuộc tính, constraints, trạng thái, đối soát thanh toán, concurrency, migration và seed data |
| V2.2 + GD5-17 | Thêm ProductOptionPromotions và quy tắc tính giá catalog theo thời gian |

### 12.9. Kết luận

Mô hình cơ sở dữ liệu Ichigo Printing hiện có 20 bảng nghiệp vụ và 7 bảng Identity theo cấu hình MVC.

Thiết kế hỗ trợ các nhóm chức năng chính từ quản lý sản phẩm, đặt in cá nhân hóa, kiểm duyệt thiết kế, lập báo giá, thanh toán đến gom đơn pre-order và theo dõi tiến độ.

Việc bổ sung OrderItemRevisions, QuoteItems và PreOrderBatchItems giúp bảo toàn lịch sử giao dịch, xác định chính xác phiên bản yêu cầu đặt in được xác nhận và hỗ trợ thực thi BR03, BR04.

Các khóa ngoại tổng hợp, unique constraints, transaction và cơ chế quản lý trạng thái được sử dụng kết hợp nhằm hạn chế sai lệch dữ liệu và bảo đảm tính toàn vẹn của quy trình nghiệp vụ.

Mô hình được xây dựng phù hợp với định hướng ASP.NET Core MVC, Entity Framework Core và SQLite, đồng thời cân bằng giữa yêu cầu nghiệp vụ, khả năng bảo trì và phạm vi triển khai của đồ án.

Thiết kế V2.2 đã được đối chiếu ở cấp tài liệu với [ARCHITECTURE.md](ARCHITECTURE.md) theo quyết định GD2-06. Nhóm cần nghiệm thu tài liệu và kiểm chứng schema thông qua migration cùng các tình huống kiểm thử thực tế khi triển khai.


## Cập nhật tích hợp GD5-06/07 ngày 11/12/2026

Mô hình tích hợp giữ toàn bộ schema main, gồm ChatConversations, ChatMessages và ChatMessageImages, đồng thời áp dụng migration AddCheckoutSnapshots từ nhánh GD5-06/07. Tổng cộng 23 bảng nghiệp vụ và 7 bảng Identity; bảng migrations của EF là bảng hạ tầng riêng. Orders bổ sung ShippingRegionCodeSnapshot, ShippingFeeAmountSnapshot và RequestedVoucherCode nullable cho đơn lịch sử. DBML phản ánh cả ba bảng Chat; migration và model snapshot là nguồn thực thi. ERD PNG hiện có chưa phản ánh Chat và cần thành viên xuất lại từ DBML cuối.

Ứng dụng hiện dùng SQLite qua appsettings hoặc biến môi trường ConnectionStrings__IchigoPrinting. File thiết kế khách hàng lưu ngoài wwwroot tại DesignStorage:Root, mặc định App_Data/CustomerDesignFiles dưới content root. DesignFiles chỉ giữ metadata, StorageKey và SHA-256. Cart upload kiểm tra chủ sở hữu, chữ ký file và dung lượng; OrderService kiểm tra file tồn tại và hash trước khi checkout, rồi giữ cùng StorageKey trong revision V01. Tải file qua controller có xác thực và kiểm tra chủ sở hữu. Sau xóa CartItem, file vật lý chỉ xóa khi không còn DesignFile tham chiếu. Việc sao lưu cần gồm cả SQLite DB, file thiết kế vật lý và Data Protection keys.

Checkout canonical ở Customer/Checkout; route /Checkout cũ chỉ chuyển hướng GET. Phí vận chuyển phải có AddressRules được nhóm duyệt và ShippingFees active. Khi thiếu cấu hình, ứng dụng dừng checkout thay vì tự nhận phí 0 hoặc tin vùng do client chọn. Preview riêng dùng rule LOCAL_DEMO/20.000đ, không phải chính sách production. Migration đã thử trên DB mới, DB xuất phát từ main và DB xuất phát từ feature; chưa áp dụng DB dùng chung. SQLite rebuild khi thêm CHECK cần sao lưu và kiểm tra rollback trên bản sao trước triển khai.
