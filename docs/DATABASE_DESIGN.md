tui để phần của tui ở dưới nha trí, bạn làm xong paste lên trên


# GD2-05. Thiết kế vòng đời trạng thái đơn hàng

## 1. Mục đích

Vòng đời trạng thái đơn hàng mô tả các giai đoạn xử lý một yêu cầu đặt in trên website Ichigo Printing, từ khi khách hàng gửi yêu cầu đến khi đơn hàng được giao và hoàn tất. Thiết kế này là cơ sở để triển khai các chức năng checkout, xác nhận báo giá, theo dõi đơn hàng và xử lý đơn tại khu vực nhân viên.

Các chức năng liên quan: F15, F16, F19, F20, F21, F22, F23, F24 và F28.

## 2. Danh sách trạng thái

| Mã trạng thái đề xuất | Tên trạng thái hiển thị | Ý nghĩa |
|---|---|---|
| `PendingReview` | Chờ duyệt | Khách hàng đã gửi yêu cầu đặt in; nhân viên cần kiểm tra thông tin đơn và file thiết kế. |
| `NeedRevision` | Cần sửa file | File thiết kế chưa đáp ứng yêu cầu; nhân viên đã yêu cầu khách hàng chỉnh sửa và gửi lại file. |
| `Quoted` | Đã báo giá | Nhân viên đã lập và gửi báo giá để khách hàng xem xét. |
| `AwaitingCustomerConfirmation` | Khách đã xác nhận | Khách hàng đã đồng ý với báo giá và phiên bản thiết kế cuối cùng. |
| `Paid` | Đã thanh toán | Khoản thanh toán của đơn đã được xác nhận. |
| `InProduction` | Đang sản xuất | Đơn đã đủ điều kiện và đang được xử lý sản xuất. |
| `Shipping` | Đang giao | Sản phẩm đã chuyển sang giai đoạn vận chuyển/giao hàng. |
| `Completed` | Hoàn tất | Đơn hàng đã hoàn thành quy trình giao hàng. |
| `Cancelled` | Đã hủy | Yêu cầu đặt in đã bị hủy hợp lệ trước khi thanh toán. |

Tên mã trạng thái là quy ước đề xuất để thống nhất khi lập trình. Tên hiển thị bằng tiếng Việt được dùng trên giao diện.

## 3. Sơ đồ chuyển trạng thái

```mermaid
stateDiagram-v2
    [*] --> PendingReview: Khách gửi yêu cầu đặt in

    PendingReview --> NeedRevision: Nhân viên yêu cầu sửa file
    NeedRevision --> PendingReview: Khách tải lên file đã chỉnh sửa
    PendingReview --> Quoted: Nhân viên duyệt file và gửi báo giá

    Quoted --> NeedRevision: Nhân viên yêu cầu cập nhật file
    Quoted --> AwaitingCustomerConfirmation: Khách đồng ý báo giá và file cuối

    AwaitingCustomerConfirmation --> Paid: Thanh toán được xác nhận

    Paid --> InProduction: Nhân viên cập nhật bắt đầu sản xuất
    InProduction --> Shipping: Nhân viên cập nhật đã chuyển giao vận
    Shipping --> Completed: Nhân viên xác nhận giao hàng hoàn tất

    PendingReview --> Cancelled: Khách yêu cầu hủy trước thanh toán
    NeedRevision --> Cancelled: Khách yêu cầu hủy trước thanh toán
    Quoted --> Cancelled: Khách yêu cầu hủy trước thanh toán
    AwaitingCustomerConfirmation --> Cancelled: Khách yêu cầu hủy trước thanh toán

    Completed --> [*]
    Cancelled --> [*]
```

**Lưu ý:** Sơ đồ thể hiện luồng nghiệp vụ chính theo danh sách trạng thái của GD2-05. Nhánh quay lại `PendingReview` sau khi khách gửi file mới giúp nhân viên kiểm tra lại phiên bản thiết kế vừa cập nhật. Việc yêu cầu chỉnh sửa file sau khi đã gửi báo giá chỉ được thực hiện khi báo giá chưa được khách xác nhận.

