# Kết quả kiểm thử MVC

## Đồng bộ hành trình khách hàng

Chạy ngày 08/12/2026 trên Release .NET 10, 0 lỗi và 0 cảnh báo. Ứng dụng chính tại `http://localhost:5105`, host thử có Identity tại `http://localhost:5106`, dữ liệu SQLite thử riêng.

| Hành trình | Kết quả kiểm tra |
| --- | --- |
| Trang chủ → Blog → photocard | Chrome đi từ `/preview` qua bài freebies tới bộ lọc `category=anh-in&keyword=photocard`, mở chi tiết Photocard Set MVC, so giá thẻ và giá chi tiết. Thêm vào giỏ giữ đúng mã quy cách. Mở lại giỏ từ đầu trang vẫn có sản phẩm. |
| Chi tiết → chọn quy cách → Chat | Trên host Identity, khách vãng lai chọn một quy cách của Fabric Slogan rồi gửi tin. Staff nhận qua SignalR và thấy đúng ngữ cảnh. SQLite giữ `ProductOptionId` cùng tên quy cách. Máy chủ trả 400 khi mã quy cách thuộc sản phẩm khác. |
| Giá, giỏ và điều hướng | Giá Fabric Slogan trên trang chủ, danh mục và chi tiết trước khi chọn trùng nhau. Chọn hai quy cách cho hai giá và hai dòng giỏ riêng. Mở lại từng dòng khôi phục lựa chọn. Dòng HTML cũ giữ số lượng khi chuyển sang quy cách MVC. Kiểm tra menu mobile, bốn biểu tượng mạng xã hội tĩnh và chuyển hướng các URL HTML sang MVC. |
| Xuất bản và migration | Trang chủ công khai ẩn Góc fandom khi chưa có bài. Host Production thử trên bản sao nội dung lấy đúng một bài nổi bật và hai bài mới nhất, bỏ slug trùng, trả 404 ở `/preview`. Migration chat trên bản sao SQLite giữ nguyên dữ liệu cũ của cả 30 bảng, gồm tin và ảnh, và không phát hiện lỗi khóa ngoại. |

[PNG trang chủ có Góc fandom](minh-chung-truong/hanh-trinh-khach/01-trang-chu-goc-fandom.png).

## Blog và ảnh đính kèm trong chat

Chạy ngày 08/12/2026. Build Release .NET 10 của ứng dụng và host Identity đều đạt 0 lỗi, 0 cảnh báo. Kiểm tra Chrome desktop và Chrome mô phỏng điện thoại ở chiều rộng 390 px.

| Phần | Môi trường | Kết quả thực tế |
| --- | --- | --- |
| Nhập Blog | CLI, bản local | SHA-256 của năm tệp Markdown khớp ZIP gốc. Nhập lại bỏ qua năm slug đã có. Lặp lại trên thư mục thử xác nhận bài đã sửa được giữ theo slug dù đổi tên tệp. |
| Xem trước | MVC chính cổng 5105 | `/Blog/preview` hiển thị đủ năm bài. Cả năm trang bài viết có đúng một H1, SEO title và description theo ZIP, ảnh bìa và hai ảnh thân bài tải được. Mục lục nhảy tới đề mục, các liên kết chéo mở được trong bản xem trước và các liên kết nguồn trong thân bài được giữ. Bốn bảng từ ZIP cuộn trong khung trên mobile, không làm tràn trang. |
| Bài nháp | MVC chính cổng 5105 và host kiểm tra Production cổng 5107 | Năm slug nháp dưới `/Blog/{slug}` và slug không tồn tại trả HTTP 404. Chế độ xem trước trả 404 ở Production và khi truy cập host name ngoài loopback trong Development. |
| Gửi ảnh hai chiều | Chrome với host có cookie Identity cổng 5106 | Khách gửi JPG, Staff mở hội thoại và trả PNG. Hai phía nhận cập nhật qua SignalR và đọc ảnh trong hội thoại. Tải lại vẫn mở được ảnh và thao tác bỏ ảnh trước khi gửi hoạt động. |
| Quyền và gửi lại | Host có Identity cổng 5106 | Chủ hội thoại mở ảnh được. Khách khác, phiên chưa có cookie và Customer ngoài hội thoại nhận 404 ở URL ảnh. Customer nhận 403 khi dùng URL ảnh của Staff. File giả JPG trả 400. Hai POST ảnh cùng mã trả cùng ID và SQLite chỉ lưu một ảnh. |
| Ảnh trên ứng dụng chính | MVC chính cổng 5105, HTTP | Khách vãng lai gửi và đọc JPG thành công. File hơn 5 MB trả 400. |
| Migration ảnh | Bản sao SQLite demo đã có lịch sử | `AddChatMessageImages` tạo bảng ảnh và giữ nguyên dữ liệu của 29 bảng ứng dụng có sẵn. `integrity_check` đạt và `foreign_key_check` không trả dòng lỗi. |

