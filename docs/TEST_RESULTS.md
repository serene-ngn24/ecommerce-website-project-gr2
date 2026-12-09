# Kết quả kiểm thử MVC

## GD5-01 — Trang chủ và danh sách sản phẩm

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Phiên bản:** bản local GD4-02 và phần giá tham khảo GD5-01, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5076` và SQLite thử riêng. Kiểm tra bằng yêu cầu HTTP trực tiếp và đối chiếu nội dung HTML trả về.

| Mã ca | Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| GD5-01-TC01 | Hai quy cách đang hoạt động của Custom Printed Slogan cùng giá 120.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị một giá tham khảo **120.000 ₫** trên thẻ. | Đạt |
| GD5-01-TC02 | Hai quy cách đang hoạt động của Uchiwa Fan có giá 85.000 ₫ và 150.000 ₫, quy cách đã tắt có giá 45.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị **85.000 ₫ – 150.000 ₫** trên thẻ. Quy cách đã tắt không làm thay đổi khoảng giá. | Đạt |

Kiểm tra bổ sung qua HTTP cho thấy trang chủ hiển thị 4 sản phẩm `IsFeatured`, `/Products` hiển thị 8 sản phẩm mẫu và `?category=quat` chỉ hiển thị Uchiwa Fan. Danh mục không có kết quả hiển thị thông báo rỗng. Khi tắt toàn bộ quy cách của một sản phẩm trong DB thử, sản phẩm đó vắng mặt ở cả hai trang. Fabric Slogan hiển thị **120.000 ₫ – 180.000 ₫** từ ba quy cách đã seed. Các giá trị thử được khôi phục sau kiểm tra.

### Minh chứng hiển thị ưu đãi

Ngày 08/12/2026, chụp PNG trên Chrome và MVC local dùng bản sao SQLite có ưu đãi 20% đang hiệu lực. Cả hai trang đều hiển thị giá gốc gạch ngang, giá hiện hành và tỷ lệ giảm. Fabric Slogan hiển thị khoảng **96.000 – 144.000 ₫**. Custom Printed Slogan hiển thị một giá **120.000 ₫**.

![Trang chủ MVC hiển thị giá ưu đãi trong mục Sản phẩm nổi bật](minh-chung-truong/gd5-01/01-trang-chu-co-uu-dai.png)

![Danh sách sản phẩm MVC hiển thị các thẻ có giá ưu đãi](minh-chung-truong/gd5-01/02-danh-sach-co-uu-dai.png)

## GD5-02 — Tìm kiếm, lọc và sắp xếp

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Phiên bản:** bản local GD5-02, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5077` với SQLite thử riêng. Kiểm tra phản hồi HTML qua HTTP.

| Mã ca | Quan sát thực tế | Trạng thái |
| --- | --- | --- |
| GD5-02-TC01 | Mặc định và sau Đặt lại đều có 8 sản phẩm, trang chủ vẫn có 4. Từ khóa ` ACRYLIC ` và danh mục Mica trả đúng hai sản phẩm theo cả hai chiều. Lọc Ảnh in sắp Postcard trước Photocard. | Đạt |
| GD5-02-TC02 | Khoảng 50.000–100.000 ₫ trả Postcard, Photocard, Keychain, Uchiwa; hai biên 75.000 ₫ chỉ trả Keychain; khoảng 0–45.000 ₫ chỉ trả Badge. | Đạt |
| GD5-02-TC03 | Kết hợp đủ năm thuộc tính lọc trả đúng Fabric. Tổ hợp khớp trên các quy cách khác nhau trả danh sách rỗng. Khi lọc Slogan từ 150.000 ₫ và sắp giảm, Custom Printed Slogan đứng trước Fabric. Thẻ Fabric giữ khoảng 120.000–180.000 ₫. | Đạt |
| GD5-02-TC04 | Các giá sai và số mặt in 3 đều bị báo lỗi. Khoảng giá đảo biên đánh dấu cả hai ô. Các phản hồi lỗi đều không có thẻ sản phẩm. | Đạt |
| GD5-02-TC05 | Từ khóa `xyz` với danh mục Quạt trả 0 / 8 kèm thông báo rỗng. | Đạt |
| GD5-02-TC06 | Tên thử `ẢNH MẪU [DEMO]` khớp từ khóa chữ thường cùng dấu và ngoặc. Hai từ khóa không dấu hoặc khác ngoặc không khớp. Tên được khôi phục sau kiểm tra. | Đạt |
| GD5-02-TC07 | Tắt quy cách 30 × 70 cm làm quy cách đó vắng khỏi bộ lọc và kết quả. Thẻ Fabric hiển thị 120.000–150.000 ₫. Quy cách được bật lại sau kiểm tra. | Đạt |

Minh chứng Chrome trên bản MVC thử riêng. [Lọc kết hợp theo năm thuộc tính](minh-chung-truong/gd5-02/01-loc-ket-hop.png) · [Khoảng giá không hợp lệ](minh-chung-truong/gd5-02/02-khoang-gia-khong-hop-le.png).

## GD5-16 — Hiển thị đánh giá sản phẩm

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường chạy bản Release đã stage trên host MVC thử, dùng component và view của dự án với SQLite riêng.

| Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| Custom Printed Slogan chưa có đánh giá. | HTTP 200, hiện “Chưa có đánh giá.” | Đạt |
| Fabric Slogan có hai đánh giá công khai (5 và 3 sao) và một đánh giá ẩn. Uchiwa Fan có đánh giá riêng. | HTTP 200, hiện “4,0 / 5 từ 2 đánh giá” và đúng hai đánh giá công khai. Đánh giá ẩn và đánh giá của Uchiwa Fan vắng mặt. Nội dung có thẻ HTML được hiển thị dưới dạng văn bản. | Đạt |

## GD5-16 — Gửi đánh giá sản phẩm

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường build Release .NET 10 với 0 lỗi và 0 cảnh báo. Chạy HTTP qua Kestrel tại `http://127.0.0.1:5086`, dùng lại host thử GD5-10 với cookie ASP.NET Core Identity, form Razor có anti-forgery và controller thật của ứng dụng.