## 4. Bảng quy tắc chuyển trạng thái

| Trạng thái hiện tại | Trạng thái tiếp theo | Vai trò thực hiện | Điều kiện xử lý |
|---|---|---|---|
| Chưa có đơn | Chờ duyệt | Khách hàng / Hệ thống | Khách hoàn tất checkout và gửi yêu cầu đặt in hợp lệ. |
| Chờ duyệt | Cần sửa file | Nhân viên / Quản trị viên | File thiết kế hoặc thông tin kỹ thuật chưa đạt yêu cầu; phải ghi rõ lý do cần sửa. |
| Cần sửa file | Chờ duyệt | Khách hàng / Hệ thống | Khách tải lên phiên bản file đã chỉnh sửa; hệ thống lưu phiên bản mới và đưa đơn về trạng thái chờ kiểm tra. |
| Chờ duyệt | Đã báo giá | Nhân viên / Quản trị viên | File và thông tin đơn đã được kiểm tra; nhân viên lập và gửi báo giá cho khách. |
| Đã báo giá | Cần sửa file | Nhân viên / Quản trị viên | Phát hiện cần cập nhật thiết kế trước khi khách xác nhận báo giá; phải ghi rõ lý do. |
| Đã báo giá | Khách đã xác nhận | Khách hàng | Khách đồng ý báo giá và xác nhận phiên bản thiết kế cuối cùng. |
| Khách đã xác nhận | Đã thanh toán | Hệ thống / Nhân viên / Quản trị viên | Có kết quả thanh toán thành công hoặc nhân viên xác minh khoản thanh toán thủ công. |
| Đã thanh toán | Đang sản xuất | Nhân viên / Quản trị viên | Đơn được tiếp nhận vào quy trình sản xuất và nhân viên cập nhật thời điểm bắt đầu. |
| Đang sản xuất | Đang giao | Nhân viên / Quản trị viên | Sản phẩm hoàn thành công đoạn sản xuất và được bàn giao cho đơn vị vận chuyển hoặc chuyển sang giai đoạn giao hàng. |
| Đang giao | Hoàn tất | Nhân viên / Quản trị viên | Đã xác nhận việc giao hàng hoàn tất. |
| Chờ duyệt | Đã hủy | Khách hàng / Hệ thống | Khách gửi yêu cầu hủy trước khi thanh toán; hệ thống kiểm tra điều kiện BR06. |
| Cần sửa file | Đã hủy | Khách hàng / Hệ thống | Khách gửi yêu cầu hủy trước khi thanh toán; hệ thống kiểm tra điều kiện BR06. |
| Đã báo giá | Đã hủy | Khách hàng / Hệ thống | Khách gửi yêu cầu hủy trước khi thanh toán; hệ thống kiểm tra điều kiện BR06. |
| Khách đã xác nhận | Đã hủy | Khách hàng / Hệ thống | Khách gửi yêu cầu hủy nhưng chưa thanh toán; hệ thống kiểm tra điều kiện BR06. |

## 5. Quy tắc nghiệp vụ và giới hạn chuyển trạng thái