Chạy lại CHAT-01 đến CHAT-12 trên host Identity sau khi thêm ảnh. Cả 12 ca vẫn đạt.

## Chat live với nhân viên

Chạy ngày 08/12/2026 trên bản local từ `c8f8ed7`, Codex hỗ trợ Nguyễn Văn Trường. Build Release .NET 10 đạt **0 lỗi, 0 cảnh báo**.

### Host thử có Identity

Khách vào `http://localhost:5106/Products` và Staff vào `http://localhost:5106/Staff/ChatInbox`. Host dùng cùng mã chat MVC, SignalR và SQLite với ứng dụng chính, có thêm đăng nhập Identity demo. Chạy Chrome với phiên độc lập cho khách vãng lai, Customer và Staff. Kết quả **13/13 ca đạt**.

| Ca | Kết quả mong đợi | Kết quả thực tế |
| --- | --- | --- |
| CHAT-01 | Khách hỏi từ thẻ sản phẩm. Hộp thư nhận câu hỏi, ngữ cảnh và số chưa đọc. | Hộp thư xuất hiện hội thoại của khách vãng lai với ngữ cảnh Fabric Slogan và một tin chưa đọc. |
| CHAT-02 | Customer đăng nhập mở lại lịch sử. | Sau khi tải lại trang, tài khoản demo đọc đúng tin đã gửi. |
| CHAT-03 | Staff và khách thấy tin mới mà không tải lại. | Hộp thư thấy câu hỏi mới. Câu trả lời hiện ở phiên khách đang mở qua thông báo WebSocket. |
| CHAT-04 | Hai phiên khách được tách biệt. | Hai khách có hai hội thoại riêng và không nhận nội dung của nhau. |
| CHAT-05 | Customer bị chặn ở hộp thư Staff. | Truy cập trực tiếp trả HTTP 403. |
| CHAT-06 | Hai Staff nhận cùng lúc, hệ thống chỉ giao cho một người. | Một yêu cầu trả 200, yêu cầu còn lại trả 409. Hộp thư cập nhật người phụ trách cho cả hai. |
| CHAT-07 | Tải lại trang vẫn có lịch sử phiên khách. | Cả câu hỏi và phản hồi vẫn hiện. |
| CHAT-08 | Kết nối lại tải bù tin bỏ lỡ theo thứ tự. | Giả lập Chrome offline phía khách, gửi phản hồi từ Staff rồi bật mạng. Tin được tải bù theo thứ tự ID tăng dần. |
| CHAT-09 | Hai lần gửi cùng mã chỉ lưu một tin. | Hai yêu cầu đồng thời nhận cùng ID tin. SQLite lưu một dòng cho mã đó. |
| CHAT-10 | Khách nhắn thêm sau khi Staff giải quyết thì mở lại hội thoại. | Tin tiếp theo đưa hội thoại về hàng chờ nhận và cập nhật số chưa đọc. |
| CHAT-11 | Đăng nhập, đổi tài khoản và đăng xuất giữ lịch sử riêng. | Mỗi phiên chỉ mở lịch sử của danh tính hiện tại. Phiên vãng lai mới không thấy hội thoại lúc trước. |
| CHAT-12 | Ô nhập và các nút vẫn thao tác được khi khung nhìn mobile thu lại. | Chrome mô phỏng chiều rộng 390 px và vùng nhìn cao 460 px. Ô nhập, nút Gửi và nút Đóng đều thấy được, không bị thanh điều hướng che. |
| CHAT-13 | Khởi động lại, phiên cũ vẫn đọc lịch sử đã lưu. | Sau khi tiến trình host đổi, dùng lại cookie của phiên khách thử. `/chat/state` trả HTTP 200 cùng câu hỏi và phản hồi đã lưu. |

![Khách vãng lai hỏi về Fabric Slogan và nhận trả lời trên trang sản phẩm](minh-chung-truong/chat-live/01-khach-chat-live.png)

