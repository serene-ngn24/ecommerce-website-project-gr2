# Project Plan - Ichigo Printing

## 1. Thành viên và vai trò

Dự án Ichigo Printing được thực hiện bởi nhóm 7 thành viên. Mỗi thành viên đảm nhận một hoặc nhiều vai trò trong quá trình phân tích, thiết kế, phát triển và kiểm thử hệ thống.

| STT | Thành viên | Vai trò | Trách nhiệm chính |
|---|---|---|---|
| 1 | Nguyễn Thị Diệu Thảo | Trưởng nhóm, UI/UX, Front-end, Back-end | Điều phối công việc, theo dõi tiến độ, tham gia thiết kế giao diện và phát triển hệ thống |
| 2 | Phạm Duy Anh | BA, Front-end | Phân tích yêu cầu nghiệp vụ, xây dựng tài liệu yêu cầu và phát triển giao diện người dùng |
| 3 | Trần Gia Khang | QA/Integration, UI/UX | Thiết kế giao diện, kiểm thử chức năng và hỗ trợ tích hợp các thành phần |
| 4 | Trần Đức Nhật | QA/Integration, Front-end | Phát triển giao diện, kiểm thử và hỗ trợ tích hợp hệ thống |
| 5 | Trịnh Minh Phát | BA, QA/Integration | Phân tích yêu cầu, xây dựng kịch bản kiểm thử và kiểm tra tính nhất quán của chức năng |
| 6 | Nguyễn Vĩnh Trí | BA, Back-end/Database | Phân tích nghiệp vụ, thiết kế cơ sở dữ liệu và phát triển logic xử lý phía server |
| 7 | Nguyễn Văn Trường | UI/UX, Back-end/Database | Thiết kế giao diện, xây dựng cơ sở dữ liệu và phát triển các chức năng back-end |

### Quy ước vai trò

- **Trưởng nhóm (Project Leader):** Quản lý tiến độ, điều phối nhân sự và tổng hợp kết quả.
- **BA (Business Analyst):** Phân tích yêu cầu, xác định quy trình nghiệp vụ và tài liệu hóa chức năng.
- **UI/UX:** Thiết kế giao diện và tối ưu trải nghiệm người dùng.
- **Front-end:** Xây dựng giao diện và xử lý tương tác phía người dùng.
- **Back-end/Database:** Phát triển logic nghiệp vụ, API và quản lý cơ sở dữ liệu.
- **QA/Integration:** Kiểm thử chức năng, phát hiện lỗi và tích hợp các thành phần hệ thống.

> Phân công trên thể hiện vai trò chính của từng thành viên. Công việc cụ thể được điều chỉnh theo từng giai đoạn và tiến độ thực tế của dự án.

## 2. Các giai đoạn
- Giai đoạn 1: Khảo sát và xác định yêu cầu.
- Giai đoạn 2: Thiết kế giao diện.
- Giai đoạn 3: Xây dựng các chức năng frontend.
- Giai đoạn 4: Phát triển backend và cơ sở dữ liệu.
- Giai đoạn 5: Tích hợp và kiểm thử.
- Giai đoạn 6: Triển khai và hoàn thiện.

## 3. CÔNG VIỆC

Bảng dưới đây tổng hợp các công việc chính của dự án Ichigo Printing theo từng giai đoạn, kèm trạng thái triển khai, người phụ trách và minh chứng cần có. Trạng thái được cập nhật theo bảng phân công dự án và cần tiếp tục điều chỉnh khi công việc được nghiệm thu.