1. **Khởi tạo đơn:** Đơn chỉ được tạo khi khách hoàn tất checkout và gửi yêu cầu đặt in hợp lệ. Trạng thái ban đầu là `Chờ duyệt`.
2. **Kiểm duyệt file:** Nhân viên hoặc quản trị viên kiểm tra file thiết kế. Nếu file chưa đạt, phải chuyển sang `Cần sửa file` và cung cấp lý do để khách biết nội dung cần điều chỉnh.
3. **Quản lý phiên bản file:** Khi khách tải file chỉnh sửa, hệ thống phải lưu phiên bản mới, không ghi đè làm mất file cũ. Nhân viên phải kiểm tra đúng phiên bản mới nhất trước khi duyệt.
4. **Lập báo giá:** Chỉ lập và gửi báo giá sau khi thông tin đơn và file thiết kế đã được kiểm tra. Báo giá cần gắn với đơn hàng và phiên bản thiết kế được dùng để tính giá.
5. **Xác nhận báo giá:** Khách hàng xác nhận báo giá và phiên bản thiết kế cuối cùng trước khi thực hiện thanh toán. Sau khi khách đã xác nhận, không được tự ý sửa nội dung hoặc giá của báo giá đã xác nhận.
6. **Xác nhận thanh toán:** Chỉ chuyển sang `Đã thanh toán` khi có kết quả thanh toán thành công hoặc nhân viên đã xác minh khoản thanh toán thủ công. Không được suy ra trạng thái thanh toán chỉ từ việc khách bấm nút thanh toán.
7. **Sản xuất và giao hàng:** Chỉ đơn đã thanh toán mới được chuyển sang `Đang sản xuất`. Các trạng thái `Đang sản xuất`, `Đang giao` và `Hoàn tất` do nhân viên hoặc quản trị viên cập nhật theo tiến độ thực tế.
8. **Hủy đơn (BR06):** Khách chỉ được yêu cầu hủy khi đơn chưa thanh toán. Hệ thống phải kiểm tra trạng thái hiện tại trước khi chấp nhận hủy. Đơn đã thanh toán không được chuyển sang `Đã hủy` theo luồng hủy thông thường này.
9. **Trạng thái kết thúc:** `Hoàn tất` và `Đã hủy` là hai trạng thái kết thúc. Không cho phép chuyển tiếp sang trạng thái xử lý khác sau khi đơn đã ở một trong hai trạng thái này.
10. **Lưu lịch sử:** Mỗi lần thay đổi trạng thái phải tạo một bản ghi trong `OrderStatusHistory`, tối thiểu gồm đơn hàng, trạng thái trước, trạng thái sau, người thực hiện và thời điểm cập nhật. Nếu có lý do hoặc ghi chú xử lý, cần lưu kèm để phục vụ tra cứu.

## 6. Phân quyền theo vai trò

| Vai trò | Quyền liên quan đến vòng đời đơn hàng |
|---|---|
| Khách hàng (`Customer`) | Gửi yêu cầu đặt in; tải lại file khi được yêu cầu; xem và xác nhận báo giá/phiên bản thiết kế cuối; theo dõi trạng thái; gửi yêu cầu hủy khi đơn chưa thanh toán. Khách không được tự cập nhật trạng thái xử lý nội bộ như sản xuất hoặc giao hàng. |
| Nhân viên xử lý đơn (`Staff`) | Tiếp nhận và tra cứu đơn; kiểm tra/duyệt file hoặc yêu cầu chỉnh sửa; lập và điều chỉnh báo giá trước khi khách xác nhận; xác minh thanh toán theo quy trình của nhóm; cập nhật trạng thái sản xuất và giao hàng. |
| Quản trị viên (`Admin`) | Có quyền xử lý đơn tương tự nhân viên, đồng thời giám sát và quản lý toàn bộ đơn hàng. Các thao tác cập nhật trạng thái vẫn phải tuân thủ điều kiện chuyển trạng thái và lưu lịch sử. |

Việc kiểm tra quyền phải được thực hiện ở phía backend, không chỉ ẩn/hiện nút trên giao diện.

## 7. Phân biệt trạng thái đơn hàng và trạng thái thanh toán

Trạng thái đơn hàng và trạng thái thanh toán là hai thông tin khác nhau. Trạng thái đơn hàng phản ánh tiến độ xử lý đơn; trạng thái thanh toán phản ánh tình hình thu tiền. Vì vậy, dữ liệu thanh toán cần được quản lý riêng, ví dụ: `Chưa thanh toán`, `Chờ xác minh`, `Đã xác nhận` và trạng thái hoàn tiền nếu nghiệp vụ phát sinh.