![Staff đang xử lý hội thoại Fabric Slogan trong hộp thư](minh-chung-truong/chat-live/02-hop-thu-staff.png)

![Khung chat mobile với ô nhập, nút gửi và nút đóng trong vùng nhìn mô phỏng](minh-chung-truong/chat-live/03-khach-chat-mobile.png)

### Ứng dụng MVC chính

- Tại `http://localhost:5105/`, `/Products` và các tài nguyên chat trả HTTP 200. Khách vãng lai gửi và đọc lại câu hỏi có ngữ cảnh sản phẩm trên SQLite. POST thiếu token trả 400, gửi từ danh tính phiên cũ trả 409, tin dài 1.001 ký tự trả 400. Trong ca giới hạn tần suất, 12 tin được lưu và tin thứ 13 trong cùng phút trả 429.
- Migration `AddLiveChat` chạy trên bản sao SQLite có dữ liệu. Đối chiếu nội dung đầy đủ của 27 bảng cũ trước và sau cho kết quả trùng nhau. Hai bảng chat mới được tạo, kiểm tra integrity đạt và không có lỗi khóa ngoại. EF xác nhận model khớp migration.
- Hộp thư Staff trên ứng dụng chính chờ cấu hình đăng nhập GD5-05. Mở chat trực tiếp từ trang chi tiết chờ GD5-03. Ca mobile dùng Chrome mô phỏng khung nhìn khi bàn phím mở.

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

## GD3-03 Customer và gửi yêu cầu đặt in

Ngày 10/12/2026, build Release .NET 10 đạt 0 lỗi và 0 cảnh báo. `node --check` đạt cho `checkout.js`, `checkout-success.js` và `catalog-journey.js`; `git diff --check` không báo lỗi nội dung.

Kiểm tra HTTP và luồng gửi chạy trên ứng dụng Release với một SQLite mới, riêng trong thư mục Temp; không dùng hoặc sửa cơ sở dữ liệu của người dùng. Tạo dữ liệu catalog và tài khoản Customer demo trong DB thử, đăng nhập qua cookie Identity và gửi file PNG hợp lệ.

| Ca kiểm tra | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| GD3-03-01 | `/`, `/Products`, `/Cart` và `/Account/Login` trả HTTP 200. | Đạt |
| GD3-03-02 | Khách chưa đăng nhập gọi `/Customer/Checkout` bị chuyển hướng đăng nhập (HTTP 302). | Đạt |
| GD3-03-03 | Customer gửi form có `ProductOptionId`, số lượng, địa chỉ và file; POST tạo đơn `PendingReview`, OrderItem, revision, lịch sử và metadata file trong SQLite. | Đạt |
| GD3-03-04 | Trang xác nhận và trang chi tiết của đúng Customer trả HTTP 200; chi tiết hiện tên file và trạng thái “Chờ kiểm tra”. | Đạt |
| GD3-03-05 | JavaScript được kiểm tra cú pháp bằng Node.js. | Đạt |
| GD3-03-06 | Đối chiếu trực quan, breakpoint mobile và lỗi console trên Chrome/Edge. Không có Chrome/Edge trong PATH của môi trường thực thi, nên chưa kiểm tra bằng trình duyệt. | Chưa kiểm tra |
| GD3-03-07 | File giả `.png` có nội dung không khớp bị từ chối; số đơn của Customer trên SQLite thử không tăng. Đường dẫn tĩnh tới thư mục file riêng trả HTTP 404. | Đạt |

Bộ ảnh mockup được task chỉ định không tồn tại trong checkout; người dùng đồng ý tiếp tục theo mô tả chữ. Kết quả này chưa xác nhận mức độ giống từng ảnh mockup.
## GD5-03 — Chi tiết sản phẩm và chọn quy cách

Ngày 10/12/2026, Codex chạy trên `feature/gd5-03-mvc-details` từ `fc87c61`, .NET SDK 10.0.203, Kestrel Development và Chrome headless 158.0.8127.108 qua Playwright. Workspace chưa có DB, nên tạo SQLite thử trong `src/IchigoPrinting/obj`, áp dụng migration hiện có, seed demo và thêm dữ liệu riêng cho các ca dưới đây.