| Công việc | Trạng thái | Người phụ trách | Minh chứng |
|---|---|---|---|
| Phân tích yêu cầu, phạm vi và quy tắc nghiệp vụ (GĐ1) | Hoàn thành | Diệu Thảo và cả nhóm | `REQUIREMENTS.md`, `user-roles.md`, `business-workflow.md` |
| Thiết kế kiến trúc và cơ sở dữ liệu (GĐ2) | Đang hoàn thiện | Diệu Thảo, Vĩnh Trí và các thành viên liên quan | `ARCHITECTURE.md`, `DATABASE_DESIGN.md`, ERD |
| Thiết kế vòng đời trạng thái đơn hàng (GD2-05) | Hoàn thành | Minh Phát | Sơ đồ trạng thái và bảng quy tắc trong `DATABASE_DESIGN.md` |
| Thiết kế giao diện và luồng người dùng (GĐ3) | Đang thực hiện | Diệu Thảo, Duy Anh, Vĩnh Trí | `ui-design.md`, sơ đồ user flow, mockup Figma |
| Thiết lập dự án ASP.NET Core MVC (GD4-01) | Hoàn thành, chờ review/merge | Văn Trường | Source trong `src/IchigoPrinting/`, kết quả build và chạy local |
| Kết nối SQLite, tạo Models, migration và dữ liệu mẫu (GD4-02) | Hoàn thành | Văn Trường | `AppDbContext`, migration, `SeedData` và cơ sở dữ liệu demo |
| Cập nhật quy tắc làm việc cho dự án MVC (GD4-03) | Hoàn thành | Vĩnh Trí | `docs/AGENTS.md` |
| Hoàn thiện tài liệu kế hoạch và nhật ký thay đổi (GD4-04) | Đang thực hiện | Minh Phát | `docs/PROJECT_PLAN.md`, `docs/CHANGELOG.md` |
| Quy ước Git và kiểm tra môi trường của các thành viên (GD4-05) | Chưa làm | Diệu Thảo | Pull Request, nhánh Git và ảnh chạy ứng dụng của 7 thành viên |
| Phát triển trang chủ, danh sách và tìm kiếm sản phẩm (GD5-01, GD5-02) | Hoàn thành | Văn Trường | Trang chủ, trang sản phẩm và ảnh kiểm thử |
| Phát triển chi tiết sản phẩm (GD5-03) | Đang làm | Duy Anh | `ProductsController.Details`, `Views/Products/Details` |
| Upload file thiết kế và xem trước 2D (GD5-04) | Chưa làm | Gia Khang | Chức năng upload và ảnh kiểm thử file hợp lệ/không hợp lệ |
| Đăng ký, đăng nhập và phân quyền (GD5-05) | Đang làm | Gia Khang | `AccountController`, khu vực quản trị tài khoản và ảnh kiểm thử |
| Giỏ hàng lưu trong cơ sở dữ liệu (GD5-06) | Hoàn thành | Vĩnh Trí | `CartController`, `Views/Cart`, dữ liệu `CartItems` |
| Checkout tạo yêu cầu đặt in (GD5-07) | Hoàn thành | Vĩnh Trí | `CheckoutController`, `OrderService` và dữ liệu đơn hàng |
| Nhân viên xử lý đơn (GD5-08) | Hoàn thành trên `feature/quotation-management` — F22/F23/F24/F28 đã build, kiểm thử và có ảnh minh chứng; chưa review/merge | Đức Nhật | Báo cáo `GD5-08-IMPLEMENTATION-REPORT.md`; ảnh `docs/evidence/minh-chung-gd5-08-f22/`, `f23/`, `f24/`, `f28/`; CheckoutChecks 178/178 ở lần chạy chụp ảnh cuối |
| Khách xác nhận báo giá, thanh toán và theo dõi đơn (GD5-09) | Đang làm | Minh Phát | `OrdersController`, `Views/Orders` và ảnh kiểm thử |
| Quản trị sản phẩm và danh mục (GD5-10) | Đang làm | Văn Trường | Các màn hình quản trị sản phẩm và danh mục |
| Dashboard thống kê (GD5-11) | Chưa làm | Diệu Thảo | Dashboard và ảnh đối chiếu dữ liệu CSDL |
| Gom đơn pre-order và xuất CSV (GD5-12) | Chưa làm | Chưa phân công | Chức năng gom đơn, dữ liệu kiểm thử và file CSV |
| Tích hợp và review code (GD5-13) | Chưa làm | Diệu Thảo và cả nhóm | Lịch sử Pull Request, kết quả build và `CHANGELOG.md` |
| Giải thích mã và nhật ký AI (GD5-14) | Chưa làm | Cả nhóm | Các file giải thích mô-đun và `AI_USAGE_LOG.md` |
| Kiểm thử và tổng hợp kết quả (GĐ6) | Chưa làm | Minh Phát, Gia Khang và cả nhóm | `TEST_PLAN.md`, `TEST_RESULTS.md`, ảnh kiểm thử |
| Rà soát độc lập và sửa lỗi (GĐ7) | Chưa làm | Duy Anh, Diệu Thảo và cả nhóm | `REVIEW.md`, danh sách lỗi và `CHANGELOG.md` |
| Hoàn thiện báo cáo Word (GĐ8) | Chưa làm | Các thành viên theo phân công | Báo cáo Word và phụ lục |
| Chuẩn bị demo và nộp bài (GĐ9) | Chưa làm | Cả nhóm | Slide, `DEMO_SCRIPT.md`, URL demo và minh chứng |