Dùng bản sao SQLite của đợt thử GD5-16 trước. Bản gốc đã có hai tài khoản, đơn `Completed` của mỗi khách và đơn `Shipping` của khách A. Bổ sung role `Customer` còn thiếu cho khách B và ba dòng đơn chưa có đánh giá cho A. Hai tài khoản dùng mật khẩu tạm trên bản sao. Trước mỗi yêu cầu, đối chiếu chủ đơn, trạng thái đơn và sự tồn tại của đánh giá cho đúng điều kiện của ca.

| Mã ca | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| GD5-16-TC01 | Khách A gửi 1, 3 và 5 sao trên ba dòng `Completed` của mình. Ba yêu cầu trả HTTP 200. SQLite lưu đúng ba đánh giá. Component hiển thị nhận xét ở đúng sản phẩm trên view thử. | Đạt |
| GD5-16-TC02 | Khách B gửi vào dòng `Completed` của A trước khi A đánh giá. Kiểm tra thêm A gửi vào dòng `Completed` của B. Hai dòng đều chưa có đánh giá. Cả hai yêu cầu trả HTTP 404 và SQLite giữ nguyên. | Đạt |
| GD5-16-TC03 | A gửi 4 sao vào dòng chưa có đánh giá thuộc đơn `Shipping` của mình. HTTP 404 và SQLite vẫn chưa có đánh giá cho dòng đó. | Đạt |
| GD5-16-TC04 | A gửi điểm 0 và 6 vào hai dòng `Completed` đủ điều kiện và chưa có đánh giá. Cả hai trả HTTP 400 với mã `invalid_rating`. SQLite giữ nguyên. | Đạt |
| GD5-16-TC05 | A gửi lần đầu nhận HTTP 200. Lần hai cùng dòng nhận HTTP 409 và điểm, nhận xét gốc được giữ. Trên dòng mới khác, hai POST đồng thời trả một HTTP 200 và một HTTP 409, chỉ lưu một đánh giá. | Đạt |

Kiểm tra bổ sung trên host thử cho thấy POST chưa đăng nhập trả HTTP 401 và POST thiếu anti-forgery trả HTTP 400. Cả hai yêu cầu đều không tạo đánh giá. Ứng dụng chính hiện chưa đăng ký route gửi đánh giá vì GD5-05 chưa có trên `main`.

**5/5 ca đạt trên host thử có Identity. Chờ nghiệm thu trên ứng dụng chính.** Mốc 11/12 chạy lại năm ca qua đăng nhập GD5-05. Cùng lượt đó, kiểm tra GD5-10 bằng tài khoản Admin của nhóm và tài khoản Customer.

## GD5-10 — Quản trị sản phẩm và danh mục

**Ngày chạy:** 08/12/2026. **Người chạy:** Codex hỗ trợ Nguyễn Văn Trường. **Môi trường:** bản Release local, SQLite và thư mục ảnh thử riêng. Dùng controller và Razor của khu vực Admin trong host MVC thử có cookie Identity và tài khoản seed. Đối chiếu các thay đổi qua HTTP trên ứng dụng chính cùng DB. Việc đăng nhập qua giao diện GD5-05 thuộc đợt nghiệm thu sau khi ghép.

**Tổng kết:** 6/6 ca đạt trên host thử có Identity. Sau khi GD5-05 được tích hợp, chạy lại trên ứng dụng chính với tài khoản Admin của nhóm và tài khoản Customer trước khi chốt nghiệm thu.

| Mã ca | Quan sát thực tế | Trạng thái |
| --- | --- | --- |
| GD5-10-TC01 | Ứng dụng chính chưa có scheme đăng nhập nên `/Admin/Products` trả 404. Host thử trả 401 cho khách, 403 cho Customer và 200 cho Admin. POST của Admin thiếu anti-forgery token trả 400. | Đạt trên môi trường thử |
| GD5-10-TC02 | Đã thêm, sửa danh mục và tạo sản phẩm với ảnh JPG. Đã thay tên và ảnh PNG. File HTML dùng đuôi `.jpg` bị từ chối. Ảnh phía khách trả HTTP 200 với MIME ảnh và `nosniff`. | Đạt |
| GD5-10-TC03 | Lưu được giá tham khảo. Tổ hợp khác cách viết hoa hoặc khoảng trắng nhưng trùng thông số bị chặn. Giá âm bị chặn. Gửi ID quy cách của sản phẩm khác trả 404. | Đạt |
| GD5-10-TC04 | Bật/tắt sản phẩm, danh mục hoặc quy cách cuối làm thay đổi danh sách phía khách. Sản phẩm đánh dấu nổi bật xuất hiện trên trang chủ khi đủ điều kiện hiển thị. | Đạt |
| GD5-10-TC05 | Máy chủ giữ danh mục còn một sản phẩm đã ẩn và báo cần chuyển sản phẩm sang danh mục khác. Danh mục rỗng được xóa. | Đạt |
| GD5-10-TC06 | Chặn sửa kích thước của quy cách đã có dòng đơn. Giá tham khảo mới 127.000 ₫ hiện phía khách và giá snapshot của dòng đơn vẫn là 91.000 ₫. | Đạt |

Minh chứng trên host MVC thử có Identity. [Danh sách sản phẩm](minh-chung-truong/gd5-10/01-danh-sach-san-pham.png) · [Ảnh và quy cách sản phẩm](minh-chung-truong/gd5-10/02-thong-tin-va-quy-cach.png) · [Danh mục còn sản phẩm](minh-chung-truong/gd5-10/03-danh-muc-con-san-pham.png).

## GD5-17 và GD5-01 — Giá ưu đãi theo quy cách

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường build Release .NET 10 với 0 lỗi và 0 cảnh báo. Chạy migration `AddProductOptionPromotions` trên bản sao SQLite V2.2 đã có dữ liệu. Kiểm tra giá qua HTTP trên ứng dụng MVC và kiểm tra giá theo quy cách cùng form Admin trên host MVC thử.