| Ca | Trạng thái | Quan sát thực tế |
| --- | --- | --- |
| Restore và build | PASS | `dotnet restore` và `dotnet build` chạy thành công trong `src/IchigoPrinting`. Build có 0 cảnh báo và 0 lỗi. |
| Slug và trạng thái hiển thị | PASS | Fabric Slogan và Uchiwa Fan trả HTTP 200. Slug lạ, sản phẩm đã ẩn, sản phẩm hết quy cách hiện và danh mục đã ẩn trả HTTP 404. |
| ID quy cách trên `Details` | PASS | ID hợp lệ trả 200. ID thuộc sản phẩm khác, ID ẩn, ID không tồn tại, chữ, 0, giá trị rỗng và tham số lặp trả 404. |
| Chọn quy cách và giá | PASS | Chrome chỉ thấy hai quy cách Fabric đang hoạt động. Chọn quy cách ưu đãi hiển thị 90.000 ₫, giá gốc 120.000 ₫ và giảm 25%. Quy cách còn lại hiển thị 150.000 ₫ khi lịch cũ đã hết hạn và lịch sau chưa bắt đầu. Tải lại URL giữ lựa chọn. |
| Đánh giá và Razor encoding | PASS | Fabric hiển thị 4,0/5 từ hai đánh giá công khai, bỏ qua đánh giá ẩn. Chuỗi `<b>` trong nhận xét hiển thị dưới dạng văn bản. Uchiwa hiện trạng thái chưa có đánh giá. |
| Sản phẩm liên quan và blog | PASS | Fabric hiển thị đúng bốn thẻ cùng danh mục sau khi lọc sản phẩm đang xem, sản phẩm ẩn, sản phẩm chỉ có quy cách ẩn và sản phẩm ngoài danh mục. Thẻ đối chiếu hiển thị giá 150.000–155.000 ₫ từ các quy cách hoạt động. Uchiwa không có mục liên quan khi danh sách rỗng. Bài hướng dẫn vẫn hiển thị ở mục riêng khi dùng `preview=1`. |
| Responsive và bàn phím | PASS | 375, 768 và 1440 px có lần lượt 1, 2 và 4 cột thẻ, không cuộn ngang. Label gắn đúng trường. Tab đi qua quy cách, số lượng, nút thêm, nút chat và thẻ đầu. Sau khi thêm viền focus riêng cho hai trường, cả ba chiều rộng đều đạt khi chạy lại. |
| Số lượng và giỏ demo | PASS | 0, số âm, số thập phân, rỗng và vượt `int.MaxValue` bị chặn trước khi ghi `localStorage`. Thêm số lượng 2 vào giỏ giữ ID và giá quy cách. Mở lại dòng khôi phục quy cách. Dòng HTML cũ giữ số lượng 3 khi chuyển. Nút chat đọc được slug và ID quy cách đang chọn. |
| `dotnet test` | NOT TESTED | Repository chưa có project test .NET. |
| Ghi giỏ SQLite và checkout | NOT TESTED | Chờ ghép nút thêm trên `Details` với điểm ghi của `feature/GD5-06-07` và kiểm thử tích hợp. |
| Gửi đánh giá | NOT TESTED | Lượt này kiểm tra phần đọc và hiển thị của GD5-03. Luồng gửi thuộc GD5-16. |

## GD5-17 và GD5-05 trên ứng dụng chính

Ngày 10/12/2026, Nguyễn Văn Trường build và chạy ứng dụng chính tại máy local trên branch `feature/GD5-17-voucher`, dữ liệu demo seed sau khi áp migration. Văn Trường tự thao tác trên trình duyệt bằng tài khoản demo `@demo.ichigo.test` và tự chụp ảnh. Thông tin cá nhân trong ảnh đã được che.