**Nguyên tắc cập nhật:** Trạng thái công việc chỉ được chuyển sang Hoàn thành khi đã có sản phẩm bàn giao và minh chứng phù hợp. Các công việc đã có source code nhưng chưa review hoặc merge cần được ghi chú riêng, không đồng nhất với trạng thái đã tích hợp vào nhánh chung.
## 4. Rủi ro
## 4. QUẢN LÝ RỦI RO

Trong quá trình phát triển Ichigo Printing, nhóm xác định các rủi ro có thể ảnh hưởng đến tiến độ, chất lượng phần mềm, dữ liệu và khả năng tích hợp giữa các mô-đun. Nhóm theo dõi các rủi ro theo mức độ ảnh hưởng và đề xuất biện pháp kiểm soát tương ứng.

| Mã | Rủi ro | Khả năng xảy ra | Mức độ ảnh hưởng | Biện pháp phòng ngừa và xử lý |
|---|---|---|---|---|
| R01 | Các thành viên phát triển trên những phiên bản source code khác nhau, gây xung đột khi tích hợp. | Cao | Cao | Thống nhất nhánh `main`, `dev`, `feature/<mã công việc>`; mỗi thành viên tạo Pull Request vào `dev` để review trước khi merge. |
| R02 | Tiến độ các mô-đun không đồng đều, một số chức năng phụ thuộc vào mô-đun khác chưa hoàn thành. | Cao | Cao | Theo dõi tiến độ trong `PROJECT_PLAN.md`; xác định các công việc phụ thuộc; ưu tiên hoàn thiện chức năng bắt buộc trước các phần mở rộng. |
| R03 | Cấu trúc cơ sở dữ liệu hoặc mô hình dữ liệu giữa các thành viên không thống nhất. | Trung bình | Cao | Sử dụng `DATABASE_DESIGN.md` làm tài liệu thống nhất; kiểm tra migration và quan hệ dữ liệu trước khi tích hợp. |
| R04 | Phát sinh lỗi khi chạy migration hoặc cập nhật cơ sở dữ liệu SQLite trên máy thành viên. | Trung bình | Cao | Mỗi thành viên tự tạo và cập nhật CSDL từ migration; kiểm tra dữ liệu mẫu; không chia sẻ chung file SQLite qua Google Drive. |
| R05 | Chức năng thanh toán sandbox trả kết quả không đúng hoặc không đồng bộ với trạng thái đơn hàng. | Trung bình | Cao | Kiểm tra kết quả giao dịch ở phía server; đối chiếu số tiền, trạng thái thanh toán và dữ liệu đơn hàng; kiểm thử các trường hợp thành công, thất bại và hủy. |
| R06 | File thiết kế của khách hàng không hợp lệ hoặc bị sử dụng nhầm phiên bản cũ. | Trung bình | Cao | Kiểm tra định dạng và dung lượng file phía server; quản lý phiên bản file; đối chiếu phiên bản được duyệt trước khi xử lý đơn. |
| R07 | Lỗi phân quyền khiến khách hàng truy cập được dữ liệu hoặc chức năng của nhân viên và quản trị viên. | Trung bình | Cao | Sử dụng ASP.NET Core Identity và kiểm tra quyền truy cập phía server; kiểm thử truy cập trái phép giữa các vai trò. |
| R08 | Thiếu thời gian kiểm thử và sửa lỗi trước thời hạn nộp bài. | Cao | Cao | Theo dõi các mốc GĐ6–GĐ9; ưu tiên kiểm thử luồng nghiệp vụ chính; ghi nhận lỗi và phân công người xử lý cụ thể. |
| R09 | Tài liệu, mã nguồn và báo cáo không đồng nhất về trạng thái chức năng đã triển khai. | Trung bình | Trung bình | Cập nhật `PROJECT_PLAN.md`, `CHANGELOG.md`, `TEST_RESULTS.md` theo kết quả thực tế; không mô tả chức năng chưa kiểm thử như đã hoàn thành. |
| R10 | Mất dữ liệu hoặc lộ thông tin cấu hình trong quá trình phát triển và triển khai. | Trung bình | Cao | Sao lưu dữ liệu cần thiết; không đưa thông tin bí mật vào repository; kiểm tra quyền truy cập và cấu hình trước khi triển khai. |