| Mã ca | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| GD5-17-TC01 | Migration giữ nguyên dữ liệu của 26 bảng hiện có. SQLite vượt qua `integrity_check` và `foreign_key_check`. Lịch liền kề lưu được. Lịch chồng nhau, ngày đảo, giá âm, giá bằng hoặc cao hơn giá gốc và FK sai bị chặn. Hạ giá tham khảo xuống bằng giá ưu đãi đang chạy hoặc sắp chạy bị chặn. Form Admin báo lỗi tại trường giá và giá cũ được giữ. | Đạt |
| GD5-17-TC02 | Trang chủ và `/Products` hiện Custom Printed Slogan 60.000 ₫, giá gốc 150.000 ₫ và giảm 60%. Uchiwa dùng 85.000–110.000 ₫ khi các lịch thử chưa bắt đầu hoặc đã hết hạn. Qua bốn lần tải `/Products`, Acrylic Keychain đổi giá 75.000 → 50.000 → 55.000 → 75.000 ₫ theo đồng hồ, trong khi các lịch đã lưu giữ nguyên. | Đạt |
| GD5-17-TC03 | Fabric chỉ giảm một quy cách nên thẻ hiện 90.000–150.000 ₫. Uchiwa cùng giảm 20% hiện 68.000–88.000 ₫, giá gốc 85.000–110.000 ₫ và tỷ lệ giảm. Đổi một quy cách sang 88.001 ₫ làm thẻ chỉ hiện khoảng giá hiện hành. Giá 0 ₫ và giảm 100% hiển thị đúng. Host chi tiết thử đọc đúng giá gốc 180.000 ₫, giá ưu đãi 90.000 ₫, giảm 50% cho quy cách Fabric được giảm. Quy cách đã tắt vắng mặt trong host thử và không ảnh hưởng giá thẻ. | Đạt |
| GD5-17-TC04 | Lọc Fabric đúng kích thước, chất liệu, số mặt và giá 90.000 ₫ trả một sản phẩm. Tổ hợp khớp ở hai quy cách khác nhau trả rỗng. Lọc lại theo giá gốc 180.000 ₫ của quy cách đang ưu đãi cũng trả rỗng. Giá tăng xếp Custom Printed Slogan trước Fabric và giá giảm xếp ngược lại. Hết ưu đãi Keychain, lọc 50.000–55.000 ₫ trả rỗng và lọc 75.000 ₫ trả đúng Keychain. | Đạt |
| GD5-17-TC05 | Sau khi ưu đãi Keychain hết hạn, dòng báo giá của cùng quy cách giữ đơn giá đã chốt 80.000 ₫. Voucher vẫn giảm 20.000 ₫. Tổng báo giá đã xác nhận và số tiền giao dịch mô phỏng đã lưu đều giữ 170.000 ₫. Kiểm tra bằng cách đối chiếu dữ liệu trước và sau các yêu cầu MVC, với báo giá và giao dịch thử được tạo sẵn. | Đạt |

Chạy lại đủ **7/7 ca GD5-02** trên MVC trước khi nạp ưu đãi thử. Các ca tìm kiếm, lọc, sắp xếp, nhập giá sai, không có kết quả, tên có dấu và quy cách đã tắt đều đạt. Trên một bản sao riêng, hạ migration về `InitialCreate` đã gỡ được bảng và trigger ưu đãi, giữ nguyên các tổng tiền đã lưu.

Giá theo quy cách đã được kiểm tra bằng view thử gọi `ProductCatalog.GetOptionPricesAsync` cùng partial `_CatalogPrice`. Kiểm thử thao tác chọn quy cách trên trang chi tiết của nhóm sẽ chạy khi GD5-03 tích hợp.

## GD5-17 — Voucher trên báo giá

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường build Release .NET 10 với 0 lỗi và 0 cảnh báo. Chạy service `QuoteVouchers` qua EF Core trên bản sao SQLite đã áp dụng migration. Dùng đồng hồ thử UTC cố định để kiểm tra chính xác thời điểm bắt đầu và kết thúc. Các ca dưới đây chạy ở mức service và CSDL.

**9/9 ca đạt ở tầng service trên SQLite.**

| Mã ca | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| GD5-17-V01 | Mã viết hoa thường lẫn lộn và có khoảng trắng đầu cuối được nhận đúng tại thời điểm bắt đầu. Tiền hàng 100.000 ₫ vừa đủ ngưỡng, giảm 20.000 ₫, giữ phí ship 30.000 ₫. Báo giá lưu mã chuẩn hóa, tiền giảm và tổng 110.000 ₫. | Đạt |
| GD5-17-V02 | Mã đúng mốc kết thúc, chưa bắt đầu, ngừng hoạt động, không tồn tại hoặc chuỗi chứa hai mã đều bị từ chối. Báo giá giữ nguyên. | Đạt |
| GD5-17-V03 | Tiền hàng 90.000 ₫ dưới ngưỡng 100.000 ₫ bị từ chối dù phí ship là 20.000 ₫. | Đạt |
| GD5-17-V04 | Mức giảm cố định 120.000 ₫ được giới hạn ở tiền hàng 80.000 ₫. Tổng còn đúng phí ship 25.000 ₫. | Đạt |
| GD5-17-V05 | Giảm 17% trên 100.003 ₫ làm tròn xuống 17.000 ₫. Với trần 15.000 ₫ và phí ship 30.000 ₫, tổng lưu là 115.003 ₫. Kiểm tra thêm phép tính phần trăm với `long.MaxValue`. | Đạt |
| GD5-17-V06 | Sau khi xác nhận báo giá, đổi mã, mức giảm và trạng thái voucher từ một DbContext riêng để mô phỏng thao tác Admin. Báo giá giữ mã cũ, mức giảm 20.000 ₫ và tổng 110.000 ₫. Bản ghi Payment thử vẫn là 110.000 ₫. | Đạt |
| GD5-17-V07 | Xem thử năm lần khi đã có một Payment `Pending` tạo sẵn. Báo giá nháp giữ nguyên. Số bản ghi voucher, Payment, lượt giữ thử và cấu hình giới hạn giữ nguyên. | Đạt |
| GD5-17-V08 | Thay mã trên báo giá nháp chỉ lưu mã mới. Bỏ mã trả tiền giảm về 0. Rollback giao dịch của luồng lập báo giá khôi phục dữ liệu. Báo giá đã gửi giữ nguyên. | Đạt |
| GD5-17-V09 | Từ chối bỏ mã khi tổng mới vượt giới hạn kiểu tiền. Báo giá nháp giữ nguyên. SQLite vượt qua `integrity_check` và `foreign_key_check`. | Đạt |

