# Giao hàng: Giao Hàng Nhanh (GHN), nhận tại cửa hàng, chặng Hàn Quốc

**PIC** | Nguyễn Văn Trường

Mọi nơi tính phí giao hàng (checkout, khách đổi địa chỉ BR08, nhân viên đổi địa chỉ, báo giá) dùng chung một dịch vụ `ShippingPricing`. Bảng `ShippingFees`, `ShippingRegionResolver` và quy tắc địa chỉ theo quận trong `appsettings.Development.json` đã được gỡ bỏ (14/12/2026).

## Phạm vi phí

- Phí trên website là **chặng trong nước**: từ kho TP.HCM đến khách. Chặng Hàn Quốc về Việt Nam đã nằm trong giá sản phẩm của báo giá.
- Hai cách nhận (`Orders.DeliveryMethod`):
  - **Giao tận nơi** (`HomeDelivery`): phí lấy từ GHN.
  - **Nhận tại cửa hàng** (`StorePickup`): phí 0, chỉ cho phường thuộc **nội thành TP.HCM cũ**. Mặc định là 78 phường hình thành từ các quận nội thành trước sáp nhập (Nghị quyết 1685/NQ-UBTVQH15, mục 1 đến 78). Không gồm xã thuộc Củ Chi, Hóc Môn, Bình Chánh, Nhà Bè, Cần Giờ và khu vực Bình Dương, Bà Rịa Vũng Tàu cũ. Admin sửa danh sách trên Admin > Giao hàng.
- Địa chỉ cửa hàng là địa chỉ minh họa (Admin > Giao hàng). Địa chỉ này chỉ hiện trong email, báo giá và trang đơn.

## Cách tính phí (`ShippingPricing.PriceAsync`)

1. Khách chọn tỉnh/thành và phường/xã từ danh mục 2 cấp của GHN (`v3/master-data/province/all`, `v3/master-data/ward/all-by-province-id`). Danh mục được giữ 12 giờ trong bộ nhớ và lưu ra đĩa (`App_Data/GhnCache`, không commit) để dùng khi GHN lỗi.
2. Server gọi `v2/shipping-order/fee` với `is_new_to_address = true`, `to_ward_id_v2` và địa chỉ đầy đủ. Đơn lưu:
   - `ShippingRegionCodeSnapshot = GHN-<mã phường>`;
   - `ShippingFeeOriginalSnapshot`: phí GHN;
   - `ShippingFeeAmountSnapshot`: phí khách trả sau hỗ trợ;
   - `CarrierProvinceId`, `CarrierWardId`.
3. **Phí dự phòng tự động:** khi GHN không phản hồi hoặc chưa cấu hình mà địa chỉ vẫn hợp lệ theo danh mục đã lưu, server dùng phí dự phòng nội thành hoặc nơi khác (Admin > Giao hàng), lưu mã `EST-<mã phường>` và `ShippingFeeIsEstimate = true`. Khi nhân viên gửi báo giá, hệ thống thử lấy lại phí thật từ GHN. Đây không phải công tắc của admin.
4. Phí trên trình duyệt không bao giờ được dùng. Server luôn tính lại khi lưu.

Dịch vụ GHN (đã kiểm chứng trên môi trường thử 14/12/2026 bằng `v2/shipping-order/available-services`, `from_district` của shop): chỉ có "Hàng nhẹ" (`service_type_id` 2) và "Hàng nặng" (5). Hệ thống tự chọn theo khối lượng (dưới 20 kg là hàng nhẹ), không cho khách chọn dịch vụ.

Khối lượng: `số lượng × GramsPerItem` (100 g), tối thiểu `MinimumWeightGrams` (200 g), cấu hình trong `appsettings.json`.

## Chương trình miễn phí giao hàng (`FreeShippingPrograms`)

Mỗi chương trình gồm:

- tên;
- tiền hàng tối thiểu;
- hỗ trợ tối đa (để trống thì miễn toàn bộ phí);
- chỉ nội thành hay mọi tỉnh;
- thời gian hiệu lực theo ngày Việt Nam;
- bật/tắt.

Quy tắc:

- **Báo giá quyết định:** tiền hàng của báo giá (trước mã giảm giá) được so với mức tối thiểu tại thời điểm gửi báo giá. Báo giá ghi `ShippingSupportAmount` và ghi chú tên chương trình. `ShippingFeeAmount` là phí sau hỗ trợ.
- Ở checkout chỉ hiện mức dự kiến theo giá tham khảo, kèm gợi ý "Mua thêm X ₫ để được hỗ trợ".
- Nhiều chương trình cùng thỏa: áp dụng chương trình giảm nhiều nhất. Không cộng dồn.
- Không áp dụng cho nhận tại cửa hàng (phí đã là 0).

## Đổi thông tin nhận hàng (BR08)

| Ai | Khi nào | Phí |
|---|---|---|
| Khách | Chờ duyệt, Cần chỉnh sửa, Chờ xác nhận báo giá; chưa có giao dịch | Tính lại; báo giá đang mở bị thay thế, đơn về Chờ duyệt |
| Nhân viên | Như trên | Như trên |
| Nhân viên | Đã thanh toán đến Đã về kho TP.HCM (và Tạm giữ) | Giữ phí đã chốt trong báo giá; lịch sử ghi phí theo địa chỉ mới và phần chênh lệch để Ichigo xử lý |

Nhân viên đổi trên trang Staff > Đơn hàng > chi tiết, mục Giao hàng. Khách nhận email "Đã cập nhật thông tin nhận hàng". Trang lập báo giá chỉ hiển thị thông tin giao hàng của đơn, không còn ô sửa địa chỉ riêng.

## Hành trình sau thanh toán

`Paid → Batched → InProduction → InTransitToVietnam → ArrivedAtWarehouse → Shipping | ReadyForPickup → Completed`

- Mỗi bước ghi `OrderStatusHistory`, nên khách nhận thông báo GD5-18 và email.
- Ba bước chặng Hàn Quốc cập nhật được cho **cả đợt** tại Staff > Đợt pre-order > chi tiết (đợt đã đóng). Đơn không ở bước liền trước được giữ nguyên.
- **Giao tận nơi:** ở "Đã về kho TP.HCM", nhân viên bấm "Tạo vận đơn Giao Hàng Nhanh" (`v2/shipping-order/create`). Shop trả phí (`payment_type_id` 1), không thu hộ (`cod_amount` 0), cho xem hàng. Đơn chuyển "Đang giao hàng" với mã vận đơn và ngày dự kiến của GHN. Vẫn nhập tay được mã vận đơn nếu giao bằng cách khác.
- **Theo dõi:** `CarrierTrackingSync` đọc `v2/shipping-order/detail` mỗi 30 phút, hoặc khi nhân viên bấm "Cập nhật trạng thái từ Giao Hàng Nhanh". GHN báo `delivered` thì đơn tự hoàn thành và khách nhận email.
- **Nhận tại cửa hàng:** chuyển sang "Sẵn sàng nhận tại cửa hàng" sinh mã 6 chữ số gửi qua email, kèm địa chỉ và giờ nhận. Nhân viên nhập mã khách đưa để hoàn thành đơn; so sánh bằng thời gian cố định.

## Cấu hình

Token và ShopId là thông tin bí mật, **không commit**. Mỗi máy đặt bằng biến môi trường:

```powershell
$env:Ghn__Token = Read-Host "GHN token"
$env:Ghn__ShopId = Read-Host "GHN ShopId"
dotnet run
```

`Ghn:BaseUrl` mặc định là môi trường thử `https://dev-online-gateway.ghn.vn/shiip/public-api/` (không phát sinh chi phí). Máy chưa đặt biến vẫn đặt đơn được nếu đã có danh mục lưu trên đĩa; phí là phí dự phòng.

Tài liệu API: [Calculate Fee](https://developer.ghn.vn/en/docs/order/calculate-fee), [Create Order](https://developer.ghn.vn/en/docs/order/create-order), [Order Info](https://developer.ghn.vn/en/docs/order/order-info), [Get Province (New)](https://developer.ghn.vn/en/docs/master-data/get-province-new), [Get Ward (New)](https://developer.ghn.vn/en/docs/master-data/get-ward-new).