**11/11 ca đạt.**

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái |
| --- | --- | --- | --- |
| GD5-17-UI01 | Báo giá ICH-DEMO-V001: Fabric Slogan 20 × 60 cm, SL 3, tiền hàng 360.000 ₫, phí giao 20.000 ₫. Áp ICHIGO10 giảm 30.000 ₫, tổng mới 350.000 ₫. | [03-gd5-17-ui01-ma-hop-le-giam-30000.png](minh-chung-truong/gd5-17/03-gd5-17-ui01-ma-hop-le-giam-30000.png) | Đạt |
| GD5-17-UI02 | Mã không có trong hệ thống bị từ chối với thông báo "Mã giảm giá không tồn tại". Tổng giữ nguyên. | [04-gd5-17-ui02-ma-khong-ton-tai.png](minh-chung-truong/gd5-17/04-gd5-17-ui02-ma-khong-ton-tai.png) | Đạt |
| GD5-17-UI03 | Mã ngoài thời hạn bị từ chối với thông báo "Mã giảm giá chưa bắt đầu hoặc đã hết hạn". | [05-gd5-17-ui03-ma-chua-bat-dau-hoac-het-han.png](minh-chung-truong/gd5-17/05-gd5-17-ui03-ma-chua-bat-dau-hoac-het-han.png) | Đạt |
| GD5-17-UI04 | Mã đã tắt bị từ chối với thông báo "Mã giảm giá đang tạm ngừng". | [06-gd5-17-ui04-ma-tam-ngung.png](minh-chung-truong/gd5-17/06-gd5-17-ui04-ma-tam-ngung.png) | Đạt |
| GD5-17-UI05 | Báo giá ICH-DEMO-V002 tiền hàng 150.000 ₫ dùng mã có ngưỡng tối thiểu cao hơn bị từ chối. Tổng giữ 170.000 ₫. | [07-gd5-17-ui05-chua-dat-tien-hang-toi-thieu.png](minh-chung-truong/gd5-17/07-gd5-17-ui05-chua-dat-tien-hang-toi-thieu.png) | Đạt |
| GD5-17-UI06 | Sau khi ICH-DEMO-V001 đã thanh toán với ICHIGO10, áp lại ICHIGO10 trên ICH-DEMO-V002 bị từ chối vì hết lượt mỗi khách. | [08-gd5-17-ui06-het-luot-moi-khach.png](minh-chung-truong/gd5-17/08-gd5-17-ui06-het-luot-moi-khach.png) | Đạt |
| GD5-17-UI07 | Gỡ mã trên báo giá nháp, tổng được tính lại về 170.000 ₫. | [09-gd5-17-ui07-go-ma-giam-gia.png](minh-chung-truong/gd5-17/09-gd5-17-ui07-go-ma-giam-gia.png) | Đạt |
| GD5-17-UI08 | Thanh toán mô phỏng ICH-DEMO-V001 thành công. Báo giá đã xác nhận giữ tiền giảm 30.000 ₫, giao dịch ghi đúng 350.000 ₫. | [10-gd5-17-ui08-thanh-toan-giu-tien-giam.png](minh-chung-truong/gd5-17/10-gd5-17-ui08-thanh-toan-giu-tien-giam.png) | Đạt |
| GD5-17-UI09 | Màn Admin hiện cột Lượt đã dùng: ICHIGO10 là 1 / 50, tối đa 1 lượt mỗi khách. | [11-gd5-17-ui09-admin-cot-luot-da-dung.png](minh-chung-truong/gd5-17/11-gd5-17-ui09-admin-cot-luot-da-dung.png) | Đạt |
| GD5-05-TC01 | Đăng ký tài khoản khách mới, hệ thống gán role Customer và chuyển vào Đơn hàng của tôi với thông báo đăng ký thành công. | [01-gd5-05-tc01-dang-ky-khach-vao-don-hang.png](minh-chung-truong/gd5-05/01-gd5-05-tc01-dang-ky-khach-vao-don-hang.png) | Đạt |
| GD5-05-TC02 | Đăng nhập tài khoản Staff demo, hệ thống chuyển vào Hộp thư nhân viên. | [02-gd5-05-tc02-dang-nhap-staff-vao-hop-thu.png](minh-chung-truong/gd5-05/02-gd5-05-tc02-dang-nhap-staff-vao-hop-thu.png) | Đạt |

Phần nhập mã ở giỏ hoặc checkout chưa kiểm thử, chờ GD5-07 merge.

## GD5-15 và giao diện theo mockup

Ngày 10/12/2026, chạy ứng dụng chính tại máy local trên branch `feature/ui-mockup-gd5-15`, đối chiếu với mockup Figma GD3-03, GD3-04 và bảng component CSS. Thông tin cá nhân trong ảnh đã được che.