### 4.1. Theo dõi và xử lý rủi ro

- Người phụ trách từng công việc có trách nhiệm thông báo khi phát sinh rủi ro ảnh hưởng đến tiến độ hoặc chất lượng mô-đun.
- Nhóm cập nhật biện pháp xử lý và trạng thái rủi ro trong quá trình họp, tích hợp và kiểm thử.
- Những rủi ro ảnh hưởng đến dữ liệu, bảo mật, thanh toán hoặc luồng nghiệp vụ chính cần được ưu tiên xử lý trước khi nghiệm thu.
- Khi biện pháp xử lý làm thay đổi phạm vi hoặc thiết kế đã thống nhất, nhóm phải ghi nhận thay đổi trong tài liệu liên quan và nhật ký thay đổi.

## Cập nhật trạng thái theo bằng chứng (15/12/2026)

Bảng công việc phía trên là kế hoạch lịch sử, không tự động tương đương trạng thái nghiệm thu hiện nay. Baseline `cbd0185eaa0bdcae56aa43f3ed2338464b5c758e` cùng thay đổi local 01C/01D:

| Hạng mục | Trạng thái xác nhận | Căn cứ và giới hạn |
|---|---|---|
| MVC, EF Core, SQLite, Identity, catalog | INTEGRATED | Source trên main; build Release đã pass. Chưa suy ra ACCEPTED. |
| Cart, Checkout, Quote và regression lỗi validation | TESTED | CheckoutChecks 183/183, preview 186/186, CartChecks 56/56 ở Prompt 01D; 01C/01D chưa commit. |
| Database Design/ERD 32 bảng | TESTED | Migration trên SQLite mới và đối chiếu model/DBML; ảnh ERD do người dùng xuất. |
| GHN Shipping | IMPLEMENTED | Source có adapter/API/fallback; ca sandbox trong TEST_RESULTS là bằng chứng riêng. Không suy ra production. |
| VNPay/MoMo và đối soát | IMPLEMENTED | Có source và kiểm thử cục bộ; giao dịch sandbox/production đầy đủ NOT VERIFIED trong workspace này. |
| Pre-order, thông báo, email | IMPLEMENTED | Source và một số bằng chứng lịch sử; trạng thái từng ca xem TEST_RESULTS. Không tự nâng lên ACCEPTED. |
| GD5-18 trong workspace Report | NOT VERIFIED | Không chạy lại bộ GD5-18 trong Prompt 01D. |
| Nghiệm thu toàn hệ thống | PLANNED | Cần nhóm đối chiếu test browser, sandbox và quyết định nghiệp vụ. |

`IMPLEMENTED` = có đường xử lý trong source; `INTEGRATED` = đã có trên baseline; `TESTED` = có ca chạy cụ thể; `ACCEPTED` chỉ khi có nghiệm thu nhóm; `NOT VERIFIED` là chưa đủ bằng chứng tại workspace này.
