# Phí giao hàng qua Giao Hàng Nhanh (GHN)

**PIC** | Nguyễn Văn Trường

Checkout tính phí giao hàng bằng API của Giao Hàng Nhanh khi ứng dụng có cấu hình `Ghn:Token` và `Ghn:ShopId`. Khi thiếu cấu hình này, checkout giữ cách tính theo bảng `ShippingFees` và quy tắc địa chỉ đã có từ GD5-07.

## Cách hoạt động

1. Khách chọn tỉnh/thành và phường/xã từ danh mục địa chỉ 2 cấp của GHN (34 tỉnh/thành sau sáp nhập ngày 01/07/2025), rồi nhập số nhà, tên đường.
2. Trang checkout gọi `EstimateCarrierShipping`. Server gọi API `v2/shipping-order/fee` của GHN với `is_new_to_address = true`, `to_ward_id_v2` là mã phường/xã và địa chỉ đầy đủ.
3. Khi khách gửi yêu cầu, server kiểm tra lại tỉnh, phường thuộc danh mục GHN và gọi lại API tính phí. Phí trên trình duyệt không được dùng. Đơn lưu `ShippingRegionCodeSnapshot = GHN-<mã phường>` và `ShippingFeeAmountSnapshot` bằng tổng phí GHN trả về.
4. Danh mục tỉnh và phường được giữ trong bộ nhớ máy chủ 12 giờ. Lần gọi lỗi không được lưu để lần sau thử lại.

Khối lượng kiện hàng: danh mục sản phẩm chưa có cân nặng, nên server tính `số lượng × GramsPerItem` (mặc định 100 g), tối thiểu `MinimumWeightGrams` (mặc định 200 g). Có thể đổi hai giá trị này trong `appsettings.json`.

## Cấu hình

Token và ShopId là thông tin bí mật của tài khoản GHN, **không commit vào repository**. Mỗi máy tự đặt bằng biến môi trường trước khi chạy:

```powershell
$env:Ghn__Token = "<token lấy trong trang quản lý tài khoản GHN>"
$env:Ghn__ShopId = "<mã cửa hàng>"
dotnet run
```

`Ghn:BaseUrl` mặc định là môi trường thử nghiệm `https://dev-online-gateway.ghn.vn/shiip/public-api/`. Tài khoản thử nghiệm đăng ký tại `https://5sao.ghn.dev`. Khi chuyển sang tài khoản thật, đổi `BaseUrl` thành `https://online-gateway.ghn.vn/shiip/public-api/` và dùng token của tài khoản thật.

## Giới hạn

- Ứng dụng mới dùng GHN để **tính phí**. Chưa tạo vận đơn GHN và chưa nhận trạng thái giao qua webhook.
- Báo giá (GD5-08) cần lấy phí giao hàng từ `ShippingFeeAmountSnapshot` của đơn khi mã vùng bắt đầu bằng `GHN-`, vì phí này không nằm trong bảng `ShippingFees`.
- Khi GHN không phản hồi, khách không gửi được yêu cầu và được hướng dẫn thử lại. Đơn không bao giờ được tạo với phí tự đoán.

Tài liệu API: [Calculate Fee](https://developer.ghn.vn/en/docs/order/calculate-fee), [Get Province (New)](https://developer.ghn.vn/en/docs/master-data/get-province-new), [Get Ward (New)](https://developer.ghn.vn/en/docs/master-data/get-ward-new).
