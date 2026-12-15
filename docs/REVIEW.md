# GD7-01 — Báo cáo rà soát độc lập Ichigo Printing

**Prompt 6 · Nhóm 2 UEH · Môn Phát triển ứng dụng Thương mại điện tử**

**Ngày rà soát 15/12/2026 · Nhánh `main`**

**Commit đánh giá ban đầu [`7fd30fecf9326aea99d8391f9cb352c48fd8260a`](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/7fd30fecf9326aea99d8391f9cb352c48fd8260a)**

Mục 1–8 ghi nhận kết quả tại commit đánh giá ban đầu. Mục 9 đối chiếu với kiểm chứng độc lập, các lượt khắc phục và phiên bản tích hợp sau đó.

## 1. Mục tiêu, phạm vi và phiên bản

Đối chiếu yêu cầu bắt buộc và quy tắc nghiệp vụ với ứng dụng ASP.NET Core MVC trong `src/IchigoPrinting/`, cấu hình EF Core/SQLite và các kịch bản trong `tests/`. Thư mục `ecommerce-project/` là mẫu HTML và nằm ngoài phạm vi nghiệm thu MVC.

SHA trên được xác nhận từ `origin/main` lúc bắt đầu và khi chốt lượt rà soát ban đầu. Lượt đó đối chiếu sáu tệp thay đổi tại SHA mới và dùng bản local `6dce8ae` cho những tệp giống nhau. [Đối chiếu hai commit](https://github.com/serene-ngn24/ecommerce-website-project-gr2/compare/6dce8ae4d5e095ebd159fae9f0486d08967f8135...7fd30fecf9326aea99d8391f9cb352c48fd8260a) · [Báo cáo GD7-01 ngày 14/12](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/6dce8ae4d5e095ebd159fae9f0486d08967f8135/docs/REVIEW.md)

## 2. Tài liệu và phương pháp

Đã đọc các phần liên quan trong `docs/AGENTS.md`, `docs/REQUIREMENTS.md`, `docs/ARCHITECTURE.md`, `docs/DATABASE_DESIGN.md`, `docs/business-workflow.md`, `docs/TEST_PLAN.md`, `docs/TEST_RESULTS.md`, `docs/CHANGELOG.md` và `README.md`. Cả chín tệp đều mở được. Việc đối chiếu theo luồng **route → controller → service → EF Core → view → test**, đồng thời kiểm tra các điểm ghi `OrderStatusHistory` liên quan đến từng phát hiện. [Tài liệu tại SHA đánh giá ban đầu](https://github.com/serene-ngn24/ecommerce-website-project-gr2/tree/7fd30fecf9326aea99d8391f9cb352c48fd8260a/docs)

Lượt ban đầu là rà soát tĩnh. Chưa kiểm chứng từng dòng migration, từng bản ghi trong `Data/ghn-places.json`, nội dung từng ảnh minh chứng cũ hoặc cấu hình triển khai thật. Restore/build, ứng dụng, trình duyệt, bộ test, MoMo/GHN sandbox và SMTP đều ở trạng thái **NOT TESTED** tại lượt đó.

**Confirmed** nghĩa là bằng chứng đủ để xác nhận vấn đề. **Needs Verification** cần kiểm tra thêm. **Resolved** có bằng chứng sửa và kiểm thử lại ở phiên bản được nêu. **Improvement** là đề xuất cải thiện. **Not Reproduced** chỉ dùng sau khi đã thử tái hiện. Lượt ban đầu chưa có mục thuộc nhóm này.

## 3. Tình trạng hoàn thành chức năng tại mốc ban đầu

Đường dẫn tệp mã trong bảng được tính từ `src/IchigoPrinting/`, trừ các đường dẫn bắt đầu bằng `docs/` hoặc `tests/`. Các dòng nguồn trong mục 3–6 áp dụng tại `7fd30fe`.

| Phạm vi | Kết quả đối chiếu |
| --- | --- |
| **F01–F09, F11–F15** | Có đường triển khai MVC cho danh mục, chi tiết, tài khoản, chọn quy cách, thiết kế, giỏ và checkout. F03 gọi component đánh giá và hiển thị sản phẩm liên quan. Tình trạng chạy xuyên suốt chưa được xác nhận. `Controllers/ProductsController.cs:18`, `Views/Products/Details.cshtml:100–115`, `Program.cs:46–109`. |
| **F10** | Có phần hiển thị đánh giá và endpoint gửi đánh giá. Thiếu đường thao tác từ giao diện Customer cho sản phẩm đủ điều kiện. Xem P6-04. |
| **F16–F24** | Có xử lý revision, kiểm duyệt, báo giá, voucher, thanh toán, theo dõi và hủy đơn. MoMo đã được nối vào MVC ở mốc này. F19–F21 còn vấn đề về giao dịch hết hạn và kết quả trả về. Xem P6-01, P6-02. |
| **F25–F28** | F25 thiếu màn hình tra cứu giao dịch theo đơn cho Staff/Admin. F26 đã đóng được đợt, còn thiếu tạo, cập nhật và mở đợt. F27 có kiểm tra điều kiện gom và xuất CSV. F28 có các bước vận chuyển mới, cập nhật theo đợt và đồng bộ GHN. Xem P6-03 và P6-05–08. |
| **F29–F35** | Có các controller quản trị tương ứng. F32 có cấu hình GHN, phí dự phòng và miễn phí giao hàng. F35 tổng hợp giao dịch đã xác minh. Cần xác nhận số tiền và kết quả hiển thị bằng dữ liệu thử. `Areas/Admin/Controllers/ShippingController.cs:45–127`, `Areas/Admin/Controllers/DashboardController.cs:14–45`. |
| **F36–F38** | F38 đã nối vào MVC và có minh chứng lịch sử. F36 và F37 nằm trong mục phát triển sau. BR08–BR10 yêu cầu email cho một số sự kiện, và mã đã có dịch vụ email. Cần chốt phạm vi email theo sự kiện. `docs/REQUIREMENTS.md:188–193,231–246`, `Services/Mail.cs:105–115`. |

## 4. Phát hiện tại mốc ban đầu

| ID | Nhóm và yêu cầu | Mức độ · Xác minh | Phát hiện và bằng chứng | Tác động và đề xuất |
| --- | --- | --- | --- | --- |
| **P6-01** | Nghiệp vụ, dữ liệu · F19, F21, BR06, NFR08 | **High · Confirmed** | MoMo đổi `Pending` hết hạn thành `Expired` trong EF rồi hỏi SQLite còn `Pending` hay không trước khi lưu. Bản ghi cũ vẫn khớp truy vấn. Điều kiện hủy cũng chặn `Pending` mà không xét hết hạn. `Services/MoMoPaymentService.cs:34–55,74`, `Services/CustomerOrders.cs:253–267`. | Khách có thể bị kẹt ở bước thanh toán hoặc hủy. Xác minh kết quả giao dịch cũ trước khi xử lý hết hạn và thử lại trong cùng transaction. Kiểm tra callback muộn và giữ chỗ voucher. |
| **P6-02** | Thanh toán, giao diện · F19, F20, NFR09 | **High · Confirmed** | `MoMoReturn` có thể báo đơn đã thanh toán trong khi service chỉ lưu `ReceivedUnapplied` và yêu cầu đối soát. `Areas/Customer/Controllers/OrdersController.cs:213–228`, `Services/MoMoPaymentService.cs:167–198`. | Khách có thể hiểu nhầm kết quả. Hiển thị dựa trên trạng thái giao dịch và đơn đã lưu, có thông báo riêng khi chờ đối soát. |
| **P6-03** | Chức năng bắt buộc · F26 | **High · Confirmed** | Controller Staff có xem, gom, gỡ, đóng, xuất và cập nhật tiến độ. Điểm tạo đợt tìm được thuộc dữ liệu demo. Chưa thấy đường tạo, cập nhật hoặc mở đợt trong MVC. `docs/REQUIREMENTS.md:172`, `Areas/Staff/Controllers/PreOrderBatchesController.cs:14–43`, `Data/PreOrderBatchDemo.cs:15–17`. | Staff phụ thuộc đợt có sẵn. Bổ sung quản lý vòng đời và xác nhận đợt đã đóng từ chối nhận thêm đơn. |
| **P6-04** | Chức năng bắt buộc · F10, NFR09 | **Medium · Confirmed** | Có endpoint gửi và component đọc đánh giá. Đối chiếu route, views và mã giao diện chưa thấy form hoặc nút gửi từ đơn/sản phẩm đủ điều kiện. `Program.cs:155–156`, `Areas/Customer/Controllers/ProductReviewsController.cs:7–35`, `Areas/Customer/Views/Orders/Details.cshtml:25–62`, `Views/Shared/Components/ProductReviews/Default.cshtml:7–25`. | Khách chưa hoàn tất thao tác đánh giá qua website. Nối giao diện với endpoint hiện có và thử điều kiện đã mua, gửi lặp, hiển thị nhận xét. |
| **P6-05** | Chức năng bắt buộc · F25 | **High · Confirmed** | Chi tiết Staff truy vấn lịch sử và báo giá. Dashboard Admin tổng hợp giao dịch đã xác minh. Chưa thấy màn hình Staff/Admin tra cứu từng giao dịch, số tiền và xác minh theo đơn. `Services/StaffOrderQueries.cs:97–125`, `Areas/Admin/Controllers/DashboardController.cs:18–38`. | Nhân viên thiếu thông tin đối soát. Bổ sung tra cứu có phân quyền và giới hạn dữ liệu hiển thị. |
| **P6-06** | Kiểm thử hồi quy · F28, F38, BR10 | **High · Confirmed** | Hai kịch bản kỳ vọng `InProduction → Shipping`, trong khi mã yêu cầu qua `InTransitToVietnam` và `ArrivedAtWarehouse`. `Services/OrderProgressService.cs:32–40,59–66`, `tests/gd5-18/order_notifications.py:159,229–238`, `tests/IchigoPrinting.CheckoutChecks/Program.cs:2008–2033`. | Minh chứng cũ chưa chứng minh luồng mới. Cập nhật fixture, giữ ca chặn bỏ bước và kiểm tra lịch sử/thông báo theo đúng chủ đơn. |
| **P6-07** | Tích hợp, đồng thời · F18, F28, BR09–BR10, NFR08 | **High · Needs Verification** | GHN nhận yêu cầu tạo vận đơn trước khi mã vận đơn và tiến độ được lưu. Có đường trả mã để Staff xử lý thủ công nếu ghi nội bộ thất bại. Hiệu lực chống tạo trùng phụ thuộc cả vào GHN. `Services/CarrierShipments.cs:18–43,47–58`. | Kiểm tra hai yêu cầu đồng thời, thử lại và phục hồi khi ghi DB lỗi với sandbox hoặc cổng giả lập. |
| **P6-08** | Quy tắc nghiệp vụ, dữ liệu · F16–F19, BR02, BR08, NFR08 | **Medium · Needs Verification** | Luồng đổi giao hàng kiểm tra trạng thái, token và giao dịch trước khi tính phí. Có token đồng thời và cơ chế thay thế báo giá. Chưa có kết quả tranh chấp với chấp nhận báo giá hoặc thanh toán. `Services/OrderShippingChanges.cs:73–133`, `Services/QuotationService.cs:155–190`, `Data/V22ModelConfiguration.cs:113–145`. | Kiểm tra tiền hàng, phí, voucher, địa chỉ và giao dịch cùng phiên bản báo giá. Kiểm tra giữ phí đã chốt khi đổi địa chỉ sau thanh toán. |
| **P6-09** | Thông báo, nghiệp vụ · BR09–BR10, F36, F38 | **Medium · Confirmed** | Luồng MoMo ghi `Paid` và luồng gom đơn ghi `Batched`. Hai đường xử lý đã rà soát chưa gọi dịch vụ email cho các chuyển trạng thái này. `Services/MoMoPaymentService.cs:170–198`, `Services/PreOrderBatchService.cs:95–101,140–151`, `Areas/Staff/Controllers/PreOrderBatchesController.cs:24–26,60–69`, `docs/REQUIREMENTS.md:243–246`. | Lịch sử có thể cấp dữ liệu cho F38. Chốt các sự kiện cần email và kiểm tra gửi đúng một lần sau khi đã lưu. |
| **P6-10** | Kiểm thử · F12, F18, F23–F24, F32, NFR10 | **Medium · Confirmed** | Có 85 dòng ca và 81 mã riêng biệt. `TC-069`–`TC-072` trùng giữa báo giá và GHN. `TC-055/056` còn ghi chưa chạy. `TC-072` GHN dùng yêu cầu trực tiếp, bước bấm nút UI còn để ngỏ. `docs/TEST_PLAN.md:229–240,257–266`, `docs/TEST_RESULTS.md:498–499,641–656`. | Đổi mã trùng và gắn kết quả với SHA, môi trường, ngày chạy và bằng chứng. |
| **P6-11** | Tài liệu · NFR10, F18, F32, BR09–BR10 | **Medium · Confirmed** | README giới thiệu bản HTML/localStorage như bản hiện tại. Yêu cầu còn dòng loại trừ API vận chuyển trong khi BR09–BR10 yêu cầu GHN. Thiết kế dữ liệu vẫn mô tả phí checkout lấy từ bảng phí vùng. `README.md:13,29–39,95–105`, `docs/REQUIREMENTS.md:88,237–246`, `docs/DATABASE_DESIGN.md:659–660`, `Program.cs:46–69`. | Giảng viên có thể mở nhầm bản hoặc áp sai tiêu chí. Đưa MVC lên đầu README và thống nhất tài liệu về giao hàng, thanh toán, trạng thái và email. |
| **P6-12** | Bảo mật, riêng tư · F20, F28, NFR07 | **Low · Improvement** | Ghi chú tiến độ Staff được lưu vào `OrderStatusHistory.Note` và hiển thị ở trang Customer qua Razor. Chưa có bằng chứng lộ dữ liệu nhạy cảm. `Services/OrderProgressService.cs:83–93`, `Areas/Customer/Views/Orders/Details.cshtml:133`. | Ghi rõ nội dung khách sẽ thấy. Tách ghi chú nội bộ theo vai trò nếu nghiệp vụ cần. |

**Resolved có minh chứng lịch sử.** Lỗi ghép menu Admin từng chặn build đã được sửa trong PR #23. Restore, build và **7/7 ca GD5-18** được ghi nhận PASS trên `f8192c4` với Chrome, Kestrel và SQLite thử. P6-06 ghi nhận sai lệch kịch bản sau khi luồng nghiệp vụ thay đổi. [PR #23](https://github.com/serene-ngn24/ecommerce-website-project-gr2/pull/23) · [TEST_RESULTS.md, dòng 626–639](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/7fd30fecf9326aea99d8391f9cb352c48fd8260a/docs/TEST_RESULTS.md#L626-L639)

## 5. Các ca thiếu hoặc cần chạy lại tại mốc ban đầu

| Ưu tiên | Ca cần thực hiện | Bằng chứng cần lưu |
| --- | --- | --- |
| **1** | Restore/build và chạy `IchigoPrinting.CartChecks`, `IchigoPrinting.CheckoutChecks` và `tests/gd5-18/order_notifications.py` với SQLite thử riêng. | Log kèm SHA, SDK và kết quả từng bộ. |
| **1** | Thanh toán sandbox. Thử thành công, từ chối/hủy, hết hạn rồi thử lại, callback lặp hoặc đến muộn và giao dịch cần đối soát. | Đối chiếu `Payment`, `Quote`, `Order`, voucher, lịch sử và thông báo. |
| **1** | F26–F28 → F38. Mở/đóng đợt, từ chối đơn chưa đủ điều kiện, đối chiếu CSV và đi đủ các bước giao hoặc nhận tại cửa hàng. Thử Customer A/B, Guest, Staff/Admin, đánh dấu lặp và đăng nhập lại. | Lịch sử, badge, bàn phím và giao diện ở 375 px, 768 px, desktop. |
| **2** | `TC-055/056`. Kiểm tra quyền và header tải file, Staff yêu cầu sửa và Customer gửi lại thiết kế. | Log HTTP đã che dữ liệu cá nhân và ảnh từng vai trò. |
| **2** | GHN `TC-069`–`TC-072` sau khi đổi mã. Thử checkout qua trình duyệt, phí dự phòng, miễn phí theo ngưỡng, đổi địa chỉ và vận đơn. | Phí và địa chỉ trên đơn/báo giá, lịch sử và bằng chứng sandbox. |
| **2** | F10 và F25 sau khi nối giao diện. | Ảnh thao tác theo vai trò và đối chiếu dữ liệu lưu. |

Tất cả các ca trên ở trạng thái **NOT TESTED** trong lượt rà soát ban đầu. `Not Run` trong `TEST_PLAN.md` là trạng thái khởi tạo. Kết quả lịch sử được ghi riêng trong `TEST_RESULTS.md`.

## 6. Tổng hợp rủi ro bảo mật và dữ liệu

- **Quyền và dữ liệu cá nhân.** F38 lấy ID từ claim, lọc theo chủ đơn và dùng POST có antiforgery. Truy vấn ghi kiểm tra chủ sở hữu và dùng khóa duy nhất để an toàn khi lặp. Tải file có kiểm tra quyền và header hạn chế cache/nội dung. Cần chạy các ca đa vai trò, truy cập chéo tài khoản, upload và CSRF. `Infrastructure/OrderNotificationSetup.cs:10–22`, `Areas/Customer/Controllers/OrderNotificationsController.cs:10–35`, `Services/OrderNotifications.cs:12–51`, `Controllers/DesignFilesController.cs:13–40`.
- **Tài chính và lịch sử.** Mã có xác minh chữ ký MoMo, transaction và ràng buộc duy nhất. Rủi ro tập trung ở xử lý giao dịch hết hạn, thông báo trả về và phục hồi khi GHN đã tạo vận đơn nhưng SQLite chưa lưu. `Services/MoMoPaymentService.cs:129–208`, `Data/V22ModelConfiguration.cs:293–318`, `Services/CarrierShipments.cs:35–43`.
- **Chất lượng ngoài chức năng.** Chưa đo NFR02 hoặc xác nhận NFR01 ở ba kích thước trong lượt ban đầu. `docs/REQUIREMENTS.md:254–263`.

## 7. Thứ tự khắc phục và phân công đề xuất

1. **Nhóm thanh toán và báo giá** xử lý P6-01, P6-02, P6-05 rồi nghiệm thu sandbox và đối soát.
2. **Nhóm pre-order và xử lý đơn** hoàn thiện P6-03, xác minh P6-07 và phối hợp với **Duy Anh phụ trách F38** để chạy lại P6-06.
3. **Nhóm giao diện Customer và thiết kế** xử lý P6-04, chạy lại `TC-055/056` cùng Staff và chốt nội dung ghi chú hiển thị cho khách.
4. **QA và trưởng nhóm** chốt tiêu chí email, sửa mã TC trùng, cập nhật README và ghi kết quả trên SHA nghiệm thu.

## 8. Kết luận tại mốc ban đầu

Ứng dụng MVC đã có luồng đặt in, báo giá, thanh toán, pre-order và theo dõi đơn. **Chưa đủ bằng chứng để xác nhận nghiệm thu toàn bộ `main` tại `7fd30fe`.** F38 đã tích hợp và có minh chứng lịch sử **7/7 PASS**. Các khoảng trống tại mốc đánh giá tập trung ở F10, F25, F26, kết quả thanh toán và kiểm thử lại F28 → F38.

## 9. Bổ sung kiểm chứng độc lập và cập nhật sau rà soát (15/12/2026)

### 9.1. Phạm vi và căn cứ

Các mục 1–8 ghi nhận đợt rà soát tĩnh ban đầu tại commit `7fd30fecf9326aea99d8391f9cb352c48fd8260a`. Phần bổ sung tổng hợp kết quả kiểm chứng độc lập GD7-01, các lượt rà soát và khắc phục tiếp theo trong ngày 15/12/2026, cùng kết quả kiểm tra trên `main` trước khi công bố báo cáo.

- Mốc kiểm chứng độc lập: `7fd30fe`, rà soát tĩnh, không chạy ứng dụng hoặc bộ test tại mốc đó.
- Mốc audit tăng dần: [`cbd0185eaa0bdcae56aa43f3ed2338464b5c758e`](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/cbd0185eaa0bdcae56aa43f3ed2338464b5c758e). Có 7 commit mới, 49 tệp thay đổi so với mốc ban đầu, gồm tích hợp VNPay, cập nhật Staff/pre-order, email, giao diện đặt hàng và tài liệu kiểm thử.
- Mốc kiểm thử sau khắc phục: working tree trên `cbd0185`, bao gồm thay đổi local của Prompt 01C (CheckoutChecks), 01D (Quote Validation) và 02 V2 (cleanup, tài liệu và ERD). Tại thời điểm báo cáo cleanup, các thay đổi này **chưa commit/push**. Không quy kết kết quả của working tree này cho commit `cbd0185` nguyên trạng.
- Mốc kiểm thử trực tiếp trước khi công bố: [`499017aebc2f666906de73397db3f36634c23125`](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/499017aebc2f666906de73397db3f36634c23125). Các bản sửa test và tài liệu đã có trên `main` tại mốc này. Trước khi công bố, nhóm đưa minh chứng vào `docs/evidence/` tại [`d2b9efc`](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/d2b9efc7988883b30e66bce16d23ec88d5f37de6). Commit này chỉ tổ chức lại tài liệu và minh chứng. [Sửa CheckoutChecks và validation báo giá](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/2588883) · [Hoàn thiện tài liệu](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/2019ce6)

Căn cứ: `REVIEW_VALIDATION.md`, `INCREMENTAL_AUDIT_REPORT.md`, `CHECKOUT_REGRESSION_REPORT.md`, `ERD_FINALIZATION_REPORT.md`, `SCHEMA_COMPARISON.md`, `REPOSITORY_CLEANUP_REPORT.md` và kết quả bàn giao Prompt 01D. Đây là các hồ sơ kiểm chứng nội bộ của nhóm; tên tệp được ghi để truy xuất, không hàm ý chúng đã được đưa lên GitHub. Phần bổ sung tổng hợp từ các hồ sơ này, không phải một lượt chạy kiểm thử độc lập mới.

### 9.2. Đính chính và cập nhật P6-01 đến P6-12

| ID | Đính chính hoặc làm rõ kết luận ban đầu | Tình trạng cập nhật và việc còn cần xác minh |
| --- | --- | --- |
| P6-01 | Chặn hủy khi giao dịch chưa rõ kết quả là biện pháp bảo vệ dữ liệu tài chính. | Đường MoMo đã được gỡ tại `66d4f89`. Đường VNPay tại `499017a` có bước đối soát và lưu `Expired` trước khi truy vấn lại `Pending`. **Needs Verification** cho hết hạn, thử lại, điều kiện hủy và callback đến muộn qua sandbox. [VnPayPaymentService.cs](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/src/IchigoPrinting/Services/VnPayPaymentService.cs#L49-L76) |
| P6-02 | Phát hiện ban đầu liên quan đến thông báo của `MoMoReturn` khi giao dịch ở trạng thái `ReceivedUnapplied`. | `MoMoReturn` đã được gỡ khỏi `main`. Luồng VNPay đọc lại trạng thái giao dịch sau khi áp dụng kết quả trả về. **Needs Verification** cho thông báo VNPay trong ca chờ đối soát. [OrdersController.cs](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/src/IchigoPrinting/Areas/Customer/Controllers/OrdersController.cs#L237-L256) |
| P6-03 | Vòng đời F26 cần đủ các thao tác tạo, cập nhật, mở và đóng đợt. | `499017a` đã có action tạo, mở, cập nhật, hủy và đóng đợt. Hồ sơ audit trước đó có minh chứng trình duyệt cho một phần luồng. Chưa chạy lại toàn bộ vòng đời tại `499017a`. [PreOrderBatchesController.cs](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/src/IchigoPrinting/Areas/Staff/Controllers/PreOrderBatchesController.cs#L44-L74) |
| P6-04 | Endpoint gửi đánh giá đã tồn tại, trả JSON; cần đường thao tác Customer phù hợp và xử lý phản hồi từ endpoint. | **Still open theo audit tăng dần:** chưa thấy thay đổi trực tiếp ở module gửi đánh giá. Cần kiểm tra đơn đủ điều kiện, gửi lặp và hiển thị đánh giá. |
| P6-05 | Phân biệt trang thanh toán của Customer với yêu cầu Staff/Admin tra cứu giao dịch theo đơn. | **Partially resolved:** bảng giao dịch Staff đã được bổ sung ở source; chưa kiểm thử giao diện và quyền truy cập trên candidate cuối. |
| P6-06 | Sai lệch nằm ở kịch bản kiểm thử của mốc ban đầu. | `CheckoutChecks` đã đồng bộ luồng mới. Script GD5-18 tại `499017a` cũng dùng `InTransitToVietnam` sau `InProduction`. `CheckoutChecks` đã PASS, còn GD5-18 chưa chạy lại tại SHA này. [Kịch bản GD5-18](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/tests/gd5-18/order_notifications.py#L225-L239) |
| P6-07 | Code gọi GHN trước khi lưu DB là khoảng hở tích hợp đã xác nhận. Có `client_order_code`, nhưng chưa xác minh hiệu lực chống trùng phía GHN. | **Needs Verification:** thử tạo đồng thời, retry và tình huống GHN thành công nhưng SQLite ghi thất bại. Không kết luận đã xảy ra vận đơn trùng. |
| P6-08 | Có concurrency token và cơ chế supersede quote. Rủi ro tranh chấp đổi địa chỉ/xác nhận báo giá/thanh toán là giả thuyết cần thử. | **Needs Verification:** các ca đổi địa chỉ tuần tự trong CheckoutChecks không thay thế kiểm thử đồng thời hoặc callback gateway. |
| P6-09 | F36 xếp email vào phát triển sau nhưng BR10 có yêu cầu email khi đổi trạng thái; cần thống nhất phạm vi. | **Partially resolved:** có bổ sung code email trạng thái/đợt gom và minh chứng SMTP trước đó; chưa chạy lại SMTP thật tại candidate cuối, chưa xác nhận gửi đúng một lần cho từng sự kiện. |
| P6-10 | Số 85 dòng ca/81 mã riêng biệt tại mốc ban đầu là đúng; ngoài trùng ID còn có ca báo giá dùng nghiệp vụ địa chỉ cũ. | **Partially resolved:** commit `cbd0185` đổi mã GHN thành TC-075–078; cleanup local cập nhật TEST_PLAN/TEST_RESULTS. Các ca TC-055/056 và thao tác GHN qua UI vẫn cần minh chứng phù hợp. |
| P6-11 | Ngoài README và thiết kế dữ liệu, cần đồng bộ `AGENTS.md`, `ARCHITECTURE.md` và `TEST_PLAN.md` với GHN/payment/pre-order. | **Partially resolved:** các tài liệu này và DBML đã cập nhật trong cleanup local. `REQUIREMENTS.md` được giữ nguyên chờ nhóm phê duyệt phạm vi; ERD PNG đã được người dùng xuất lại nhưng chưa có kết quả Final Verification. |
| P6-12 | Ghi chú Staff có thể xuất hiện trên trang Customer và email. Razor encode nội dung; chưa chứng minh lộ dữ liệu nhạy cảm hoặc XSS. | **Improvement:** source đã thêm cảnh báo về ghi chú; cần xác nhận hiển thị và nội dung được phép gửi khách. Nếu cần ghi chú nội bộ, phải tách theo quyền. |

### 9.3. Phát hiện bổ sung

Đường dẫn mã ứng dụng dưới đây tính từ `src/IchigoPrinting/`, trừ đường dẫn bắt đầu bằng `tests/` hoặc `docs/`. Các phát hiện giữ cùng quy ước mức độ và xác minh của mục 4.

| ID | Nhóm và yêu cầu | Mức độ · Xác minh | Phát hiện và bằng chứng | Tác động, xử lý và trạng thái |
| --- | --- | --- | --- | --- |
| **P6-13** | Kiểm thử hồi quy · F15–F18, BR09, NFR10 | **High · Confirmed** | `tests/IchigoPrinting.CheckoutChecks/Program.cs` còn dùng `ShippingFee`, `AppDbContext.ShippingFees`, `ShippingRegionResolver` và contract báo giá cũ. Audit tại `cbd0185` ghi nhận **44 lỗi biên dịch**, không phải 44 lỗi ứng dụng độc lập. | **Resolved trong working tree local:** Prompt 01C cập nhật fixture, DI, fake GHN và test theo contract mới. Build test 0 lỗi, 0 cảnh báo; sau hotfix đạt 183/183 PASS. Không khôi phục API Shipping cũ trong ứng dụng. Payment gateway thực tế vẫn cần test riêng; ca kiểm tra quyền vào trang thanh toán không thay thế kiểm thử giao dịch. |
| **P6-14** | Phương thức HTTP, bảo mật · F19, quy tắc AGENTS | **Medium · Confirmed qua source** | `MoMoReturn` cũ có thể ghi Payment/Order khi nhận GET. Sau khi gỡ MoMo, `VnPayReturn` và VNPay IPN trên `499017a` vẫn có thể áp dụng kết quả đã xác minh chữ ký. [VnPayReturn](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/src/IchigoPrinting/Areas/Customer/Controllers/OrdersController.cs#L237-L256) · [VNPay IPN](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/src/IchigoPrinting/Controllers/VnPayController.cs#L9-L23) | Đối chiếu yêu cầu nhà cung cấp với quy ước HTTP của repo, rồi kiểm chứng callback lặp và các tình huống đối soát. Bằng chứng xác nhận đường cập nhật trạng thái có kiểm tra chữ ký, chưa chứng minh có thể giả mạo thanh toán. |
| **P6-15** | Tài liệu, quản lý yêu cầu · F17, F19, F26, F32, NFR10 | **Medium · Confirmed** | `docs/AGENTS.md` từng loại voucher/pre-order, mô tả payment mô phỏng và phí theo bảng vùng; `docs/REQUIREMENTS.md` và source lại thể hiện các chức năng này. `docs/TEST_PLAN.md` từng còn contract đổi địa chỉ cũ. Đây là phần mở rộng của P6-11, không phải một lỗi runtime mới. | **Partially resolved trong working tree local:** cập nhật AGENTS, ARCHITECTURE, README, PROJECT_PLAN, TEST_PLAN/RESULTS và tài liệu DB. Phạm vi yêu cầu F36/F37 và chính sách production vẫn cần nhóm xác nhận; không tự thay đổi REQUIREMENTS. |
| **P6-16** | Validation báo giá · F24, NFR09 | **High · Confirmed qua runtime** | POST `/Admin/Quotes/Save/{id}` thiếu `Form.Lines` với CSRF hợp lệ làm `QuotationService` trả `InvalidInput`, nhưng `QuotesController.Save` render View Edit khi thiếu line model; `Areas/Admin/Views/Quotes/Edit.cshtml:25` phát sinh `ArgumentOutOfRangeException` và HTTP 500. Số báo giá không tăng. | **Resolved trong working tree local:** Prompt 01D chuẩn bị đủ dòng form trước khi render validation, giữ giá/ghi chú hợp lệ đã nhập, không tạo báo giá từ request sai. Giữ và bổ sung regression test; CheckoutChecks và CartChecks đều PASS sau sửa. Cần xác nhận lại trên commit tích hợp cuối. |

### 9.4. Kết quả kiểm thử sau khắc phục

| Kiểm tra | Kết quả | Phạm vi |
| --- | --- | --- |
| Application Release build | PASS – 0 lỗi, 0 cảnh báo | Working tree chứa Prompt 01C/01D/02 V2 |
| CheckoutChecks build | PASS – 0 lỗi, 0 cảnh báo | Test đã cập nhật theo GHN |
| CheckoutChecks mặc định | 183/183 PASS | SQLite thử riêng, GHN giả lập |
| CheckoutChecks `--preview` | 186 PASS, 0 FAIL | Host thử dừng thủ công sau khi ghi kết quả; có ca trùng với chế độ mặc định, không cộng hai số thành tổng độc lập |
| CartChecks | 56/56 PASS | Không ghi nhận hồi quy trong bộ kiểm thử này |
| GD5-18 | NOT TESTED ở candidate trên | Script phụ thuộc Debug output trong source; giữ nguyên minh chứng 7/7 PASS lịch sử tại `f8192c4` |
| VNPay/MoMo, GHN và SMTP thực tế | NOT TESTED trong các lượt regression nêu trên | Không gọi dịch vụ ngoài; kiểm thử Sandbox và production phải ghi nhận riêng |
| Browser/mobile acceptance | NOT TESTED đầy đủ | Không suy diễn từ source diff thành nghiệm thu trực quan |

CheckoutChecks sau Prompt 01C ghi 181 PASS/1 FAIL (preview 184 PASS/1 FAIL), ca FAIL là P6-16. Sau Prompt 01D và cleanup, kết quả đạt như bảng trên. Kiểm thử sử dụng dữ liệu và upload storage cô lập. Các kết quả này áp dụng cho working tree được mô tả ở mục 9.1.

**Kiểm tra trực tiếp tại `499017a`.** Với SDK .NET 10.0.405, build Release của ứng dụng, CheckoutChecks và CartChecks đều **PASS, 0 cảnh báo, 0 lỗi**. CheckoutChecks mặc định **183/183 PASS** và CartChecks **56/56 PASS** bằng fixture SQLite thử của hai bộ, cả hai thoát với mã `0`. Lượt này chưa chạy `--preview`, GD5-18, trình duyệt hoặc dịch vụ sandbox thật. Ở lượt CartChecks, host thử ghi log Data Protection liên quan đến khóa DPAPI của môi trường, còn toàn bộ 56 assertion đạt. [Kết quả lịch sử của nhóm để đối chiếu](https://github.com/serene-ngn24/ecommerce-website-project-gr2/blob/499017aebc2f666906de73397db3f36634c23125/docs/TEST_RESULTS.md#L669-L696)

### 9.5. Đồng bộ database và tài liệu

Theo Prompt 03, SQLite mới tạo bằng 10 migrations có 32 bảng (25 nghiệp vụ, 7 Identity), 317 cột, 32 PK, 53 FK, 95 indexes (gồm 7 index PK ngầm định), 70 CHECK và 3 trigger. Không tính bảng nội bộ SQLite/EF Core vào số bảng ERD. Không tạo migration mới hoặc sửa schema ứng dụng.

Cleanup đã cập nhật `docs/DATABASE_DESIGN.md`, `docs/DATABASE_ERD.dbml` và `docs/images/erd.png`; DBML đối chiếu inventory không có sai khác sau khi sửa chiều ba quan hệ một-một. Người dùng đã xuất lại PNG từ DBML cuối; kết quả kiểm tra ảnh và Git diff cuối vẫn cần Final Verification xác nhận.

Hai file JavaScript 0 byte không có tham chiếu được loại bỏ theo Minimal Cleanup; baseline HTML và minh chứng học tập được giữ. Còn 3 liên kết hỏng tới 2 đích minh chứng lịch sử (`GD2-06_REVIEW_INPUT.md`, `prompt031-evidence/confirmation-1366.png`). Không tạo minh chứng thay thế. Kiểm tra secret theo mẫu trên working tree chưa phát hiện credential literal trong các hit được ghi nhận; không thay thế rà soát Git history hoặc PII trong ảnh.

### 9.6. Các việc cần xác nhận trước nghiệm thu

1. Kiểm thử VNPay Sandbox cho các ca thành công, thất bại/hủy, hết hạn, thử lại, callback lặp/đến muộn, đối soát và thông báo đúng trạng thái. Đối chiếu Payment/Quote/Order, voucher và lịch sử.
2. Chạy lại GD5-18 theo luồng trạng thái mới; kiểm tra phân quyền và thông báo của đúng chủ đơn. Xác nhận các thao tác F10, F25, F26 và các ca TC-055/056 còn thiếu minh chứng.
3. Kiểm thử đồng thời giữa thay đổi địa chỉ, báo giá và thanh toán; xác minh cơ chế chống trùng và phục hồi khi tạo vận đơn GHN.
4. Chốt phạm vi F36/F37, nội dung ghi chú hiển thị cho khách và bằng chứng email theo từng sự kiện. Hoàn thiện kiểm tra responsive, bảo mật và dữ liệu cá nhân theo phạm vi nhóm thống nhất.
5. Review diff, xác nhận commit tích hợp cuối, đồng bộ ảnh ERD và kiểm tra lại các bộ test liên quan nếu source/test thay đổi. Ghi kết quả mới vào TEST_RESULTS, không sửa kết quả lịch sử.

### 9.7. Kết luận bổ sung

**APPROVED WITH REVISIONS** đối với kết quả rà soát tĩnh GD7-01 ban đầu, với các đính chính và bổ sung tại mục 9.2–9.3. Các lỗi biên dịch CheckoutChecks và validation báo giá đã được xử lý, có bằng chứng regression PASS trong working tree local. Các vấn đề tài liệu đã được cải thiện đáng kể nhưng còn nội dung cần nhóm phê duyệt và minh chứng lịch sử thiếu.

**CONDITIONAL READY** đối với `main` tại `499017a`. Build và hồi quy CheckoutChecks/CartChecks đã được xác nhận lại. Còn cần bằng chứng GD5-18, nghiệm thu trình duyệt và xác minh các giao dịch sandbox theo mục 9.6 trước khi kết luận nghiệm thu toàn bộ hệ thống.