Ví dụ: đơn có thể đã được khách xác nhận báo giá nhưng vẫn chưa thanh toán; hoặc đơn đã thanh toán nhưng nhân viên chưa cập nhật bắt đầu sản xuất. Không được đồng nhất `Đã thanh toán` với `Đang sản xuất`.

## 8. Dữ liệu lịch sử trạng thái

Bảng `OrderStatusHistory` được sử dụng để lưu lại toàn bộ quá trình thay đổi trạng thái đơn hàng. Các thuộc tính tối thiểu đề xuất:

| Thuộc tính | Ý nghĩa |
|---|---|
| `Id` | Khóa chính của bản ghi lịch sử. |
| `OrderId` | Đơn hàng được cập nhật trạng thái. |
| `FromStatus` | Trạng thái trước khi thay đổi; có thể để trống với lần khởi tạo đầu tiên. |
| `ToStatus` | Trạng thái sau khi thay đổi. |
| `ChangedByUserId` | Tài khoản thực hiện thao tác; có thể để trống nếu thao tác do hệ thống tự động thực hiện. |
| `ChangedAt` | Thời điểm thay đổi trạng thái. |
| `Note` | Lý do hoặc ghi chú xử lý, đặc biệt cần thiết khi yêu cầu khách sửa file hoặc khi có thao tác đặc biệt. |

Lịch sử trạng thái cần được ghi cùng giao dịch cập nhật đơn hàng để tránh trường hợp trạng thái đơn đã đổi nhưng lịch sử không được lưu.

## 9. Phạm vi áp dụng vào các chức năng

| Chức năng | Nội dung sử dụng vòng đời trạng thái |
|---|---|
| F15 | Tạo yêu cầu đặt in và khởi tạo đơn ở trạng thái `Chờ duyệt`. |
| F16 | Khách xem và xác nhận báo giá cùng phiên bản thiết kế cuối. |
| F19 | Ghi nhận kết quả thanh toán; chỉ kết quả hợp lệ mới cho phép cập nhật sang `Đã thanh toán`. |
| F20 | Hiển thị trạng thái hiện tại và lịch sử xử lý đơn cho khách hàng. |
| F21 | Kiểm tra điều kiện hủy đơn trước thanh toán theo BR06. |
| F22 | Nhân viên/quản trị viên tiếp nhận, tra cứu và xử lý đơn. |
| F23 | Duyệt file hoặc chuyển đơn sang `Cần sửa file`, kèm lý do. |
| F24 | Lập, điều chỉnh và gửi báo giá; sau khi khách xác nhận thì không tự ý sửa báo giá đã xác nhận. |
| F28 | Cập nhật tiến độ xử lý đơn theo đúng các trạng thái và điều kiện chuyển trạng thái đã quy định. |

## 10. Lưu ý khi triển khai

- Nên tập trung việc đổi trạng thái trong một service nghiệp vụ, ví dụ `OrderStatusService`, thay vì cho nhiều Controller tự gán trạng thái tùy ý.
- Service cần kiểm tra trạng thái hiện tại, vai trò người dùng và điều kiện nghiệp vụ trước khi cập nhật.
- Không nhận trạng thái mới trực tiếp từ dữ liệu gửi lên mà không kiểm tra quyền và tính hợp lệ của chuyển đổi.
- Mỗi lần đổi trạng thái phải lưu `OrderStatusHistory`.
- Các trạng thái hiển thị cho khách cần dùng nhãn tiếng Việt dễ hiểu; mã trạng thái trong code nên thống nhất theo quy ước ở mục 2.

> **Phạm vi cần nhóm xác nhận trước khi code:** Tài liệu phân công quy định nhánh hủy chỉ khi chưa thanh toán (BR06). Quy trình hoàn tiền/hủy đơn sau thanh toán không nằm trong luồng hủy này và cần được nhóm thống nhất riêng nếu muốn triển khai. Việc xác minh thanh toán thủ công hay qua sandbox cũng phải khớp với cách nhóm thực tế triển khai F19.
