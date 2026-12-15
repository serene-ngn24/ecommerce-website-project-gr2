# Kết quả kiểm thử MVC

## Trách nhiệm kiểm thử và nghiệm thu

**Nguyễn Văn Trường** là PIC kiểm thử tích hợp, quyết định chạy lại và xác nhận các thay đổi đủ điều kiện bàn giao trong phạm vi phụ trách. Kết quả dưới đây được giữ theo thời điểm, nhánh và môi trường đã chạy. Những ca do công cụ thực thi được ghi riêng với thao tác trực tiếp của Văn Trường.

| Phạm vi | PIC và trách nhiệm | Căn cứ đối chiếu |
|---|---|---|
| Catalog, quản trị, đánh giá, voucher, chat | Văn Trường rà soát quy tắc, kiểm tra kết quả có Codex hỗ trợ và chọn ca cần chạy lại trên bản tích hợp. | Kết quả HTTP, SQLite, trình duyệt và host Identity ngày 08/12 |
| GD5-17 và phần đăng nhập GD5-05 | Văn Trường trực tiếp build, thao tác và chụp minh chứng. | [11 ca trên ứng dụng chính](#gd5-17-và-gd5-05-trên-ứng-dụng-chính) |
| GD5-15 | Văn Trường kiểm thử tài khoản và giao diện trên máy tính, điện thoại. | [16 ca theo mockup](#gd5-15-và-giao-diện-theo-mockup) |
| GD5-03, GD5-06 và GD5-07 | Duy Anh phụ trách chi tiết, Vĩnh Trí phụ trách giỏ và checkout. Văn Trường kiểm tra tích hợp giữa quy cách, file và đơn hàng. | Các đợt kiểm tra từng mô-đun và các lượt tích hợp ngày 11/12 |
| GD5-04 | Văn Trường chọn nền mã, duyệt kịch bản và trực tiếp chạy TC-048 đến TC-054. Claude chạy lại TC-054 và kiểm tra TC-057 đến TC-059 dưới sự rà soát của Văn Trường. | [Kết quả và các bước còn mở ngày 12/12](#gd5-04) |
| GD5-20, GD5-17 và GD5-10 | Văn Trường chốt phạm vi, duyệt kịch bản mới, xử lý lỗi cơ sở dữ liệu thử và rà soát kết quả. Claude thực thi 9 ca mới và 4 ca kiểm tra lại. | [Kết quả ngày 13/12](#truong-1312) |

**Cách đọc kết quả.** Mã ca theo từng mô-đun và số phép kiểm tra tự động có thể trùng phạm vi giữa các đợt. Không cộng các số này thành tỷ lệ đạt của 74 ca trong [kế hoạch GĐ6](TEST_PLAN.md). Văn Trường đối chiếu phiên bản và bằng chứng trước khi trực tiếp commit, push nhánh phụ trách. Minh Phát tổng hợp kết quả chung.

## Đồng bộ hành trình khách hàng

**PIC rà soát** | Nguyễn Văn Trường<br>
 Đối chiếu mã quy cách và giá từ trang danh sách đến giỏ và chat.

Chạy ngày 08/12/2026 trên Release .NET 10, 0 lỗi và 0 cảnh báo. Ứng dụng chính tại `http://localhost:5105`, host thử có Identity tại `http://localhost:5106`, dữ liệu SQLite thử riêng.

| Hành trình | Kết quả kiểm tra |
| --- | --- |
| Trang chủ → Blog → photocard | Chrome đi từ `/preview` qua bài freebies tới bộ lọc `category=anh-in&keyword=photocard`, mở chi tiết Photocard Set MVC, so giá thẻ và giá chi tiết. Thêm vào giỏ giữ đúng mã quy cách. Mở lại giỏ từ đầu trang vẫn có sản phẩm. |
| Chi tiết → chọn quy cách → Chat | Trên host Identity, khách vãng lai chọn một quy cách của Fabric Slogan rồi gửi tin. Staff nhận qua SignalR và thấy đúng ngữ cảnh. SQLite giữ `ProductOptionId` cùng tên quy cách. Máy chủ trả 400 khi mã quy cách thuộc sản phẩm khác. |
| Giá, giỏ và điều hướng | Giá Fabric Slogan trên trang chủ, danh mục và chi tiết trước khi chọn trùng nhau. Chọn hai quy cách cho hai giá và hai dòng giỏ riêng. Mở lại từng dòng khôi phục lựa chọn. Dòng HTML cũ giữ số lượng khi chuyển sang quy cách MVC. Kiểm tra menu mobile, bốn biểu tượng mạng xã hội tĩnh và chuyển hướng các URL HTML sang MVC. |
| Xuất bản và migration | Trang chủ công khai ẩn Góc fandom khi chưa có bài. Host Production thử trên bản sao nội dung lấy đúng một bài nổi bật và hai bài mới nhất, bỏ slug trùng, trả 404 ở `/preview`. Migration chat trên bản sao SQLite giữ nguyên dữ liệu cũ của cả 30 bảng, gồm tin và ảnh, và không phát hiện lỗi khóa ngoại. |

[PNG trang chủ có Góc fandom](evidence/minh-chung-truong/hanh-trinh-khach/01-trang-chu-goc-fandom.png).

## Blog và ảnh đính kèm trong chat

**PIC rà soát** | Nguyễn Văn Trường<br>
 Kiểm tra điều kiện xuất bản, khả năng xem bản nháp và quyền đọc ảnh đính kèm.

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

**PIC rà soát** | Nguyễn Văn Trường<br>
 Kiểm tra quyền đọc hội thoại, xử lý nhận trùng và phân biệt kết quả giữa hai host.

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

![Khách vãng lai hỏi về Fabric Slogan và nhận trả lời trên trang sản phẩm](evidence/minh-chung-truong/chat-live/01-khach-chat-live.png)

![Staff đang xử lý hội thoại Fabric Slogan trong hộp thư](evidence/minh-chung-truong/chat-live/02-hop-thu-staff.png)

![Khung chat mobile với ô nhập, nút gửi và nút đóng trong vùng nhìn mô phỏng](evidence/minh-chung-truong/chat-live/03-khach-chat-mobile.png)

### Ứng dụng MVC chính

- Tại `http://localhost:5105/`, `/Products` và các tài nguyên chat trả HTTP 200. Khách vãng lai gửi và đọc lại câu hỏi có ngữ cảnh sản phẩm trên SQLite. POST thiếu token trả 400, gửi từ danh tính phiên cũ trả 409, tin dài 1.001 ký tự trả 400. Trong ca giới hạn tần suất, 12 tin được lưu và tin thứ 13 trong cùng phút trả 429.
- Migration `AddLiveChat` chạy trên bản sao SQLite có dữ liệu. Đối chiếu nội dung đầy đủ của 27 bảng cũ trước và sau cho kết quả trùng nhau. Hai bảng chat mới được tạo, kiểm tra integrity đạt và không có lỗi khóa ngoại. EF xác nhận model khớp migration.
- Hộp thư Staff trên ứng dụng chính chờ cấu hình đăng nhập GD5-05. Mở chat trực tiếp từ trang chi tiết chờ GD5-03. Ca mobile dùng Chrome mô phỏng khung nhìn khi bàn phím mở.

## GD5-01 — Trang chủ và danh sách sản phẩm

**Ngày chạy:** 08/12/2026. **PIC kiểm thử:** Nguyễn Văn Trường. **Công cụ hỗ trợ:** Codex. **Phiên bản:** bản local GD4-02 và phần giá tham khảo GD5-01, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5076` và SQLite thử riêng. Kiểm tra bằng yêu cầu HTTP trực tiếp và đối chiếu nội dung HTML trả về.

| Mã ca | Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| GD5-01-TC01 | Hai quy cách đang hoạt động của Custom Printed Slogan cùng giá 120.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị một giá tham khảo **120.000 ₫** trên thẻ. | Đạt |
| GD5-01-TC02 | Hai quy cách đang hoạt động của Uchiwa Fan có giá 85.000 ₫ và 150.000 ₫, quy cách đã tắt có giá 45.000 ₫. | `/` và `/Products` đều trả HTTP 200. Cả hai hiển thị **85.000 ₫ – 150.000 ₫** trên thẻ. Quy cách đã tắt không làm thay đổi khoảng giá. | Đạt |

Kiểm tra bổ sung qua HTTP cho thấy trang chủ hiển thị 4 sản phẩm `IsFeatured`, `/Products` hiển thị 8 sản phẩm mẫu và `?category=quat` chỉ hiển thị Uchiwa Fan. Danh mục không có kết quả hiển thị thông báo rỗng. Khi tắt toàn bộ quy cách của một sản phẩm trong DB thử, sản phẩm đó vắng mặt ở cả hai trang. Fabric Slogan hiển thị **120.000 ₫ – 180.000 ₫** từ ba quy cách đã seed. Các giá trị thử được khôi phục sau kiểm tra.

### Minh chứng hiển thị ưu đãi

Ngày 08/12/2026, chụp PNG trên Chrome và MVC local dùng bản sao SQLite có ưu đãi 20% đang hiệu lực. Cả hai trang đều hiển thị giá gốc gạch ngang, giá hiện hành và tỷ lệ giảm. Fabric Slogan hiển thị khoảng **96.000 – 144.000 ₫**. Custom Printed Slogan hiển thị một giá **120.000 ₫**.

![Trang chủ MVC hiển thị giá ưu đãi trong mục Sản phẩm nổi bật](evidence/minh-chung-truong/gd5-01/01-trang-chu-co-uu-dai.png)

![Danh sách sản phẩm MVC hiển thị các thẻ có giá ưu đãi](evidence/minh-chung-truong/gd5-01/02-danh-sach-co-uu-dai.png)

## GD5-02 — Tìm kiếm, lọc và sắp xếp

**Ngày chạy:** 08/12/2026. **PIC kiểm thử:** Nguyễn Văn Trường. **Công cụ hỗ trợ:** Codex. **Phiên bản:** bản local GD5-02, build Release trên .NET 10. **Môi trường:** Kestrel tại `http://127.0.0.1:5077` với SQLite thử riêng. Kiểm tra phản hồi HTML qua HTTP.

| Mã ca | Quan sát thực tế | Trạng thái |
| --- | --- | --- |
| GD5-02-TC01 | Mặc định và sau Đặt lại đều có 8 sản phẩm, trang chủ vẫn có 4. Từ khóa ` ACRYLIC ` và danh mục Mica trả đúng hai sản phẩm theo cả hai chiều. Lọc Ảnh in sắp Postcard trước Photocard. | Đạt |
| GD5-02-TC02 | Khoảng 50.000–100.000 ₫ trả Postcard, Photocard, Keychain, Uchiwa; hai biên 75.000 ₫ chỉ trả Keychain; khoảng 0–45.000 ₫ chỉ trả Badge. | Đạt |
| GD5-02-TC03 | Kết hợp đủ năm thuộc tính lọc trả đúng Fabric. Tổ hợp khớp trên các quy cách khác nhau trả danh sách rỗng. Khi lọc Slogan từ 150.000 ₫ và sắp giảm, Custom Printed Slogan đứng trước Fabric. Thẻ Fabric giữ khoảng 120.000–180.000 ₫. | Đạt |
| GD5-02-TC04 | Các giá sai và số mặt in 3 đều bị báo lỗi. Khoảng giá đảo biên đánh dấu cả hai ô. Các phản hồi lỗi đều không có thẻ sản phẩm. | Đạt |
| GD5-02-TC05 | Từ khóa `xyz` với danh mục Quạt trả 0 / 8 kèm thông báo rỗng. | Đạt |
| GD5-02-TC06 | Tên thử `ẢNH MẪU [DEMO]` khớp từ khóa chữ thường cùng dấu và ngoặc. Hai từ khóa không dấu hoặc khác ngoặc không khớp. Tên được khôi phục sau kiểm tra. | Đạt |
| GD5-02-TC07 | Tắt quy cách 30 × 70 cm làm quy cách đó vắng khỏi bộ lọc và kết quả. Thẻ Fabric hiển thị 120.000–150.000 ₫. Quy cách được bật lại sau kiểm tra. | Đạt |

Minh chứng Chrome trên bản MVC thử riêng. [Lọc kết hợp theo năm thuộc tính](evidence/minh-chung-truong/gd5-02/01-loc-ket-hop.png) · [Khoảng giá không hợp lệ](evidence/minh-chung-truong/gd5-02/02-khoang-gia-khong-hop-le.png).

## GD5-16 — Hiển thị đánh giá sản phẩm

**PIC rà soát** | Nguyễn Văn Trường<br>
 Kiểm tra danh sách công khai và giao diện khi sản phẩm chưa có đánh giá.

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường chạy bản Release đã stage trên host MVC thử, dùng component và view của dự án với SQLite riêng.

| Dữ liệu thử | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| Custom Printed Slogan chưa có đánh giá. | HTTP 200, hiện “Chưa có đánh giá.” | Đạt |
| Fabric Slogan có hai đánh giá công khai (5 và 3 sao) và một đánh giá ẩn. Uchiwa Fan có đánh giá riêng. | HTTP 200, hiện “4,0 / 5 từ 2 đánh giá” và đúng hai đánh giá công khai. Đánh giá ẩn và đánh giá của Uchiwa Fan vắng mặt. Nội dung có thẻ HTML được hiển thị dưới dạng văn bản. | Đạt |

## GD5-16 — Gửi đánh giá sản phẩm

**PIC rà soát** | Nguyễn Văn Trường<br>
 Kiểm tra điều kiện gửi, quyền của người mua và kết quả gửi trùng.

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

**Ngày chạy:** 08/12/2026. **PIC kiểm thử:** Nguyễn Văn Trường. **Công cụ hỗ trợ:** Codex. **Môi trường:** bản Release local, SQLite và thư mục ảnh thử riêng. Dùng controller và Razor của khu vực Admin trong host MVC thử có cookie Identity và tài khoản seed. Đối chiếu các thay đổi qua HTTP trên ứng dụng chính cùng DB. Việc đăng nhập qua giao diện GD5-05 thuộc đợt nghiệm thu sau khi ghép.

**Tổng kết:** 6/6 ca đạt trên host thử có Identity. Sau khi GD5-05 được tích hợp, chạy lại trên ứng dụng chính với tài khoản Admin của nhóm và tài khoản Customer trước khi chốt nghiệm thu.

| Mã ca | Quan sát thực tế | Trạng thái |
| --- | --- | --- |
| GD5-10-TC01 | Ứng dụng chính chưa có scheme đăng nhập nên `/Admin/Products` trả 404. Host thử trả 401 cho khách, 403 cho Customer và 200 cho Admin. POST của Admin thiếu anti-forgery token trả 400. | Đạt trên môi trường thử |
| GD5-10-TC02 | Đã thêm, sửa danh mục và tạo sản phẩm với ảnh JPG. Đã thay tên và ảnh PNG. File HTML dùng đuôi `.jpg` bị từ chối. Ảnh phía khách trả HTTP 200 với MIME ảnh và `nosniff`. | Đạt |
| GD5-10-TC03 | Lưu được giá tham khảo. Tổ hợp khác cách viết hoa hoặc khoảng trắng nhưng trùng thông số bị chặn. Giá âm bị chặn. Gửi ID quy cách của sản phẩm khác trả 404. | Đạt |
| GD5-10-TC04 | Bật/tắt sản phẩm, danh mục hoặc quy cách cuối làm thay đổi danh sách phía khách. Sản phẩm đánh dấu nổi bật xuất hiện trên trang chủ khi đủ điều kiện hiển thị. | Đạt |
| GD5-10-TC05 | Máy chủ giữ danh mục còn một sản phẩm đã ẩn và báo cần chuyển sản phẩm sang danh mục khác. Danh mục rỗng được xóa. | Đạt |
| GD5-10-TC06 | Chặn sửa kích thước của quy cách đã có dòng đơn. Giá tham khảo mới 127.000 ₫ hiện phía khách và giá snapshot của dòng đơn vẫn là 91.000 ₫. | Đạt |

Minh chứng trên host MVC thử có Identity. [Danh sách sản phẩm](evidence/minh-chung-truong/gd5-10/01-danh-sach-san-pham.png) · [Ảnh và quy cách sản phẩm](evidence/minh-chung-truong/gd5-10/02-thong-tin-va-quy-cach.png) · [Danh mục còn sản phẩm](evidence/minh-chung-truong/gd5-10/03-danh-muc-con-san-pham.png).

## GD5-17 và GD5-01 — Giá ưu đãi theo quy cách

**PIC rà soát** | Nguyễn Văn Trường<br>
 Đối chiếu mốc hiệu lực, giá gốc, mức giảm và quy cách hiển thị.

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

**PIC rà soát** | Nguyễn Văn Trường<br>
 Kiểm tra số tiền được giảm, thời hạn và điều kiện áp mã trên báo giá.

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

Ảnh từ trang demo local gọi `QuoteVouchers.PreviewAsync` trên báo giá nháp thử. Tiền hàng 250.000 ₫ và phí vận chuyển 30.000 ₫ giữ nguyên ở cả hai lần xem. [Mã DEMO10 hợp lệ, giảm 20.000 ₫ và tổng 260.000 ₫](evidence/minh-chung-truong/gd5-17/01-xem-truoc-voucher-hop-le.png) · [Mã DEMOHETHAN bị từ chối và tổng giữ 280.000 ₫](evidence/minh-chung-truong/gd5-17/02-voucher-het-han.png).

Chưa có luồng tạo Payment trên `main`. Kiểm tra giới hạn toàn hệ thống, giới hạn từng khách và giữ lượt trong giao dịch tạo Payment sẽ chạy khi tích hợp GD5-09. Luồng áp mã trên giao diện báo giá và màn Admin vẫn chờ nghiệm thu.

## GD5-17 F33 — Quản trị voucher

**PIC rà soát** | Nguyễn Văn Trường<br>
 Đối chiếu quyền Admin và điều kiện lưu mã giảm giá.

Ngày 08/12/2026, Codex hỗ trợ Nguyễn Văn Trường build Release trên .NET 10 với 0 lỗi và 0 cảnh báo. **6/6 ca đạt trên host MVC thử có Identity.** Host tái dùng thiết lập thử GD5-10, chạy controller và Razor thật tại `http://127.0.0.1:5089`, dùng hai tài khoản Admin và Customer trên bản sao SQLite.

| Mã ca | Kết quả thực tế | Trạng thái |
| --- | --- | --- |
| F33-01 | Admin mở được màn voucher từ menu Admin. Cả năm đường dẫn danh sách, thêm, sửa và hai POST lưu trả HTTP 401 với khách chưa đăng nhập và HTTP 403 với Customer. POST của Admin thiếu anti-forgery trả HTTP 400. | Đạt |
| F33-02 | Admin tạo voucher 25%, trần 18.000 ₫, tiền hàng tối thiểu 100.000 ₫, 7 lượt toàn hệ thống và 2 lượt mỗi khách. Mã được chuẩn hóa. Thời hạn UTC, trạng thái và cờ công khai đọc lại đúng trên form và SQLite. Service xem báo giá 100.003 ₫ cộng phí ship 30.000 ₫ trả tổng 112.003 ₫. | Đạt |
| F33-03 | Form chặn mã trùng khác hoa thường, hạn kết thúc bằng mốc bắt đầu, mức giảm 101%, ngưỡng âm và mức trần hoặc giới hạn lượt bằng 0. SQLite giữ nguyên số bản ghi. | Đạt |
| F33-04 | Admin đổi mã, thời hạn và điều kiện, chuyển sang giảm cố định 12.000 ₫. ID voucher giữ nguyên. Service xem báo giá trả tổng mới 118.003 ₫. Đổi mã sang mã đã tồn tại bị chặn. | Đạt |
| F33-05 | Admin bỏ kích hoạt voucher. Danh sách hiện đúng “Đã tắt”, “Hết hạn” và “Chưa bắt đầu” cho các lịch tương ứng. Service xem báo giá từ chối mã đã tắt và mã hết hạn. | Đạt |
| F33-06 | Qua màn Admin, sửa mã và cấu hình của voucher đã dùng ở báo giá được xác nhận. Snapshot mã, tiền giảm, tổng báo giá và giao dịch 170.000 ₫ giữ nguyên. | Đạt |

Ảnh trên host thử có Identity. [Danh sách voucher](evidence/minh-chung-truong/gd5-17-f33/01-danh-sach-voucher.png) · [Form cấu hình mã, thời hạn, giảm giá và giới hạn lượt](evidence/minh-chung-truong/gd5-17-f33/02-cau-hinh-voucher.png).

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

**PIC rà soát** | Nguyễn Văn Trường<br>
 Đối chiếu lượt dùng voucher, thao tác áp và gỡ mã cùng chuyển hướng sau đăng nhập.

Ngày 10/12/2026, Nguyễn Văn Trường build và chạy ứng dụng chính tại máy local trên branch `feature/GD5-17-voucher`, dữ liệu demo seed sau khi áp migration. Văn Trường tự thao tác trên trình duyệt bằng tài khoản demo `@demo.ichigo.test` và tự chụp ảnh. Thông tin cá nhân trong ảnh đã được che.

**11/11 ca đạt.**

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái |
| --- | --- | --- | --- |
| GD5-17-UI01 | Báo giá ICH-DEMO-V001: Fabric Slogan 20 × 60 cm, SL 3, tiền hàng 360.000 ₫, phí giao 20.000 ₫. Áp ICHIGO10 giảm 30.000 ₫, tổng mới 350.000 ₫. | [03-gd5-17-ui01-ma-hop-le-giam-30000.png](evidence/minh-chung-truong/gd5-17/03-gd5-17-ui01-ma-hop-le-giam-30000.png) | Đạt |
| GD5-17-UI02 | Mã không có trong hệ thống bị từ chối với thông báo "Mã giảm giá không tồn tại". Tổng giữ nguyên. | [04-gd5-17-ui02-ma-khong-ton-tai.png](evidence/minh-chung-truong/gd5-17/04-gd5-17-ui02-ma-khong-ton-tai.png) | Đạt |
| GD5-17-UI03 | Mã ngoài thời hạn bị từ chối với thông báo "Mã giảm giá chưa bắt đầu hoặc đã hết hạn". | [05-gd5-17-ui03-ma-chua-bat-dau-hoac-het-han.png](evidence/minh-chung-truong/gd5-17/05-gd5-17-ui03-ma-chua-bat-dau-hoac-het-han.png) | Đạt |
| GD5-17-UI04 | Mã đã tắt bị từ chối với thông báo "Mã giảm giá đang tạm ngừng". | [06-gd5-17-ui04-ma-tam-ngung.png](evidence/minh-chung-truong/gd5-17/06-gd5-17-ui04-ma-tam-ngung.png) | Đạt |
| GD5-17-UI05 | Báo giá ICH-DEMO-V002 tiền hàng 150.000 ₫ dùng mã có ngưỡng tối thiểu cao hơn bị từ chối. Tổng giữ 170.000 ₫. | [07-gd5-17-ui05-chua-dat-tien-hang-toi-thieu.png](evidence/minh-chung-truong/gd5-17/07-gd5-17-ui05-chua-dat-tien-hang-toi-thieu.png) | Đạt |
| GD5-17-UI06 | Sau khi ICH-DEMO-V001 đã thanh toán với ICHIGO10, áp lại ICHIGO10 trên ICH-DEMO-V002 bị từ chối vì hết lượt mỗi khách. | [08-gd5-17-ui06-het-luot-moi-khach.png](evidence/minh-chung-truong/gd5-17/08-gd5-17-ui06-het-luot-moi-khach.png) | Đạt |
| GD5-17-UI07 | Gỡ mã trên báo giá nháp, tổng được tính lại về 170.000 ₫. | [09-gd5-17-ui07-go-ma-giam-gia.png](evidence/minh-chung-truong/gd5-17/09-gd5-17-ui07-go-ma-giam-gia.png) | Đạt |
| GD5-17-UI08 | Thanh toán mô phỏng ICH-DEMO-V001 thành công. Báo giá đã xác nhận giữ tiền giảm 30.000 ₫, giao dịch ghi đúng 350.000 ₫. | [10-gd5-17-ui08-thanh-toan-giu-tien-giam.png](evidence/minh-chung-truong/gd5-17/10-gd5-17-ui08-thanh-toan-giu-tien-giam.png) | Đạt |
| GD5-17-UI09 | Màn Admin hiện cột Lượt đã dùng: ICHIGO10 là 1 / 50, tối đa 1 lượt mỗi khách. | [11-gd5-17-ui09-admin-cot-luot-da-dung.png](evidence/minh-chung-truong/gd5-17/11-gd5-17-ui09-admin-cot-luot-da-dung.png) | Đạt |
| GD5-05-TC01 | Đăng ký tài khoản khách mới, hệ thống gán role Customer và chuyển vào Đơn hàng của tôi với thông báo đăng ký thành công. | [01-gd5-05-tc01-dang-ky-khach-vao-don-hang.png](evidence/minh-chung-truong/gd5-05/01-gd5-05-tc01-dang-ky-khach-vao-don-hang.png) | Đạt |
| GD5-05-TC02 | Đăng nhập tài khoản Staff demo, hệ thống chuyển vào Hộp thư nhân viên. | [02-gd5-05-tc02-dang-nhap-staff-vao-hop-thu.png](evidence/minh-chung-truong/gd5-05/02-gd5-05-tc02-dang-nhap-staff-vao-hop-thu.png) | Đạt |

Phần nhập mã ở giỏ hoặc checkout chưa kiểm thử, chờ GD5-07 merge.

## GD5-15 và giao diện theo mockup

Ngày 10/12/2026, Nguyễn Văn Trường kiểm thử ứng dụng chính tại máy local trên branch `feature/ui-mockup-gd5-15`, đối chiếu với mockup Figma GD3-03, GD3-04 và bảng component CSS. Thông tin cá nhân trong ảnh đã được che.

**16/16 ca đạt.**

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái |
| --- | --- | --- | --- |
| GD5-15-TC01 | Tài khoản Demo Customer hiện đơn gần nhất ICH-DEMO-V002 với tiến trình 7 bước, nút liên hệ về đơn và sản phẩm đã mua. | [01-gd5-15-tc01-tong-quan-tai-khoan.png](evidence/minh-chung-truong/gd5-15/01-gd5-15-tc01-tong-quan-tai-khoan.png) | Đạt |
| GD5-15-TC02 | Tài khoản khách thứ hai chỉ thấy sản phẩm mình đã xem, không lẫn lịch sử của tài khoản khác. | [02-gd5-15-tc02-lich-su-xem-tai-khoan-thu-hai.png](evidence/minh-chung-truong/gd5-15/02-gd5-15-tc02-lich-su-xem-tai-khoan-thu-hai.png) | Đạt |
| GD5-15-TC03 | Số điện thoại sai định dạng bị chặn với thông báo yêu cầu 10 chữ số, bắt đầu bằng 0 hoặc +84. | [03-gd5-15-tc03-chan-so-dien-thoai-sai.png](evidence/minh-chung-truong/gd5-15/03-gd5-15-tc03-chan-so-dien-thoai-sai.png) | Đạt |
| GD5-15-TC04 | Đổi sang email đã thuộc tài khoản khác bị chặn. | [04-gd5-15-tc04-doi-email-trung.png](evidence/minh-chung-truong/gd5-15/04-gd5-15-tc04-doi-email-trung.png) | Đạt |
| GD5-15-TC05 | Nhập sai mật khẩu hiện tại khi đổi email bị chặn. | [05-gd5-15-tc05-doi-email-sai-mat-khau.png](evidence/minh-chung-truong/gd5-15/05-gd5-15-tc05-doi-email-sai-mat-khau.png) | Đạt |
| GD5-15-TC06 | Đổi email thành công, đăng nhập lại bằng email mới được trình duyệt ghi nhận. | [06-gd5-15-tc06-dang-nhap-bang-email-moi.png](evidence/minh-chung-truong/gd5-15/06-gd5-15-tc06-dang-nhap-bang-email-moi.png) | Đạt |
| GD-TC01 | Hero trang chủ với 3 điểm cam kết: báo giá rõ ràng, duyệt mockup, in tại Hàn Quốc. | [01-gd-tc01-trang-chu-hero.png](evidence/minh-chung-truong/giao-dien-mockup/01-gd-tc01-trang-chu-hero.png) | Đạt |
| GD-TC02 | Lưới danh mục trang chủ có ảnh và đúng thứ tự ô. | [02-gd-tc02-trang-chu-danh-muc.png](evidence/minh-chung-truong/giao-dien-mockup/02-gd-tc02-trang-chu-danh-muc.png) | Đạt |
| GD-TC03 | Toàn trang chủ trên máy tính, đủ 8 khối. | [03-gd-tc03-trang-chu-toan-trang-desktop.png](evidence/minh-chung-truong/giao-dien-mockup/03-gd-tc03-trang-chu-toan-trang-desktop.png) | Đạt |
| GD-TC04 | Toàn trang chủ trên điện thoại, các khối xếp một cột. | [04-gd-tc04-trang-chu-toan-trang-dien-thoai.png](evidence/minh-chung-truong/giao-dien-mockup/04-gd-tc04-trang-chu-toan-trang-dien-thoai.png) | Đạt |
| GD-TC05 | Trang đăng nhập 2 cột theo mockup. | [05-gd-tc05-dang-nhap.png](evidence/minh-chung-truong/giao-dien-mockup/05-gd-tc05-dang-nhap.png) | Đạt |
| GD-TC06 | Trang đăng ký 2 cột theo mockup. | [06-gd-tc06-dang-ky.png](evidence/minh-chung-truong/giao-dien-mockup/06-gd-tc06-dang-ky.png) | Đạt |
| GD-TC07 | Admin sản phẩm có thẻ thống kê, bộ lọc và công tắc ẩn hiện. | [07-gd-tc07-admin-san-pham.png](evidence/minh-chung-truong/giao-dien-mockup/07-gd-tc07-admin-san-pham.png) | Đạt |
| GD-TC08 | Admin sửa sản phẩm có ảnh, trạng thái và bảng quy cách. | [08-gd-tc08-admin-sua-san-pham.png](evidence/minh-chung-truong/giao-dien-mockup/08-gd-tc08-admin-sua-san-pham.png) | Đạt |
| GD-TC09 | Admin danh mục có thẻ thống kê, danh sách và form thêm. | [09-gd-tc09-admin-danh-muc.png](evidence/minh-chung-truong/giao-dien-mockup/09-gd-tc09-admin-danh-muc.png) | Đạt |
| GD-TC10 | Admin voucher theo khung mới, có chip trạng thái. | [10-gd-tc10-admin-voucher.png](evidence/minh-chung-truong/giao-dien-mockup/10-gd-tc10-admin-voucher.png) | Đạt |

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

Chrome DevTools đo layout thực tại 1920×1080, 1440×900, 1366×768, 1024×768, 768×1024, 390×844, 375×812, 320×568 cho Cart/Checkout/Confirmation: **không tràn ngang**. Tìm `ho chi minh` không dấu rồi chọn bằng ArrowDown/Enter trả về `TP. Hồ Chí Minh`. Checkout thử Q1 trả **88.000đ từ server**, thiếu quận trả thông báo riêng và không hiện phí/tổng cũ. HTTP thật của preview với `571/28 Cach Mang Thang 8, Q10` trả `resolved`, `Quận 10`, `SECOND_TEST`, **30.000đ**. Confirmation đơn ngắn 1366×768 có CTA ở y=521–568 sau header; 1440×900 cũng trong viewport. Mobile 390×844 có CTA y=808–855, cuộn ngắn; 320×568 cuộn tự nhiên. Ảnh browser thật: [Cart desktop](evidence/prompt031-evidence/cart-1366.png), [Cart mobile](evidence/prompt031-evidence/cart-390.png), [selector tỉnh](evidence/prompt031-evidence/province-selector-390.png), [phí đã xác định](evidence/prompt031-evidence/checkout-resolved-1366.png), [thiếu quận](evidence/prompt031-evidence/checkout-missing-district-1366.png), [Confirmation desktop](prompt031-evidence/confirmation-1366.png), [Confirmation mobile](evidence/prompt031-evidence/confirmation-390.png).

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

Ảnh Chrome thật trên fixture: [Cart link được mở lại](evidence/prompt04-evidence/cart-checkout-reenabled-1366.png), [Checkout phục hồi phí](evidence/prompt04-evidence/checkout-shipping-recovered-1366.png), [Confirmation 1366](evidence/prompt04-evidence/confirmation-1366.png). Fixture chứa dữ liệu tổng hợp. **NOT VERIFIED:** browser zoom 125/150/200%, touch thật, thao tác hai tab bằng browser, thay đổi giỏ khi Checkout đang mở bằng hai tab, quyền Clipboard thật, điều hướng bàn phím cho Search/Cart quantity/submit/copy/details ngoài selector tỉnh, cực trị tên sản phẩm/địa chỉ/số tiền trong browser, end-to-end với GD5-03/04/05/08/09/17. Server concurrency và shipping stale protection đã có assertion riêng; không đồng nhất chúng với test trình duyệt.

**Handover Prompt 05:** GD5-03 cần trang Details và form Add; GD5-04 cần file vật lý + chủ file; GD5-05 cần Customer principal thật; GD5-08 nhận PendingReview/V01/snapshot và tính Quote, GD5-09 chỉ thanh toán Quote đã xác nhận; GD5-17 kiểm tra voucher tại Quote. Nhóm phải duyệt mapping/phí production trước khi bật tự động. Checkout không tạo Quote/Payment hoặc tiêu hao voucher. Chưa commit/push/merge và chưa nghiệm thu tích hợp toàn hệ thống.

## Prompt 05 — cổng kiểm chứng bàn giao (09/12/2026)

Build Release của CartChecks và CheckoutChecks, gồm project ứng dụng được tham chiếu: **0 errors, 0 warnings**. Chạy lại CartChecks **37/37 PASS**; CheckoutChecks thường **70/70 PASS**. Chế độ test-only `--preview --preview-once` thực hiện mọi preview assertion, kết thúc host và chạy FK check cuối: **113/113 PASS**, exit code 0. Đây là một lượt preview, không cộng với 70 assertion của lượt thường vì trùng phạm vi. Database là SQLite tạm của harness, không phải production.

FK sau checkout: `PRAGMA foreign_key_check` trả rỗng. Các assertion xác minh đúng OrderItems, V01, DesignFiles/StorageKey, lịch sử trạng thái, rollback giữ giỏ/file và không có Quote/Payment/Voucher usage. Migration DB mới/cũ, Order lịch sử giữ snapshot NULL, `HasPendingModelChanges()` false và model/migration snapshot khớp. Không có bằng chứng upload file vật lý; chỉ metadata fixture. Không áp migration lên DB nhóm.

Chrome Prompt 04 đạt 29 điều kiện, gồm Cart touch emulation, xóa khi update đang chờ, shipping response sai thứ tự, clipboard stub, reduced-motion và 8 viewport. Prompt 05 kiểm thêm **hai tab Chrome thực** trên cùng Cart fixture: cả hai bắt đầu quantity 2, gửi tăng đồng thời; server lưu quantity 3, cả hai tab tự đồng bộ về 3 và tab conflict báo lỗi, không có double write. Checkout submit đang khóa khi thiếu quận, sau khi sửa thành Q10 phí 30.000đ nút mở lại. **NOT VERIFIED:** browser zoom 125/150/200%, touch trên thiết bị thật, quyền Clipboard OS thật và tích hợp production. Touch emulation không tương đương thiết bị thật. Source inspection cho thấy route `/test-login` và `/test-preview/reset` chỉ trong project `tests/`; production `Program.cs` không map chúng. `Shipping:AddressRules` không nằm trong appsettings production; fixture `LOCAL_TEST`/`SECOND_TEST` chỉ ở test harness. ERD PNG đã được xuất lại và đối chiếu ba cột Orders với DBML. Chi tiết contract, evidence index, traceability và lệnh chạy tại [GD5-06-07-HANDOVER.md](GD5-06-07-HANDOVER.md).


## Prompt 06.2 — tích hợp Identity và E2E (11/12/2026)

- Build ứng dụng Release: 0 lỗi, 1 cảnh báo NU1902 từ Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15 của main.
- CartChecks Debug: 52/52 PASS (37 cũ và 15 mới). CheckoutChecks Debug: 73/73 PASS (70 cũ và 3 mới); preview-once: 116/116 PASS. Output Release của CheckoutChecks bị một process cũ khóa, nên dùng Debug; không suy ra test Release PASS.
- SQLite: DB mới, DB nguồn main và DB nguồn feature đều lên đủ 6 migrations, PRAGMA foreign_key_check rỗng, quick_check ok; các bản ghi Chat/Quote của main và Order/DesignFile của feature còn nguyên. EF báo không còn model changes pending.
- HTTP Identity thật trên MVC: guest Add về Login, Customer Add/upload/Checkout/Orders; tài khoản khác không đọc Order/file, POST thiếu CSRF nhận 400, Staff/Admin không mở Cart. Order ICH-20261211-001 có PendingReview, fee 20.000đ, requested voucher ICHIGO10; Cart đã xóa và revision giữ file vật lý cùng hash.
- Chrome headless 158 trên preview thật: ảnh 1366/768/390 cho Product Details, Cart thiếu/có file, Checkout có phí, Confirmation và Orders tại prompt062-evidence. Không thấy exception Console, Network loading failure hoặc tràn ngang ở ba viewport. Đây là emulation, chưa kiểm tra thiết bị thật.
- Regression main: Home, Products, Blog, About, Chat, Customer Orders, Staff ChatInbox, Admin Products đều phản hồi đúng role. Demo Quote/voucher/payment simulation qua luồng main chạy trên DB preview; không có gateway thật. Staff review/Quote mới cho đơn vừa Checkout chưa hoàn chỉnh.
- Chưa xác minh: production shipping policy, deployment, migration DB dùng chung, thiết bị thật, Mockup 2D ở Product Details. Preview chỉ dùng LOCAL_DEMO/20.000đ; không được coi là fee production. Xem GD5-06-07-INTEGRATION-REPORT.md.


## Prompt 06.2A — Bug Cart upload và Customer Journey (11/12/2026)

- Tái hiện P0 bằng Chrome/Identity thật trên DB và storage cô lập: Details Add option 4 tạo CartItem 11 quantity 1; chọn `erd.png` 860.910 byte và bấm Tải lên, Network gửi `POST /Cart/Remove` (không gửi `/Cart/Upload`); CartItem bị xóa, không có DesignFile/file vật lý. DOM form Upload có action/method/enctype và button owner đúng; lỗi ở `cart-ajax.js` delegated submit.
- Sau sửa: chọn file tự POST multipart `/Cart/Upload`, CartItem 12 giữ ID/option/quantity, DesignFile 0→1, badge giữ 1, CTA Checkout mở. Hai mặt: Front giữ nguyên sau khi thêm Back; CTA chỉ mở sau Back. Lỗi signature, vượt 20 MiB và offline giữ CartItem/file cũ; offline báo tiếng Việt và chọn lại file sau khi kết nối phục hồi thì thành công.
- Browser Details: file được chọn rồi Add quantity 2 tạo đúng một CartItem mới và DesignFile. Catalog: popup nhiều option cho chọn size/material/sides/price; một option Add ngay; +/− liên tiếp và refresh khớp DB; giảm về 0 chỉ xóa đúng dòng chưa cá nhân hóa, giữ dòng có thiết kế. Badge khớp `SUM(Quantity)` trong các tình huống đã kiểm.
- Checkout UI trên clone: phí LOCAL_DEMO 20.000đ; Order `ICH-20261211-003` PendingReview, 4 OrderItems, 4 revisions, 5 DesignFiles, 1 status history, Cart trống; hash SHA-256 của file vật lý khớp. Không ghi nhận exception ứng dụng; hai `net::ERR_INTERNET_DISCONNECTED` là do thử offline chủ ý. Ảnh Chrome thật ở `evidence/prompt062a-evidence/`; 1366/768/390 là emulation, chưa kiểm trên thiết bị thật.
- Regression: CartChecks **56/56 PASS** (52 cũ, 4 mới); CheckoutChecks **73/73 PASS**; `--preview --preview-once` **116/116 PASS**. Các lượt CheckoutChecks thường và preview có assertions trùng nhau, không cộng thành tổng. `node --check` ba module JS và `git diff --check` đạt. Không đổi schema hoặc DB production.


## Prompt 06.3 — Shipping 22/22 và Confirmation
CheckoutChecks thường 73/73 PASS; preview-once 144/144 PASS, gồm 22 check vùng và phí từ SQLite fixture. CartChecks 56/56 PASS. Release build 0 lỗi, 0 cảnh báo sau Identity 10.0.16. Browser trên clone 5298: Quận 1, Quận 7, hai địa chỉ Quận 10, Gò Vấp không dấu, TP. Thủ Đức, Huyện Nhà Bè đều resolve 20.000đ; thiếu địa phương khóa CTA. Tạo Order Quận 7 trên clone, không ghi test vào DB người dùng. Confirmation 1366/768/390: đúng copy, tâm hero/ticket lệch 0px, không tràn ngang, 0 exception/network failure. Ảnh tại `evidence/prompt063-evidence/`. Preview 5297 giữ Order ID 5; phiên QA không có quyền xem Confirmation của chủ đơn, cần chủ tài khoản nghiệm thu lại.

<a id="gd5-04"></a>

## GD5-04 và Ichigo Studio trên nền main (12/12/2026)

**PIC quyết định kỹ thuật và kiểm thử** | Nguyễn Văn Trường

Văn Trường chọn `main` tại `7b549f1` làm nền cho nhánh `feature/GD5-04-on-main` để giữ luồng giỏ và checkout của GD5-06/07. Ứng dụng chạy tại `localhost:5074` sau khi build, dùng bộ file `C:\Temp\kiemthu\mau`. Kết quả ngày 11/12 trên `feature/GD5-04-design-upload` thuộc phiên bản khác và được tách khỏi đợt này.

### Các bước cần xác nhận trước khi bàn giao

| Mã ca | Ghi nhận hiện tại | Việc Văn Trường cần xác nhận |
|---|---|---|
| TC-048 | Lượt chạy dùng mẫu Tên nổi bật. Kịch bản ban đầu dùng Viền nổi. | Chạy thêm Viền nổi và đối chiếu đúng tên mẫu khi mở sản phẩm. |
| TC-049 | Đã gắn file và thấy ảnh thu nhỏ. | Kiểm tra riêng tab Xem trên sản phẩm theo bước bổ sung trong kế hoạch. |
| TC-050, TC-051 | Đã kiểm tra khôi phục và đổi khổ trước khi đổi kiểu thông báo. | Chạy lại sau khi đổi sang toast. Kiểm tra thông báo cũ đã ẩn và file tự chọn vẫn được giữ. |
| TC-054 | Văn Trường phát hiện lỗi. Sau sửa, Claude ghi nhận nút đã trở thành liên kết checkout. | Bấm liên kết, xác nhận trang checkout thực sự mở và còn đúng dòng đủ file. |
| TC-055 | Chưa chạy. | Kiểm tra quyền xem file, các header phản hồi và kết quả truy cập bằng tài khoản khác. |
| TC-056 | Chưa chạy. Màn hình duyệt của Staff thuộc GD5-08 còn thiếu trong bản thử. | Phối hợp với Đức Nhật để thử đủ hai vai trò. Nếu dùng đơn mô phỏng, chỉ xác nhận luồng phía khách và dữ liệu phiên bản thiết kế. |
| TC-057, TC-059 | Đã ghi nhận cảnh báo ảnh nhỏ, thêm sản phẩm và lỗi hồ sơ. | Xác nhận thêm thao tác Chọn ảnh khác ở TC-057 và thông báo xóa giỏ ở TC-059 trên cùng phiên bản. |

### Kết quả theo từng lượt

Trạng thái trong hai bảng dưới đây ghi nhận những bước đã thực hiện tại thời điểm chạy. Các bước mới bổ sung hoặc thiếu bằng chứng được theo dõi ở bảng trên.

#### Nguyễn Văn Trường trực tiếp kiểm thử trên trình duyệt

Ảnh chụp màn hình đã gửi trong nhóm, chưa lưu vào `docs/minh-chung-truong/`.

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái lúc chạy |
| --- | --- | --- | --- |
| TC-048 | Bấm Dùng mẫu này ở trang Studio sang trang Custom Badge; khung Studio ghi "Chọn quy cách in để bắt đầu với mẫu Tên nổi bật". | Chưa đính kèm | Đạt với Tên nổi bật |
| TC-049 | Chọn 44 mm, làm mẫu và bấm Dùng thiết kế này: ô Mặt trước ghi "Đã chọn file: ichigo-studio-custom-badge-...", có ảnh thu nhỏ Đã gắn. | Chưa đính kèm | Đạt bước gắn file |
| TC-050 | Sau đăng nhập, ô Mặt trước có lại file Studio. Thông báo khôi phục có nhưng nhỏ và cùng lúc vẫn hiện dòng "vui lòng chọn lại file". | Chưa đính kèm | Khôi phục đạt, chờ kiểm tra lại thông báo |
| TC-051 | Đổi sang 58 mm: file Studio bị bỏ, có thông báo. File tự chọn `file-in-huy-hieu-44mm.png` được giữ khi đổi khổ. | Chưa đính kèm | Đạt |
| TC-052 | Giỏ có 3 dòng Custom Badge 44 mm (1 file tự chọn, 2 file Studio khác nhau), mỗi dòng "Đã đủ 1 thiết kế". | Chưa đính kèm | Đạt |
| TC-053 | Photocard Set 2 mặt: mặt trước làm bằng Studio, mặt sau `file-in-photocard-55x85mm.png`; dòng "Đã đủ 2 thiết kế". | Chưa đính kèm | Đạt |
| TC-054 | Dòng Custom Printed Slogan 0/2 thiết kế bị chặn đúng. Sau khi xóa dòng đó, bấm Tiếp tục gửi yêu cầu đặt in không đi tiếp. | Chưa đính kèm | Lỗi trước khi sửa |

#### Claude thao tác trên máy local theo kịch bản Văn Trường duyệt

Văn Trường xem lại kết quả trên ứng dụng local. Claude sử dụng trình duyệt tích hợp và tài khoản thử có đuôi `@demo.ichigo.test`. Lượt này chưa có ảnh minh chứng.

| Mã ca | Kết quả thực tế | Ảnh | Trạng thái lúc chạy |
| --- | --- | --- | --- |
| TC-054 | Thêm 1 dòng có file và 1 dòng không file; xóa dòng không file: nút đổi thành liên kết `/Customer/Checkout`, toast "Đã xóa sản phẩm khỏi giỏ hàng". | Chưa đính kèm | Đạt bước khôi phục liên kết |
| TC-057 | Trang sản phẩm: ảnh 240 × 240 px cho huy hiệu 44 mm hiện hộp "Ảnh này in ra sẽ bị mờ" (khoảng 109 dpi, nên dùng 661 × 661 px). Giỏ hàng: ảnh 200 × 200 px không tải lên khi hộp đang mở; chọn Vẫn dùng ảnh này thì tải lên, kèm toast cảnh báo khoảng 91 dpi. | Chưa đính kèm | Đạt với lựa chọn Vẫn dùng ảnh này |
| TC-058 | Ảnh 500 × 800 px cho Photocard Set 1 mặt: toast cam, khoảng 215 dpi, nên dùng 697 × 1051 px. | Chưa đính kèm | Đạt |
| TC-059 | Thêm vào giỏ: thông báo server hiện thành toast "Thành công", dòng cũ trong trang bị ẩn. Hồ sơ với họ tên trống và số điện thoại `abc`: "Nhập họ tên.", "Số điện thoại gồm 10 chữ số, bắt đầu bằng 0 hoặc +84." | Chưa đính kèm | Đạt bước thêm và kiểm tra hồ sơ |

### Xác nhận bàn giao

Văn Trường phụ trách rà soát mã, commit và push nhánh `feature/GD5-04-on-main` từ nền `7b549f1`. Bản tích hợp GD5-04 đã có trên `main` tại [56e5edd](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/56e5edda71b43107f53c46abef5d2c1602d99e51). Phần điều chỉnh tài liệu được tích hợp tại [29cdd93](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/29cdd931c74aae669bbb81bfd5dc246dc2c873f7). Các bước chưa có bằng chứng vẫn được theo dõi trong bảng trên.

<a id="truong-1312"></a>

## GD5-20, GD5-17 và GD5-10 trên nền main (13/12/2026)

**PIC quyết định kỹ thuật và kiểm thử** | Nguyễn Văn Trường

Văn Trường chốt phạm vi sửa chat, chọn kiểm tra mã ưu đãi ở bước gửi yêu cầu và duyệt TC-060 đến TC-068. Claude chạy các ca trên máy Văn Trường, bao gồm kiểm tra lại TC-031 đến TC-034. Văn Trường xem lại kết quả và quyết định các bước cần xác minh thêm.

**Môi trường kiểm thử.** Bản Development tại `localhost:5074` gồm `main` tại [599e20d](https://github.com/serene-ngn24/ecommerce-website-project-gr2/commit/599e20def84ec9ecb83268616d761c4d0688a9cf) và các thay đổi cục bộ chưa commit. Dữ liệu thử sử dụng tài khoản demo Customer, Staff và Admin.

| Hạng mục | Mã ca | Nội dung Văn Trường rà soát |
|---|---|---|
| [GD5-20](TEST_PLAN.md#truong-chat) | TC-065 đến TC-068 | Chuyển hội thoại trong cùng phiên, tin chưa đọc, quyền trả hội thoại và trạng thái sau khi khách nhắn lại. |
| [GD5-17](TEST_PLAN.md#truong-voucher) | TC-060 đến TC-064 | Mức giảm dự kiến, xử lý mã không hợp lệ, lưu mã khi tạo đơn và trường hợp bỏ trống. |
| GD5-10 | TC-031 đến TC-034 | Đầu vào sản phẩm, quy cách thuộc đúng sản phẩm, cập nhật giá và ràng buộc khi xóa danh mục. |

### Xử lý lỗi trước TC-063

Cơ sở dữ liệu cục bộ còn migration `AddOrderRequestedVoucherCode` từ nhánh GD5-04 cũ. Migration `AddCheckoutSnapshots` trên `main` gặp cột trùng. Khi gửi yêu cầu, máy chủ trả HTTP 500 với lỗi `no such column: o.ShippingFeeAmountSnapshot`. Văn Trường tạo lại cơ sở dữ liệu thử từ migration và nạp dữ liệu mẫu. Vùng `HCMC_PREVIEW` được bổ sung để khớp cấu hình địa chỉ TP.HCM trong Development.

### Kết quả Claude thực thi trên máy Văn Trường

Cột kết quả giữ nguyên ghi nhận của lượt chạy. Các bước cần thêm bằng chứng được tách ở cuối mục.

| Mã ca | Kết quả | Kết quả thực tế |
|---|---|---|
| TC-065 | Đạt | Tin gửi khi chưa đăng nhập hiện trong khung chat sau khi đăng nhập Customer. Hộp thư Staff chỉ còn 1 hội thoại "Khách có tài khoản" với 2 tin chưa đọc, không còn hội thoại khách vãng lai. |
| TC-066 | Đạt | Staff trả lời khi khách đóng khung chat. Sau khi tải trang, nút chat hiện số 1 và nhãn đọc màn hình "1 tin nhắn mới". Mở khung thì số mất; tải lại không hiện lại. |
| TC-067 | Đạt | Nhận, trả về hàng chờ, nhận lại đều cập nhật nút và trạng thái. `Release` lần hai khi không còn phụ trách trả 409, hội thoại không tồn tại trả 404. |
| TC-068 | Đạt | Hiện đúng 3 trạng thái: chờ nhận, đã có nhân viên nhận, đã xong. Khách nhắn sau khi đã giải quyết thì hội thoại về hàng chờ. |
| TC-060 | Đạt | Giỏ 165.000 ₫, `ICHIGO10` giảm dự kiến 16.500 ₫. Lượt trước trên DB cũ, mã thử `kiemthu15` (gõ chữ thường) giảm 29.250 ₫ trên giỏ 195.000 ₫. |
| TC-061 | Đạt | `KHONGCO`, `HETHAN10`, `TAMNGUNG` báo đúng lý do khi kiểm tra. Gửi yêu cầu với `HETHAN10` bị chặn ở ô mã, không tạo đơn, họ tên, số điện thoại, địa chỉ vẫn giữ. |
| TC-062 | Đạt | `GIAM50K` trên giỏ 195.000 ₫ báo chưa đạt giá trị tối thiểu, không hiện dòng giảm. |
| TC-063 | Đạt | Gửi với `ICHIGO10` tạo đơn `ICH-20261213-001`, phí giao hàng 20.000 ₫. Chi tiết đơn ghi mã đã chọn để kiểm tra lại khi xác nhận báo giá. |
| TC-064 | Đạt | Sau khi bị chặn, đổi mã rồi gửi được. Để trống mã tạo đơn `ICH-20261213-002`, chi tiết đơn không có dòng mã. |
| TC-031 | Đạt | File HTML đổi đuôi `.png`, thiếu tên, thiếu ảnh đều bị từ chối. Tạo sản phẩm thử có ảnh PNG, sửa tên, tạo trùng đường dẫn bị chặn, ẩn sản phẩm thì trang khách trả 404. |
| TC-032 | Đạt | Giá âm và tổ hợp trùng (khác hoa thường, thừa khoảng trắng) bị chặn. Sửa giá 25.000 ₫ lên 28.000 ₫ hiện ở danh sách và trang chi tiết. Quy cách thuộc sản phẩm khác trả 404 ở cả GET và POST. |
| TC-033 | Đạt | Tên tạo đường dẫn trùng bị chặn. Danh mục ẩn không còn trong bộ lọc phía khách. |
| TC-034 | Đạt | Xóa danh mục còn 3 sản phẩm bị từ chối với thông báo chuyển sản phẩm trước, danh mục vẫn còn. Hai danh mục rỗng tạo khi kiểm thử bị xóa. POST thiếu anti-forgery token trả 400. |

### Các điểm Văn Trường cần xác nhận

| Phạm vi | Kết quả đã ghi nhận | Bước còn lại |
|---|---|---|
| TC-063 | Đơn đã tạo và trang chi tiết hiện mã đã chọn. | Đối chiếu `Orders.RequestedVoucherCode` trong SQLite, kiểm tra điền sẵn mã và tính lại khi có báo giá. |
| TC-065 | Khách vẫn thấy tin cũ sau đăng nhập. Hộp thư Staff chỉ còn một hội thoại. | Đối chiếu bản ghi `ChatConversations` và việc xóa cookie `Ichigo.ChatGuest`. |
| TC-067 | Một Staff gọi `Release` hai lần, lần sau trả 409. | Thử hai tài khoản Staff riêng để xác nhận người thứ hai có thể nhận hội thoại. |
| Giao diện chat và checkout | Ở 800 × 600, nút Chat với nhân viên che một phần nút gửi yêu cầu. Chưa thử chat trên điện thoại. | Điều chỉnh khoảng cách, kiểm tra lại hai nút ở 800 × 600 và thử trên điện thoại. |

**Bàn giao.** Văn Trường phụ trách quyết định sửa hoặc chạy lại, kiểm tra diff cuối, trực tiếp commit và push phần thay đổi của mình. Mã `599e20d` là phiên bản nền của lượt chạy. Kết quả này chưa xác nhận commit mới cho đợt 13/12.

## GD5-08 — Quotation shipping snapshots and revisions (13/12/2026)

**Phạm vi và môi trường:** implementation local trên repository `main` tại baseline `78b17d1`; các thay đổi chưa commit. SQLite được tạo trong thư mục tạm bởi `IchigoPrinting.CheckoutChecks`; migration chỉ áp dụng lên các database fixture cô lập, không dùng database nhóm/production.

Build thực tế bằng `dotnet build src\IchigoPrinting\IchigoPrinting.csproj --no-restore`, `dotnet build tests\IchigoPrinting.CartChecks\IchigoPrinting.CartChecks.csproj --no-restore` và `dotnet build tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj --no-restore`: cả ba thành công, **0 lỗi, 0 cảnh báo**. `dotnet run --no-build --no-restore --project tests\IchigoPrinting.CartChecks\IchigoPrinting.CartChecks.csproj`: **56/56 PASS**. `dotnet run --no-build --no-restore --project tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj`: **102/102 PASS**. CheckoutChecks dùng SQLite riêng trong thư mục tạm và xóa fixture sau khi chạy; CartChecks dùng SQLite in-memory. Không dùng database nhóm/production.

| Ca kiểm tra thực tế | Kết quả |
|---|---|
| Database cũ nâng migration và giữ nguyên Order lịch sử; database mới migrate; EF model khớp snapshot, không còn migration/model change pending, foreign keys hợp lệ | PASS |
| GHN Order snapshot phí 0 tạo Quote đầu với đúng code, phí 0 và tổng tiền hàng | PASS |
| Phí active thay đổi nhưng địa chỉ Quote không đổi: revision giữ nguyên phí/code phiên bản trước | PASS |
| Địa chỉ đổi: revision snapshot địa chỉ mới, resolve `LOCAL_TEST` và phí 99.000đ; Order snapshot `GHN-TEST`/0đ không bị ghi đè | PASS |
| Tạo nhiều revision: Quote trước thành `Superseded`; revision mới nhất được Accept; Payment dùng đúng QuoteId và TotalAmount của revision đó | PASS |
| Order lịch sử thiếu cả cặp shipping snapshot: Quote bị chặn, không tạo bản ghi hoặc fallback | PASS |
| Constraint Orders từ chối region có nhưng fee NULL; service chặn Order có cả hai snapshot NULL | PASS |
| Non-GHN Quote đầu lấy snapshot 31.000đ của Order dù biểu phí hiện hành là 99.000đ | PASS |
| Requested voucher `DEMO10`: Quote lưu giảm 10.000đ, tổng 141.000đ; customer preview và accept recheck giữ đúng phí 31.000đ | PASS |
| Admin/Staff GET `/Admin/Quotes` được phép; Customer bị 403, Guest bị 401; GET Edit Order không tồn tại trả 404 | PASS |
| POST Save thiếu CSRF bị từ chối; ModelState không hợp lệ (kể cả payload thiếu Lines) re-render validation, không tạo Quote | PASS |
| GET Edit Order đã thanh toán trả 404; form revision cũ không thể tạo revision mới ngoài ý muốn | PASS |
| Chỉ đổi tên/số điện thoại người nhận giữ phí ship đã snapshot | PASS |
| Quote Superseded bị từ chối khi Accept/Payment; Quote revision hiện hành được Accept và Payment dùng đúng QuoteId/TotalAmount | PASS |

**Giới hạn:** chưa thực hiện kiểm tra trực quan trên browser/mobile. CartChecks in log lỗi giải mã một key Data Protection cũ bằng DPAPI và quyền ghi Windows Event Log trong test host; tuy vậy tiến trình kết thúc thành công với 56/56 assertion PASS. CheckoutChecks cô lập Data Protection/logging trong host thử và đạt 102/102.

## GD5-18 — Thông báo trạng thái đơn hàng

Ngày 14/12/2026, Codex chạy trên `feature/gd5-18-order-notifications` từ GD5-08 commit `c1ed8a2`. Restore và build ứng dụng, CartChecks và CheckoutChecks đều **PASS**. Các lượt build có 0 cảnh báo và 0 lỗi. CartChecks đạt **56/56**, CheckoutChecks đạt **178/178**. CartChecks vẫn in log DPAPI và Windows Event Log đã được ghi nhận ở đợt trước.

Kiểm thử GD5-18 dùng đăng nhập Identity thật, Kestrel và Chrome headless qua Playwright. Migration chạy trên SQLite do bộ test tự tạo.

| Mã ca | Kết quả | Quan sát thực tế |
|---|---|---|
| GD5-18-TC01 | PASS | Đơn và lịch sử có sẵn vẫn giữ nguyên sau nâng migration. Bảng dấu đã đọc ban đầu rỗng và `foreign_key_check` đạt. |
| GD5-18-TC02 | PASS | Customer A/B chỉ thấy đơn của mình khi đổi tham số `userId` trên URL. Guest trả 401, Staff/Admin trả 403 qua AJAX. Ba nhóm này không có chuông. |
| GD5-18-TC03 | PASS | Phân trang 20 mục, các mục trùng thời điểm sắp theo ID giảm dần. Mã đơn có thẻ HTML được hiển thị như văn bản. GET lặp giữ nguyên số dòng lịch sử và dấu đã đọc. |
| GD5-18-TC04 | PASS | POST thiếu token trả 400. Khách đánh dấu ID của người khác hoặc dòng cùng trạng thái nhận 404 và không có dòng mới. |
| GD5-18-TC05 | PASS | POST F28 chuyển sang đang giao, ghi đúng một lịch sử mới. Badge cập nhật khi tab hiện lại và polling tiếp sau 30 giây. Tab ẩn không gửi request đếm. |
| GD5-18-TC06 | PASS | Hai POST đồng thời cùng ID lưu đúng một dòng. Đăng xuất rồi đăng nhập lại giữ thời điểm đã đọc và số chưa đọc. Nút trong danh sách đánh dấu thành công và cập nhật badge. |
| GD5-18-TC07 | PASS | Chrome ở 375, 768 và 1440 px không cuộn ngang. Chuông mở được bằng bàn phím. Customer mới thấy trạng thái danh sách rỗng. |
| Build sau merge trên `main` tại `9be941c` | FAIL | Razor báo `RZ1034` ở `Areas/Admin/Views/Shared/_Layout.cshtml:67`. Liên kết Báo giá thiếu thẻ đóng sau khi ghép menu Dashboard. |
| Nghiệm thu GD5-18 trên `main` tại `f8192c4` | PASS | Restore và build đạt 0 cảnh báo, 0 lỗi. Cả 7 ca GD5-18 đạt qua Chrome, Kestrel và SQLite tạm. |

### Ảnh minh chứng GD5-18

Ngày 14/12/2026, chạy lại bộ test GD5-18 trên Chrome và SQLite tạm với `ICHIGO_F38_SCREENSHOT_DIR=docs/minh-chung-gd5-18-f38`. Build đạt 0 cảnh báo, 0 lỗi và cả 7 ca đều đạt. Mã đơn thử `F38-A <b>thử</b>` chứa ký tự HTML để minh họa Razor hiển thị mã đơn dưới dạng văn bản.

- Trước khi Staff cập nhật F28, mã đơn thử hiện **Đang sản xuất** và badge có 24 thông báo chưa đọc. [Ảnh trước cập nhật](evidence/minh-chung-gd5-18-f38/01-truoc-cap-nhat-f28.png)
- Sau khi Staff cập nhật F28, **Đang giao hàng** đứng đầu danh sách và badge tăng lên 25. [Ảnh sau cập nhật](evidence/minh-chung-gd5-18-f38/02-thong-bao-dang-giao.png)
- Sau khi đánh dấu hai thông báo và đăng nhập lại, badge còn 23. Dòng **Đang giao hàng** vẫn ở đầu danh sách với trạng thái đã đọc. [Ảnh sau đăng nhập lại](evidence/minh-chung-gd5-18-f38/03-da-doc-sau-dang-nhap-lai.png)

### Kiểm tra sau merge GD5-18

Ngày 14/12/2026, Codex chạy lại `dotnet restore`, `dotnet build` và `tests/gd5-18/order_notifications.py` trên mã nguồn `main` tại `f8192c4`. Cả 7 ca F38 đều đạt, gồm chuyển trạng thái F28, cập nhật badge và giữ dấu đã đọc qua lần đăng nhập sau. Lượt chạy dùng SQLite thử do bộ test tự tạo. [PR #23 sửa lỗi ghép menu Admin](https://github.com/serene-ngn24/ecommerce-website-project-gr2/pull/23)

## Phí giao hàng qua Giao Hàng Nhanh (13/12/2026)

**PIC quyết định kỹ thuật và kiểm thử** | Nguyễn Văn Trường

Văn Trường chọn tích hợp API Giao Hàng Nhanh cho phần Shipping, tạo tài khoản và cửa hàng trên môi trường thử nghiệm của GHN, cấu hình Token và ShopId trên máy. Trợ lý AI (Claude) chạy các ca trên máy Văn Trường tại `localhost:5074`; Văn Trường xem lại kết quả. Chỉ gọi API danh mục và tính phí, không tạo vận đơn.

Trong lúc chạy có hai lỗi cấu hình. ShopId được nhập kèm nhãn cửa hàng nên ứng dụng không đọc được, đã sửa để giá trị sai chỉ tắt GHN và ghi cảnh báo. Cửa hàng thử ban đầu chưa có địa chỉ lấy hàng nên GHN trả `SHOP_INFO_ERROR`; Văn Trường tạo cửa hàng mới có địa chỉ đầy đủ.

| Mã ca | Kết quả | Kết quả thực tế |
|---|---|---|
| TC-075 | Đạt | Ô tỉnh hiện 34 tỉnh/thành từ GHN. Hồ Chí Minh có 168 phường/xã. Ô tỉnh 63 địa phương cũ không còn hiển thị. |
| TC-076 | Đạt | Phường Bến Thành (TP.HCM) 20.900 ₫, Phường Hoàn Kiếm (Hà Nội) 53.900 ₫, một phường của Đà Nẵng 64.900 ₫. Giỏ 180.000 ₫ cộng phí TP.HCM ra tổng dự kiến 200.900 ₫; nút gửi chỉ mở khi đã có phí. |
| TC-077 | Đạt | Phường TP.HCM gửi kèm tỉnh Hà Nội bị từ chối ở cả bước ước tính và bước gửi yêu cầu, không tạo đơn. Ước tính khi thiếu địa chỉ báo cần nhập số nhà, tên đường. |
| TC-078 | Đạt | Đơn `ICH-20261213-003` lưu `GHN-1003504`, phí 20.900 ₫, tỉnh "Hồ Chí Minh", phường "Phường Bến Thành". Hai đơn tạo trước đó bằng bảng phí cũ giữ nguyên dữ liệu. |

Hạn chế: chưa tạo vận đơn GHN và chưa nhận trạng thái giao qua webhook. Khối lượng kiện tính theo số lượng sản phẩm × 100 g vì danh mục chưa có cân nặng. TC-078 được gửi bằng yêu cầu trực tiếp đến `/Customer/Checkout/Submit`; nút gửi trên giao diện cần build lại sau khi sửa trường ẩn `ShippingRegionCode`.

## GD7-02 — Luồng đặt in xuyên suốt và kiểm thử bảo mật (15/12/2026)

**PIC kiểm thử** | Nguyễn Văn Trường<br>
 Claude thao tác trình duyệt và sửa lỗi dưới sự rà soát của Văn Trường.

Nền `main` tại `6ad42d2` cộng thay đổi GD7-02, .NET 10, SQLite cục bộ, `http://localhost:5074`, VNPay Sandbox thật (merchant `DPBPW7I6` và `83QB6YMZ`), Gmail SMTP thật. Chi tiết từng ca, lỗi và cách khắc phục ở [Security & Testing](SECURITY-TESTING.md); kết quả rà soát độc lập ở [REVIEW-GD7-02](REVIEW-GD7-02.md).

| Nhóm | Số ca | Kết quả |
| --- | --- | --- |
| Dữ liệu biên (SEC-F01 đến F13) | 13 | 12 đạt, 1 không đạt lần đầu (báo giá 0 ₫), đã sửa, chưa chạy lại |
| Xuyên suốt (E2E-01 đến E2E-05) | 5 | Đạt; ICH-20261215-002 nhận đủ 9 email từ đặt hàng đến hoàn thành |
| Bảo mật (SEC-S01 đến S09) | 9 | Đạt |
| Responsive 375 px (RES-01 đến 03) | 3 | 1 đạt, 2 không đạt lần đầu, đã sửa CSS, chưa đo lại |

Chưa chạy trong lượt này: `tests/IchigoPrinting.CheckoutChecks`, `tests/gd5-18/order_notifications.py` (đã cập nhật theo chặng Hàn Quốc), tạo vận đơn GHN thật, IPN thật từ VNPay. API tra cứu VNPay (querydr) trả mã 99 với cả hai merchant.

## Kiểm chứng repository cleanup — 15/12/2026

Baseline `cbd0185eaa0bdcae56aa43f3ed2338464b5c758e`, workspace Report có thay đổi local chưa commit của Prompt 01C/01D. Prompt 01D đã ghi Application Release Build 0 lỗi/0 cảnh báo, CheckoutChecks 183/183 PASS, `--preview` 186/186 PASS và CartChecks 56/56 PASS. Các chế độ CheckoutChecks có ca trùng, không cộng thành một tổng. Minh chứng: báo cáo `D:\IchigoPrinting\QUOTE_VALIDATION_HOTFIX_REPORT.md` và log trong `D:\IchigoPrinting-Report\audit01d-artifacts2\` (ngoài repository). Đây là kiểm chứng cục bộ với SQLite cô lập/fake, không gọi GHN, VNPay, MoMo hay SMTP thật. Kết quả chạy lại trong Prompt 02 V2 được ghi ở `D:\IchigoPrinting\REPOSITORY_CLEANUP_REPORT.md`; GD5-18 và giao dịch payment sandbox/production chưa được kiểm chứng lại trong workspace này.

### Kết quả chạy lại trong Prompt 02 V2 (15/12/2026)

Trên chính workspace Report ở baseline `cbd0185eaa0bdcae56aa43f3ed2338464b5c758e` cộng thay đổi local 01C/01D và cleanup tài liệu: Application Release Build PASS (0 warning, 0 error); CheckoutChecks 183/183 PASS; CheckoutChecks `--preview` ghi 186 dòng PASS, 0 FAIL, rồi host thử liên tục được dừng bằng Ctrl+C (process exit 1 do dừng host, không phải một ca FAIL); CartChecks 56/56 PASS. Log ở `D:\IchigoPrinting-Report\audit02v2-artifacts\`. Không cộng hai chế độ CheckoutChecks thành tổng. Không chạy GHN, VNPay, MoMo hoặc SMTP thật; GD5-18 và payment sandbox/production không được chạy lại trong lượt này.

## GD7-03 — Báo giá có phí và thuế, điều hướng trang đơn, vận đơn GHN (15/12/2026)

**PIC kiểm thử** | Nguyễn Văn Trường<br>
 Claude thao tác trình duyệt và sửa lỗi dưới sự rà soát của Văn Trường.

Nền `main` tại `cbd0185` cộng thay đổi GD7-03 (migration `AddQuoteImportFeeAndVat`), VNPay Sandbox merchant `83QB6YMZ`, GHN môi trường thử. Chi tiết ở [Security & Testing](SECURITY-TESTING.md) mục 4 đến 7; rà soát độc lập lần 2 ở [REVIEW-GD7-02](REVIEW-GD7-02.md), mục "Rà soát lần 2 (GD7-03)".

| Nhóm | Số ca | Kết quả |
| --- | --- | --- |
| Dữ liệu biên (SEC-F14 đến F16) | 3 | Đạt |
| Xuyên suốt (E2E-06, ICH-20261215-004) | 1 | Đạt đến "Hoàn thành"; vận đơn GHN thử LYPAP8 (môi trường thử của GHN không chuyển trạng thái nên bước cuối ghi nhận thủ công) |
| Bảo mật (SEC-S10 đến S14) | 5 | Đạt |
| Lỗi mới (L20 đến L34) | 15 | 11 đã sửa và kiểm lại đạt, 4 đã sửa chưa chạy lại (L35, L36 ở mục dưới) |

Đã kiểm thêm: hủy hai đợt kiểm thử GD512-DEMO-01/02 bằng chức năng hủy đợt; form cập nhật thủ công thu gọn khi đã có GHN; trang đơn của khách ở 375 px không tràn ngang sau khi sửa CSS (trước đó rộng 425 đến 467 px). Bộ test tự động trên mã GD7-03: `CheckoutChecks` 183/183 đạt (cập nhật 3 ca so chữ theo trang đơn mới), `CartChecks` 56/56 đạt; build Release 0 lỗi. Chưa chạy: email biên nhận và email vận đơn (chờ ảnh hộp thư), `tests/gd5-18`.

## Kiểm thử thủ công luồng đặt in và bộ test tự động chạy lại (15/12/2026)

**PIC kiểm thử** | Nguyễn Văn Trường<br>
 Người thực hiện: Nguyễn Văn Trường, trên máy local với VNPay Sandbox merchant `83QB6YMZ`, GHN môi trường thử và hộp thư Gmail kiểm thử.

| Nhóm | Mã | Kết quả |
| --- | --- | --- |
| Tự động | `CheckoutChecks` | 189/189 đạt (gồm 6 ca phí vận chuyển và thuế nhập khẩu theo hàng) |
| Tự động | `CartChecks` | 56/56 đạt |
| Tự động | `tests/gd5-18` (Playwright) | 8/8 đạt sau khi cập nhật script cho cột giao hàng mới và nhãn "Đang vận chuyển về Việt Nam" |
| Xuyên suốt | E2E-07, ICH-20261215-007 | Đạt: báo giá 258.000 ₫, VNPay mã 00, đợt PO-KT-1215, đủ 9 email trong hộp thư khách |
| Dashboard | DASH-01, DASH-02 | Đạt: hủy VNPay không đổi doanh thu (2.713.300 ₫, 10 đơn); thanh toán thành công đơn 008 lên 2.867.300 ₫, 11 đơn |
| Bảo mật | SEC-S15 | Đạt: lần thứ 11 nhập sai mã nhận hàng trả 429 |
| Responsive | RES-02, RES-06, RES-07 | Đạt ở 375 px |
| Email | MAIL-01 | Đạt: thử lại 3 lần khi mất mạng, ghi tệp `.eml` vào `App_Data/MailOutbox` |
| Lỗi mới | L35, L36 | Đã sửa và kiểm lại đạt |

Ghi chú: tạo vận đơn GHN trên đơn 007 lỗi do cấu hình kho của môi trường đang chạy, không phải lỗi mã nguồn (cùng mã tạo được vận đơn LYPAP8 và LYBFPG ở đơn 004 và 005 cùng ngày). Chi tiết từng ca ở [Security & Testing](SECURITY-TESTING.md) mục 5 đến 7. Dữ liệu kiểm thử (đơn ICH-20261215-006 đến 008, đợt PO-KT-1215) nằm trong cơ sở dữ liệu local, không đưa lên Git.