Ảnh từ trang demo local gọi `QuoteVouchers.PreviewAsync` trên báo giá nháp thử. Tiền hàng 250.000 ₫ và phí vận chuyển 30.000 ₫ giữ nguyên ở cả hai lần xem. [Mã DEMO10 hợp lệ, giảm 20.000 ₫ và tổng 260.000 ₫](minh-chung-truong/gd5-17/01-xem-truoc-voucher-hop-le.png) · [Mã DEMOHETHAN bị từ chối và tổng giữ 280.000 ₫](minh-chung-truong/gd5-17/02-voucher-het-han.png).

Chưa có luồng tạo Payment trên `main`. Kiểm tra giới hạn toàn hệ thống, giới hạn từng khách và giữ lượt trong giao dịch tạo Payment sẽ chạy khi tích hợp GD5-09. Luồng áp mã trên giao diện báo giá và màn Admin vẫn chờ nghiệm thu.

## GD5-17 F33 — Quản trị voucher

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường build Release trên .NET 10 với 0 lỗi và 0 cảnh báo. **6/6 ca đạt trên host MVC thử có Identity.** Host tái dùng thiết lập thử GD5-10, chạy controller và Razor thật tại `http://127.0.0.1:5089`, dùng hai tài khoản Admin và Customer trên bản sao SQLite.

| Mã ca | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| F33-01 | Admin mở được màn voucher từ menu Admin. Cả năm đường dẫn danh sách, thêm, sửa và hai POST lưu trả HTTP 401 với khách chưa đăng nhập và HTTP 403 với Customer. POST của Admin thiếu anti-forgery trả HTTP 400. | Đạt |
| F33-02 | Admin tạo voucher 25%, trần 18.000 ₫, tiền hàng tối thiểu 100.000 ₫, 7 lượt toàn hệ thống và 2 lượt mỗi khách. Mã được chuẩn hóa. Thời hạn UTC, trạng thái và cờ công khai đọc lại đúng trên form và SQLite. Service xem báo giá 100.003 ₫ cộng phí ship 30.000 ₫ trả tổng 112.003 ₫. | Đạt |
| F33-03 | Form chặn mã trùng khác hoa thường, hạn kết thúc bằng mốc bắt đầu, mức giảm 101%, ngưỡng âm và mức trần hoặc giới hạn lượt bằng 0. SQLite giữ nguyên số bản ghi. | Đạt |
| F33-04 | Admin đổi mã, thời hạn và điều kiện, chuyển sang giảm cố định 12.000 ₫. ID voucher giữ nguyên. Service xem báo giá trả tổng mới 118.003 ₫. Đổi mã sang mã đã tồn tại bị chặn. | Đạt |
| F33-05 | Admin bỏ kích hoạt voucher. Danh sách hiện đúng “Đã tắt”, “Hết hạn” và “Chưa bắt đầu” cho các lịch tương ứng. Service xem báo giá từ chối mã đã tắt và mã hết hạn. | Đạt |
| F33-06 | Qua màn Admin, sửa mã và cấu hình của voucher đã dùng ở báo giá được xác nhận. Snapshot mã, tiền giảm, tổng báo giá và giao dịch 170.000 ₫ giữ nguyên. | Đạt |

Ảnh trên host thử có Identity. [Danh sách voucher](minh-chung-truong/gd5-17-f33/01-danh-sach-voucher.png) · [Form cấu hình mã, thời hạn, giảm giá và giới hạn lượt](minh-chung-truong/gd5-17-f33/02-cau-hinh-voucher.png).

**Ứng dụng chính:** Bản MVC local tại `http://127.0.0.1:5090` trả HTTP 200 cho trang chủ và HTTP 404 cho `/Admin/Vouchers` vì GD5-05 chưa cấu hình đăng nhập. Sau khi tích hợp GD5-05, chạy lại bằng tài khoản Admin của nhóm và Customer để nghiệm thu. Kiểm tra giữ lượt trong giao dịch tạo Payment thuộc lượt tích hợp GD5-09.

## GD5-06 — Giỏ hàng DB và gợi ý bổ trợ

**Ngày chạy:** 08/12/2026. `dotnet restore` thành công; build Release của ứng dụng chính đạt **0 lỗi**. Lượt build đầu đạt 0 cảnh báo; lượt restore/build cuối ghi **1 cảnh báo NU1900** vì môi trường không truy cập được NuGet để lấy dữ liệu lỗ hổng package, không phải lỗi biên dịch. Chạy `tests/IchigoPrinting.CartChecks` trên SQLite **in-memory** đã áp migration và host MVC thử có xác thực fixture riêng. **34/34 kiểm tra độc lập PASS.** DB nhóm, schema và migration không thay đổi. Đây không phải nghiệm thu đăng nhập GD5-05 hoặc upload GD5-04 trên ứng dụng chính.

