# Email thông báo (F36)

Người thực hiện: Nguyễn Văn Trường. Cập nhật 13/12/2026.

## Các email đang gửi

| Sự kiện | Người nhận | Nơi gọi |
|---|---|---|
| Gửi yêu cầu đặt in thành công | Email trên đơn | `CheckoutController.Submit`, chỉ khi đơn mới được tạo |
| Nhân viên gửi báo giá | Email trên đơn | `Admin/QuotesController.Save` |
| Quên mật khẩu | Email tài khoản | `AccountController.ForgotPassword` |
| Đổi hoặc đặt lại mật khẩu | Email tài khoản | `Customer/AccountController.Password`, `AccountController.ResetPassword` |
| Nhân viên từ chối thiết kế (đơn cần chỉnh sửa) | Email trên đơn | `Staff/OrdersController.Review` |
| Nhân viên cập nhật tiến độ (sản xuất, vận chuyển về Việt Nam, về kho, giao hàng, hoàn thành...) | Email trên đơn | `Staff/OrdersController.UpdateProgress` |
| Cập nhật chặng Hàn Quốc cho cả đợt pre-order | Email trên từng đơn | `Staff/PreOrderBatchesController.Progress` |
| Sẵn sàng nhận tại cửa hàng (kèm mã nhận hàng, địa chỉ, giờ nhận) | Email trên đơn | `Staff/OrdersController.UpdateProgress` |
| Tạo vận đơn GHN (đơn chuyển Đang giao hàng) | Email trên đơn | `Staff/OrdersController.CreateShipment` |
| GHN báo đã giao (đơn hoàn thành) | Email trên đơn | `CarrierTrackingSync` (nền, 30 phút) hoặc `Staff/OrdersController.SyncShipment` |
| Khách nhận hàng tại cửa hàng | Email trên đơn | `Staff/OrdersController.ConfirmPickup` |
| Nhân viên đổi thông tin nhận hàng | Email trên đơn | `Staff/OrdersController.UpdateDelivery` |

Email được đưa vào hàng đợi (`MailQueue`) và gửi bởi `MailWorker` chạy nền, nên trang không phải chờ máy chủ email. Gửi lỗi chỉ ghi log, không làm hỏng đơn hàng hay thao tác tài khoản.

## Cấu hình

Không ghi thông tin đăng nhập SMTP vào repository. Đặt biến môi trường trước khi chạy:

```powershell
$env:Email__Host = "smtp.gmail.com"
$env:Email__Port = "587"
$env:Email__UserName = "<địa chỉ Gmail gửi>"
$env:Email__Password = "<mật khẩu ứng dụng 16 ký tự>"
$env:Email__From = "<địa chỉ Gmail gửi>"
# Tùy chọn: địa chỉ công khai dùng trong liên kết của email
$env:Email__PublicBaseUrl = "https://ten-mien-cua-nhom"
```

Với Gmail, cần bật xác minh 2 bước rồi tạo "Mật khẩu ứng dụng"; không dùng mật khẩu đăng nhập Gmail.

Khi chưa đặt `Email__Host`:

- Môi trường Development ghi mỗi email thành tệp `.eml` trong `src/IchigoPrinting/App_Data/MailOutbox` (thư mục đã nằm trong `.gitignore`). Mở tệp bằng Outlook hoặc trình đọc email để xem nội dung.
- Môi trường khác bỏ qua việc gửi và ghi log.

## Quên mật khẩu

- Trang `/Account/ForgotPassword` luôn trả cùng một thông báo, dù email có tài khoản hay không, để không lộ danh sách tài khoản.
- Mỗi email chỉ nhận một liên kết trong 2 phút. Liên kết có hiệu lực 2 giờ và chỉ dùng một lần.
- Liên kết mang mã tài khoản dạng GUID và mã đặt lại, không mang địa chỉ email.
- Đặt lại thành công thì mở khóa tài khoản đang bị khóa do nhập sai mật khẩu.

## Giới hạn

- Hàng đợi nằm trong bộ nhớ: email chưa gửi sẽ mất nếu ứng dụng dừng giữa chừng.
- Chưa có email xác nhận địa chỉ email khi đăng ký.
- Thông báo trong website (chuông thông báo, GD5-18) vẫn là kênh chính; email là kênh bổ sung.