**16/16 ca đạt.**

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái |
| --- | --- | --- | --- |
| GD5-15-TC01 | Tài khoản Demo Customer hiện đơn gần nhất ICH-DEMO-V002 với tiến trình 7 bước, nút liên hệ về đơn và sản phẩm đã mua. | [01-gd5-15-tc01-tong-quan-tai-khoan.png](minh-chung-truong/gd5-15/01-gd5-15-tc01-tong-quan-tai-khoan.png) | Đạt |
| GD5-15-TC02 | Tài khoản khách thứ hai chỉ thấy sản phẩm mình đã xem, không lẫn lịch sử của tài khoản khác. | [02-gd5-15-tc02-lich-su-xem-tai-khoan-thu-hai.png](minh-chung-truong/gd5-15/02-gd5-15-tc02-lich-su-xem-tai-khoan-thu-hai.png) | Đạt |
| GD5-15-TC03 | Số điện thoại sai định dạng bị chặn với thông báo yêu cầu 10 chữ số, bắt đầu bằng 0 hoặc +84. | [03-gd5-15-tc03-chan-so-dien-thoai-sai.png](minh-chung-truong/gd5-15/03-gd5-15-tc03-chan-so-dien-thoai-sai.png) | Đạt |
| GD5-15-TC04 | Đổi sang email đã thuộc tài khoản khác bị chặn. | [04-gd5-15-tc04-doi-email-trung.png](minh-chung-truong/gd5-15/04-gd5-15-tc04-doi-email-trung.png) | Đạt |
| GD5-15-TC05 | Nhập sai mật khẩu hiện tại khi đổi email bị chặn. | [05-gd5-15-tc05-doi-email-sai-mat-khau.png](minh-chung-truong/gd5-15/05-gd5-15-tc05-doi-email-sai-mat-khau.png) | Đạt |
| GD5-15-TC06 | Đổi email thành công, đăng nhập lại bằng email mới được trình duyệt ghi nhận. | [06-gd5-15-tc06-dang-nhap-bang-email-moi.png](minh-chung-truong/gd5-15/06-gd5-15-tc06-dang-nhap-bang-email-moi.png) | Đạt |
| GD-TC01 | Hero trang chủ với 3 điểm cam kết: báo giá rõ ràng, duyệt mockup, in tại Hàn Quốc. | [01-gd-tc01-trang-chu-hero.png](minh-chung-truong/giao-dien-mockup/01-gd-tc01-trang-chu-hero.png) | Đạt |
| GD-TC02 | Lưới danh mục trang chủ có ảnh và đúng thứ tự ô. | [02-gd-tc02-trang-chu-danh-muc.png](minh-chung-truong/giao-dien-mockup/02-gd-tc02-trang-chu-danh-muc.png) | Đạt |
| GD-TC03 | Toàn trang chủ trên máy tính, đủ 8 khối. | [03-gd-tc03-trang-chu-toan-trang-desktop.png](minh-chung-truong/giao-dien-mockup/03-gd-tc03-trang-chu-toan-trang-desktop.png) | Đạt |
| GD-TC04 | Toàn trang chủ trên điện thoại, các khối xếp một cột. | [04-gd-tc04-trang-chu-toan-trang-dien-thoai.png](minh-chung-truong/giao-dien-mockup/04-gd-tc04-trang-chu-toan-trang-dien-thoai.png) | Đạt |
| GD-TC05 | Trang đăng nhập 2 cột theo mockup. | [05-gd-tc05-dang-nhap.png](minh-chung-truong/giao-dien-mockup/05-gd-tc05-dang-nhap.png) | Đạt |
| GD-TC06 | Trang đăng ký 2 cột theo mockup. | [06-gd-tc06-dang-ky.png](minh-chung-truong/giao-dien-mockup/06-gd-tc06-dang-ky.png) | Đạt |
| GD-TC07 | Admin sản phẩm có thẻ thống kê, bộ lọc và công tắc ẩn hiện. | [07-gd-tc07-admin-san-pham.png](minh-chung-truong/giao-dien-mockup/07-gd-tc07-admin-san-pham.png) | Đạt |
| GD-TC08 | Admin sửa sản phẩm có ảnh, trạng thái và bảng quy cách. | [08-gd-tc08-admin-sua-san-pham.png](minh-chung-truong/giao-dien-mockup/08-gd-tc08-admin-sua-san-pham.png) | Đạt |
| GD-TC09 | Admin danh mục có thẻ thống kê, danh sách và form thêm. | [09-gd-tc09-admin-danh-muc.png](minh-chung-truong/giao-dien-mockup/09-gd-tc09-admin-danh-muc.png) | Đạt |
| GD-TC10 | Admin voucher theo khung mới, có chip trạng thái. | [10-gd-tc10-admin-voucher.png](minh-chung-truong/giao-dien-mockup/10-gd-tc10-admin-voucher.png) | Đạt |