| Ca theo Prompt 01 | Trạng thái | Bằng chứng thực tế / giới hạn |
|---|---|---|
| 01 Thêm quy cách hợp lệ | PASS | `CartService.AddAsync` tạo `CartItem` trên SQLite; HTTP POST hợp lệ trả redirect. |
| 02 Hiển thị giỏ | PASS | GET `/Cart` render dữ liệu DB của Customer A. |
| 03 Sửa số lượng | PASS | Service lưu Quantity mới và badge đổi theo. |
| 04 Xóa | PASS | Service xóa đúng dòng. |
| 05 Giỏ trống | PASS | Customer B thấy empty state qua HTTP. |
| 06 Badge | PASS | Tổng Quantity đổi sau thêm/sửa/xóa; HTML sau POST hiện số mới. |
| 07 Cùng quy cách, khác thiết kế | PASS | Hai CartItem riêng, metadata file và StorageKey riêng. |
| 08 Gợi ý bổ trợ | PASS | Slogan gợi ý Uchiwa/ảnh in theo slug thật; giá lấy server. |
| 09 Loại sản phẩm trong giỏ | PASS | Không có ProductId đang nằm trong giỏ ở danh sách gợi ý. |
| 10 Loại sản phẩm/quy cách tắt | PASS | Hai fixture không hoạt động bị loại; tắt quy cách sau đó biến mất khỏi gợi ý. |
| 11 Giá tính lại server | PASS | Giỏ hiển thị từ `ProductCatalog`; không có giá trong input thêm giỏ. |
| 12 Ưu đãi còn hiệu lực | PASS | Giá 100.000 → 80.000 ₫, hai sản phẩm tạm tính 160.000 ₫. |
| 13 Ưu đãi hết hạn | PASS | Uchiwa dùng lại giá gốc 90.000 ₫. |
| 14 Giá/trạng thái thay đổi | PASS | Đổi giá Uchiwa lên 95.000 ₫ và tắt quy cách làm gợi ý đổi theo DB. |
| 15 Sửa giá ở client | PASS | HTTP POST kèm `UnitPrice=1` bị bỏ qua; tổng vẫn lấy server. |
| 16 A không xem được giỏ B | PASS | Truy vấn theo UserId; B nhận empty state, guest nhận 401. |
| 17 Chặn sửa/xóa của người khác | PASS | Service trả NotFound; HTTP sửa bằng tài khoản B trả 404. |
| 18 CSRF | PASS | POST thiếu anti-forgery trả 400, không thêm dòng; token hợp lệ cho phép POST. |
| 19 Quantity/ProductOptionId sai | PASS | Số lượng 0, ID quy cách không tồn tại và quy cách tắt đều bị từ chối. |
| 20 Concurrency | PASS | Token cũ và ghi từ DbContext thứ hai đều bị trả Conflict. Chưa thử hai HTTP POST đồng thời trên ứng dụng chính. |
| 21 Quan hệ file | PASS | Xóa một dòng cascade metadata tạm của dòng đó; metadata/StorageKey dòng còn lại được giữ. Không có thao tác xóa file vật lý trong GD5-06. |

**BLOCKED tích hợp:** Action `Products.Details` chưa có nên gợi ý chưa thể mở chi tiết trên ứng dụng hiện tại; view không tạo link lỗi. GD5-04 chưa có upload thực tế; chỉ kiểm tra metadata fixture. GD5-05 chưa có đăng nhập trên ứng dụng chính; host thử dùng scheme riêng trong project kiểm tra. GD5-07 chưa triển khai nên nút tiếp tục gửi yêu cầu được vô hiệu hóa. Chưa chụp ảnh giao diện; không có ảnh minh chứng giả.

**Preview đã kiểm tra:** Chạy host thử với `--preview`, mở URL `test-login/test-a` bằng session trình duyệt thử được HTTP 200 và HTML có dòng giỏ cùng khối gợi ý. `GET /css/cart.css` trả HTTP 200. Sau kiểm tra đã dừng host preview. Chưa chụp ảnh màn hình.
## GD5-07 — Database extension và checkout (08/12/2026)

**Môi trường:** .NET 10 Release, SQLite **file riêng** trong thư mục tạm, nhiều DbContext/connection và host MVC thử với cookie Customer fixture. Không dùng DB nhóm. Lệnh: `dotnet run --project .\tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj -c Release -p:OutputPath=bin/CheckoutChecksRun4/ -p:CustomAfterMicrosoftCommonTargets= --no-restore`. Exit code **0**, **52/52** assertions độc lập PASS. Build ứng dụng chính bằng `dotnet build .\src\IchigoPrinting\IchigoPrinting.csproj -c Release --no-restore -p:OutputPath=bin/CheckoutFinalBuild/` đạt **0 lỗi, 0 cảnh báo**, exit code 0. Các assertions này gom nhiều tiêu chí bên dưới; không phải 52 ca nghiệm thu tích hợp. Không có ảnh màn hình giả.

| # | Tiêu chí Prompt 02 | Trạng thái | Minh chứng / giới hạn |
| --- | --- | --- | --- |
| 1 | Build Release | PASS | 0 lỗi, 0 cảnh báo, exit code 0. |
| 2 | Migration DB mới | PASS | SQLite file mới migrate latest. |
| 3 | Migration DB cũ | PASS | Nâng từ `AddProductOptionPromotions`. |
| 4 | Bảo toàn dữ liệu cũ | PASS | Order cũ còn nguyên; snapshot mới NULL. |
| 5 | Foreign key integrity | PASS | `PRAGMA foreign_key_check` sạch trên DB mới và DB nâng cấp. |
| 6 | EF model/migration | PASS | `HasPendingModelChanges()` false; không còn pending migration. |
| 7 | Checkout hợp lệ một Order | PASS | Đếm Order sau POST service và HTTP. |
| 8 | OrderItems | PASS | Dòng OrderItem được lưu cho CartItem fixture. |
| 9 | Revision V01 | PASS | `RevisionNumber=1`, trạng thái review Pending. |
| 10 | File và StorageKey | PASS | Metadata file hiện hành chuyển sang V01 cùng StorageKey. File vật lý chờ GD5-04. |
| 11 | OrderStatusHistory | PASS | Có bản ghi PendingReview ban đầu. |
| 12 | PendingReview | PASS | Order status đọc lại từ SQLite. |
| 13 | Giao hàng | PASS | Tên, điện thoại, địa chỉ được đọc lại. |
| 14 | Snapshot vùng/phí | PASS | Lưu mã vùng và 20.000 đồng từ ShippingFees fixture. |
| 15 | Snapshot ổn định | PASS | Sửa ShippingFees sau checkout, snapshot không đổi. |
| 16 | RequestedVoucherCode | PASS | Lưu DEMO10; voucher chỉ là đề nghị. |
| 17 | Không Quote | PASS | Đếm Quotes bằng 0. |
| 18 | Không Payment | PASS | Đếm Payments bằng 0. |
| 19 | Không tiêu hao voucher | PASS | Bản ghi voucher/usage giữ nguyên, không Quote. |
| 20 | Xóa đúng giỏ | PASS | Dòng checkout bị xóa; giỏ mới sau replay token cũ còn nguyên. |
| 21 | Badge sau checkout | PASS | CartService trả badge 0. |
| 22 | Giỏ rỗng | PASS | Service từ chối. |
| 23 | Thiếu giao hàng | PASS | Thiếu RecipientName bị từ chối. |
| 24 | Sai điện thoại | PASS | Validator từ chối. |
| 25 | Sai vùng | PASS | Vùng không tồn tại bị từ chối. |
| 26 | Quy cách ngừng hoạt động | PASS | Tắt option giữa GET/POST bị phát hiện và chặn. |
| 27 | Thiếu file bắt buộc | PASS | Thiếu mặt Front bị chặn. Mặt Back dùng cùng điều kiện code, chưa có fixture hai mặt riêng. |
| 28 | File sai chủ | PASS | `UploadedByUserId` khác Customer bị chặn. |
| 29 | Truy cập đơn khác chủ | PASS | Service trả null và HTTP Confirmation trả 404. |
| 30 | Không tin client | PASS | POST HTTP gửi thêm UserId/fee/status giả; DB dùng principal, ShippingFees và PendingReview. |
| 31 | CSRF | PASS | POST thiếu token HTTP 400; form có token. |
| 32 | Gửi lặp cùng token | PASS | Service trả Existing cùng Order. |
| 33 | Hai request đồng thời cùng token | PASS | Nhiều DbContext trên cùng SQLite file: chỉ một Order. |
| 34 | Hai token cùng giỏ | PASS | Một Created, request còn lại EmptyCart/CartChanged. |
| 35 | Refresh sau POST | PASS | Redirect Confirmation, refresh không tạo Order mới. |
| 36 | Giỏ đổi GET/POST | PASS | Đổi số lượng/giá phí trả CartChanged. |
| 37 | Lỗi giữa transaction | PASS | SQLite trigger ABORT giữa luồng, không còn Order dang dở. |
| 38 | Giữ file và giỏ khi rollback | PASS | Đọc lại CartItem/DesignFile sau rollback; retry thành công. |
| 39 | Xung đột OrderCode | PASS | SQLite trigger ép unique collision; service thử tối đa ba lần, trả Conflict, giữ nguyên giỏ/file và không tạo Order dở. Hai khách đồng thời nhận mã riêng. |
| 40 | Token cũ không xóa giỏ mới | PASS | Replay trả đơn cũ, CartItem mới còn nguyên. |

**Regression GD5-06:** Chạy lại đầy đủ `tests/IchigoPrinting.CartChecks` với `-p:OutputPath=bin/CartChecksPrompt02Final/`; exit code 0, **34/34 PASS**. Tiến trình CartChecks cũ PID 15732 được kiểm tra lúc bắt đầu; không dừng tiến trình và dùng output riêng để tránh khóa file. Các kiểm thử GD5-06 dùng SQLite in-memory, còn checkout/concurrency/migration dùng SQLite file.

**Nghiệm thu tích hợp:** BLOCKED bởi GD5-03/04/05/08/09 chưa ghép đầy đủ vào ứng dụng chính; đặc biệt đăng nhập Customer thật, upload và kiểm tra file vật lý, báo giá chính thức và thanh toán chưa được kiểm chứng end-to-end. UI checkout đã được HTTP test, nhưng chưa được người dùng duyệt trực quan trên trình duyệt. Chỉ coi đây là kiểm thử độc lập, chưa đánh dấu 100% F18 hoặc nghiệm thu toàn nhóm. Contract và lệnh preview ở [GD5-07-CHECKOUT.md](GD5-07-CHECKOUT.md).
## GD5-07 Prompt 02.1 — Preview fixture reset

**08/12/2026.** Chỉ sửa `tests/IchigoPrinting.CheckoutChecks/Program.cs`, không thay đổi schema, migration hay business logic production. Chạy CheckoutChecks với output riêng `bin/CheckoutFixturesCheck/`: exit code 0, **58/58 PASS**. Sáu assertion mới xác minh reset chỉ cho fixture Customer A, bốn tình huống giỏ và checkout lặp sau reset. SQLite file thử riêng; không dùng database nhóm. URL reset được kiểm tra HTTP và đọc lại CartItems/DesignFiles; scenario nhiều dòng có 3 CartItems, 4 DesignFiles, không có blocker. Xem [hướng dẫn preview](GD5-07-CHECKOUT.md#reset-giỏ-phục-vụ-review-uiux).
## Prompt 03 — Ichigo UI/UX, 08/12/2026

Build Release ứng dụng chính sau Cart/Checkout/Confirmation và resolver: **0 lỗi, 0 cảnh báo**. CartChecks **34/34 PASS** trên SQLite in-memory. CheckoutChecks **60/60 PASS** khi chạy thông thường, gồm baseline 58 và hai kiểm tra HTTP AJAX Cart. Chế độ `--preview` chạy thêm sáu kiểm tra địa chỉ có dấu, không dấu, Q1, Quận 7, Bình Chánh, ngoài phạm vi: **66/66 assertion trước khi host chờ review**, tất cả PASS. Các ca dùng SQLite file thử. Đây là kiểm thử độc lập, chưa phải nghiệm thu website tích hợp với GD5-03/04/05/08/09/17.

Chrome headless trên preview SQLite thử: hai lần tăng nhanh ở Cart đổi số lượng 2→4, badge 6→8, URL và `performance.timeOrigin` không đổi; có phản hồi thành công sau server. Đổi địa chỉ Checkout làm tổng cũ thành “Chưa xác định”, vùng thử B trả 30.000đ từ DB; browser gửi yêu cầu và Confirmation mở đúng OrderCode `ICH-20261208-010` với ba dòng từ Order. Cart, Checkout, Confirmation không tràn ngang ở 1920×1080, 1440×900, 1366×768, 1024×768, 768×1024, 390×844, 375×812, 320×568. Clipboard headless từ chối nên nhánh chọn mã để sao chép thủ công PASS; nhánh clipboard thành công NOT VERIFIED. Browser screenshot Cart 390px ở `docs/prompt03-evidence/cart-390.png`; không dùng ảnh giả cho Checkout/Confirmation. Zoom, thao tác touch, mất mạng và hai tab thực tế NOT VERIFIED. Server concurrency và ownership vẫn được test độc lập.

## Prompt 03.1 — Design Baseline V12, 08/12/2026

Release build ứng dụng trong CheckoutChecks: **0 lỗi, 0 cảnh báo**. CartChecks **34/34 PASS**. CheckoutChecks thông thường **65/65 PASS**; preview chạy thêm 13 assertion về danh mục 63 tỉnh, alias Quận 10, phân biệt Q1/Q10, địa chỉ thiếu/xung đột/ngoài phạm vi và phí fixture: **78/78 assertion PASS trước khi host chờ review**. Bốn assertion Cart mới kiểm tra một mặt, hai mặt, thiếu file, tên file dài, không lộ version/review trong UI nhưng metadata vẫn giữ. Invalid province bị server từ chối và giá trị đã nhập còn trên form. SQLite và output của host thử đều tách khỏi database production.

Chrome DevTools đo layout thực tại 1920×1080, 1440×900, 1366×768, 1024×768, 768×1024, 390×844, 375×812, 320×568 cho Cart/Checkout/Confirmation: **không tràn ngang**. Tìm `ho chi minh` không dấu rồi chọn bằng ArrowDown/Enter trả về `TP. Hồ Chí Minh`. Checkout thử Q1 trả **88.000đ từ server**, thiếu quận trả thông báo riêng và không hiện phí/tổng cũ. HTTP thật của preview với `571/28 Cach Mang Thang 8, Q10` trả `resolved`, `Quận 10`, `SECOND_TEST`, **30.000đ**. Confirmation đơn ngắn 1366×768 có CTA ở y=521–568 sau header; 1440×900 cũng trong viewport. Mobile 390×844 có CTA y=808–855, cuộn ngắn; 320×568 cuộn tự nhiên. Ảnh browser thật: [Cart desktop](prompt031-evidence/cart-1366.png), [Cart mobile](prompt031-evidence/cart-390.png), [selector tỉnh](prompt031-evidence/province-selector-390.png), [phí đã xác định](prompt031-evidence/checkout-resolved-1366.png), [thiếu quận](prompt031-evidence/checkout-missing-district-1366.png), [Confirmation desktop](prompt031-evidence/confirmation-1366.png), [Confirmation mobile](prompt031-evidence/confirmation-390.png).

Chưa xác minh trực quan bằng browser: tên file cực dài sau khi xuống dòng, lỗi mạng/retry, paste giá trị tỉnh tùy ý, touch thật, clipboard thành công, reduced-motion trên thiết bị, zoom và tích hợp module production. Kiểm thử HTTP/service và CSS không thay thế các mục browser này. Cấu hình 22 địa phương/alias cùng phí 88.000đ/30.000đ là **fixture preview**, chưa được nhóm duyệt làm chính sách production.

## Prompt 04 — Final testing & bug fixes (09/12/2026)

**Môi trường:** nhánh `feature/GD5-06-07`; .NET 10 Release, output riêng `Prompt04Cart`/`Prompt04Checkout`, SQLite file tạm riêng cho Checkout và SQLite in-memory cho Cart. Build của hai test project và project ứng dụng được tham chiếu: **0 lỗi, 0 cảnh báo**. Không dùng DB production. `CartChecks` **37/37 PASS**; `CheckoutChecks` thường **70/70 PASS**. Lượt `CheckoutChecks --preview` đạt tất cả **112 assertion trước lúc host chờ**; assertion kiểm tra FK cuối cùng chỉ chạy khi dừng host, nên không cộng nó vào con số preview đã thực thi. Các con số này là số assertion theo từng run, có phần trùng nhau và không phải số ca nghiệp vụ độc lập.

| Nhóm | Kết quả | Phạm vi và giới hạn |
| --- | --- | --- |
| Cart, giá, owner, design | PASS | Giá/ưu đãi tính ở server; dòng cùng option khác note/file độc lập; badge, xóa, stale token, quyền sở hữu và dữ liệu tắt được kiểm tra bằng service + HTTP. |
| Checkout và transaction | PASS | Tạo đúng Order, V01, DesignFiles/StorageKey, lịch sử trạng thái, snapshot phí; rollback bằng SQLite trigger giữ nguyên giỏ/file; retry, idempotency và mã đơn đồng thời được kiểm tra trên nhiều DbContext. |
| Security | PASS trên host thử | Anonymous/foreign owner, ID giả, fee/region giả, CSRF thiếu/sai, Razor encoding với tên file và note chứa HTML, giới hạn độ dài. Test login/reset chỉ nằm trong `tests/IchigoPrinting.CheckoutChecks`, không có trong `src/IchigoPrinting/Program.cs`. Identity production vẫn chờ ghép. |
| Shipping | PASS trên fixture | 22 địa phương cấu hình và alias, Q1 không khớp Q10/11/12, địa chỉ thiếu/xung đột, tỉnh ngoài phạm vi, fee tắt/thiếu, final POST tính lại vùng/phí, snapshot lịch sử giữ nguyên. Phí 88.000/30.000đ chỉ là fixture; production thiếu `Shipping:AddressRules` nên giữ fallback vùng thủ công. |
| Browser AJAX | PASS có giới hạn | Chrome headless: bấm cộng nhanh, mất mạng, khôi phục, response cập nhật giỏ bị mất sau khi server đã ghi, xóa dòng khi update đang chờ, link Checkout bị khóa/mở lại, địa chỉ đổi vô hiệu phí cũ, retry phí sau mất mạng, Q1 trả chậm không ghi đè Q10 mới. Không có full reload hoặc scroll jump ở luồng bấm cộng. |
| Browser UI/keyboard | PASS có giới hạn | Tên file 200 ký tự không gây tràn ngang; chọn tỉnh bằng ArrowDown/Enter; CDP touch emulation bấm cộng trong Cart tăng quantity 4→5 và badge 8→9. Confirmation có ảnh thật, CTA trong viewport 1366×768, danh sách dài mở rộng, reduced-motion CSS. Không tràn ngang ở 1920, 1440, 1366, 1024, 768, 390, 375, 320px trên Confirmation. Touch emulation không tương đương thiết bị thật. |
| Clipboard | PASS nhánh mô phỏng | Stub API thành công, từ chối và không có API: chỉ báo đã copy sau khi Promise thành công; hai trường hợp còn lại chọn mã để sao chép thủ công. Quyền clipboard thực trên OS chưa xác minh. |
| Console/Network | PASS có giới hạn | Ba lỗi ngắt mạng là chủ ý. Ba HTTP 404 khác do chính bài test dò Confirmation ID 3, 4, 8 không tồn tại để tìm đơn nhiều dòng; favicon đã tải từ logo có sẵn và không còn 404. Không ghi nhận exception ứng dụng ngoài các request test này. |

**Defect register:**

| ID | Mức | Tái hiện / nguyên nhân | Sửa và hồi quy | Trạng thái |
| --- | --- | --- | --- | --- |
| P04-01 | P1 | Khi Cart AJAX trả `canCheckout=false`, link vẫn điều hướng vì `aria-disabled` chỉ là thuộc tính hỗ trợ; khi server trả true, thuộc tính cũ cũng không bị gỡ. | `cart-ajax.js` chặn click link không hợp lệ và gỡ `aria-disabled` khi hợp lệ; `cart.css` thể hiện trạng thái khóa. Chrome kiểm tra click không đổi URL/timeOrigin rồi cập nhật lại để mở link. | PASS |
| P04-02 | P2 | Chrome tự gọi `/favicon.ico` và nhận 404 vì layout không khai báo icon. | `_Layout.cshtml` dùng `images/logo.png` sẵn có qua `asp-append-version`; Chrome run cuối không còn favicon 404. | PASS |

Ảnh Chrome thật trên fixture: [Cart link được mở lại](prompt04-evidence/cart-checkout-reenabled-1366.png), [Checkout phục hồi phí](prompt04-evidence/checkout-shipping-recovered-1366.png), [Confirmation 1366](prompt04-evidence/confirmation-1366.png). Fixture chứa dữ liệu tổng hợp. **NOT VERIFIED:** browser zoom 125/150/200%, touch thật, thao tác hai tab bằng browser, thay đổi giỏ khi Checkout đang mở bằng hai tab, quyền Clipboard thật, điều hướng bàn phím cho Search/Cart quantity/submit/copy/details ngoài selector tỉnh, cực trị tên sản phẩm/địa chỉ/số tiền trong browser, end-to-end với GD5-03/04/05/08/09/17. Server concurrency và shipping stale protection đã có assertion riêng; không đồng nhất chúng với test trình duyệt.

**Handover Prompt 05:** GD5-03 cần trang Details và form Add; GD5-04 cần file vật lý + chủ file; GD5-05 cần Customer principal thật; GD5-08 nhận PendingReview/V01/snapshot và tính Quote, GD5-09 chỉ thanh toán Quote đã xác nhận; GD5-17 kiểm tra voucher tại Quote. Nhóm phải duyệt mapping/phí production trước khi bật tự động. Checkout không tạo Quote/Payment hoặc tiêu hao voucher. Chưa commit/push/merge và chưa nghiệm thu tích hợp toàn hệ thống.

## Prompt 05 — cổng kiểm chứng bàn giao (09/12/2026)

Build Release của CartChecks và CheckoutChecks, gồm project ứng dụng được tham chiếu: **0 errors, 0 warnings**. Chạy lại CartChecks **37/37 PASS**; CheckoutChecks thường **70/70 PASS**. Chế độ test-only `--preview --preview-once` thực hiện mọi preview assertion, kết thúc host và chạy FK check cuối: **113/113 PASS**, exit code 0. Đây là một lượt preview, không cộng với 70 assertion của lượt thường vì trùng phạm vi. Database là SQLite tạm của harness, không phải production.

FK sau checkout: `PRAGMA foreign_key_check` trả rỗng. Các assertion xác minh đúng OrderItems, V01, DesignFiles/StorageKey, lịch sử trạng thái, rollback giữ giỏ/file và không có Quote/Payment/Voucher usage. Migration DB mới/cũ, Order lịch sử giữ snapshot NULL, `HasPendingModelChanges()` false và model/migration snapshot khớp. Không có bằng chứng upload file vật lý; chỉ metadata fixture. Không áp migration lên DB nhóm.

Chrome Prompt 04 đạt 29 điều kiện, gồm Cart touch emulation, xóa khi update đang chờ, shipping response sai thứ tự, clipboard stub, reduced-motion và 8 viewport. Prompt 05 kiểm thêm **hai tab Chrome thực** trên cùng Cart fixture: cả hai bắt đầu quantity 2, gửi tăng đồng thời; server lưu quantity 3, cả hai tab tự đồng bộ về 3 và tab conflict báo lỗi, không có double write. Checkout submit đang khóa khi thiếu quận, sau khi sửa thành Q10 phí 30.000đ nút mở lại. **NOT VERIFIED:** browser zoom 125/150/200%, touch trên thiết bị thật, quyền Clipboard OS thật và tích hợp production. Touch emulation không tương đương thiết bị thật. Source inspection cho thấy route `/test-login` và `/test-preview/reset` chỉ trong project `tests/`; production `Program.cs` không map chúng. `Shipping:AddressRules` không nằm trong appsettings production; fixture `LOCAL_TEST`/`SECOND_TEST` chỉ ở test harness. ERD PNG đã được xuất lại và đối chiếu ba cột Orders với DBML. Chi tiết contract, evidence index, traceability và lệnh chạy tại [GD5-06-07-HANDOVER.md](GD5-06-07-HANDOVER.md).
