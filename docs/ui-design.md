# UI Design – Ichigo Printing

**Dự án:** Ichigo Printing – Website đặt in K-pop goods  
**Giai đoạn:** GD3 – Thiết kế giao diện  
**Mã công việc:** GD3-01  
**Môn học:** Phát triển ứng dụng TMĐT  
**Nhóm:** Nhóm 2  

---

## 1. Mục tiêu và phạm vi thiết kế

Giao diện website Ichigo Printing được thiết kế nhằm hỗ trợ khách hàng tìm kiếm, xem thông tin sản phẩm và tiếp cận dịch vụ đặt in K-pop goods theo yêu cầu. Giao diện hướng đến sự nhất quán, dễ sử dụng, phù hợp với nhóm khách hàng trẻ và cộng đồng người hâm mộ K-pop.

Giao diện cơ sở được xây dựng từ 5 trang HTML hiện có trong thư mục `ecommerce-project/`, sử dụng HTML5, CSS3 và JavaScript. Các trang này được sử dụng làm cơ sở tham khảo về bố cục, thành phần giao diện, màu sắc, typography và tương tác trước khi chuyển đổi sang kiến trúc ASP.NET Core MVC.

**Lưu ý:** Đây là các trang HTML mẫu, chưa phải View MVC. Các chức năng nghiệp vụ nâng cao sẽ được triển khai ở những giai đoạn tiếp theo của dự án.

### 1.1. Tài liệu tham chiếu

- [Mã nguồn giao diện HTML](../ecommerce-project/)
- [CSS dùng chung](../css/style.css)
- [Yêu cầu chức năng](REQUIREMENTS.md)
- [Quy trình nghiệp vụ](business-workflow.md)
- [Figma – GD3-03 Ichigo Printing Customer UI](https://www.figma.com/design/U3Xndxfd41oW8Qqu5kckLd/GD3-03---Ichigo-Printing-Customer-UI?node-id=3-2055)

---

## 2. Danh sách các màn hình giao diện

| STT | Màn hình | File HTML | Mục đích |
|---|---|---|---|
| 1 | Trang chủ | `index.html` | Giới thiệu thương hiệu, dịch vụ và sản phẩm nổi bật |
| 2 | Danh sách sản phẩm | `product.html` | Hỗ trợ tìm kiếm, lọc, sắp xếp và lựa chọn sản phẩm |
| 3 | Chi tiết sản phẩm | `product-detail.html` | Hiển thị thông tin, quy cách tham khảo, giá và số lượng sản phẩm |
| 4 | Giỏ hàng | `cart.html` | Quản lý sản phẩm đã chọn và tổng tiền dự kiến |
| 5 | Giới thiệu | `about.html` | Cung cấp thông tin thương hiệu, quy trình đặt in và thông tin liên hệ |

### 2.1. Trang chủ – Homepage

**File:** [`index.html`](../ecommerce-project/index.html)

Trang chủ là điểm tiếp xúc đầu tiên giữa khách hàng và website, có nhiệm vụ giới thiệu thương hiệu Ichigo Printing, truyền tải thông tin về dịch vụ đặt in và điều hướng khách hàng đến các sản phẩm phù hợp.

Các thành phần chính:

- Header và thanh điều hướng.
- Hero banner giới thiệu dịch vụ.
- Nút điều hướng đến danh sách sản phẩm.
- Khu vực sản phẩm nổi bật.
- Khu vực danh mục sản phẩm.
- Nội dung giới thiệu dịch vụ Ichigo Printing.
- Footer chứa thông tin thương hiệu và liên kết hỗ trợ.

Các thẻ sản phẩm nổi bật được trình bày dưới dạng lưới, bao gồm hình ảnh, tên sản phẩm, giá tham khảo và nút xem chi tiết.

### 2.2. Trang danh sách sản phẩm – Product Listing

**File:** [`product.html`](../ecommerce-project/product.html)

Trang danh sách sản phẩm giúp khách hàng khám phá các sản phẩm đặt in hiện có và tìm kiếm sản phẩm phù hợp với nhu cầu.

Các thành phần chính:

- Header và thanh điều hướng.
- Tiêu đề danh sách sản phẩm.
- Ô tìm kiếm theo tên sản phẩm.
- Bộ lọc danh mục.
- Bộ lọc khoảng giá.
- Công cụ sắp xếp theo giá.
- Nút đặt lại bộ lọc.
- Lưới thẻ sản phẩm.
- Thông báo kết quả tìm kiếm.
- Footer.

Các chức năng tương tác:

- Tìm kiếm theo tên sản phẩm.
- Lọc sản phẩm theo danh mục.
- Lọc sản phẩm theo khoảng giá.
- Sắp xếp theo giá tăng dần hoặc giảm dần.
- Đặt lại điều kiện tìm kiếm và bộ lọc.
- Xem chi tiết sản phẩm.
- Thêm sản phẩm vào giỏ hàng.

Dữ liệu sản phẩm mẫu được lấy từ file `js/data/product.js` và xử lý hiển thị thông qua `js/module/search-filter.js`.

### 2.3. Trang chi tiết sản phẩm – Product Detail

**File:** [`product-detail.html`](../ecommerce-project/product-detail.html)

Trang chi tiết sản phẩm cung cấp thông tin cụ thể về sản phẩm, giúp khách hàng hiểu rõ đặc điểm, quy cách và chi phí tham khảo trước khi thêm vào giỏ hàng.

Các thành phần chính:

- Header và thanh điều hướng.
- Breadcrumb.
- Hình ảnh sản phẩm.
- Tên và danh mục sản phẩm.
- Mô tả sản phẩm.
- Giá tham khảo.
- Thông tin quy cách in tham khảo.
- Bộ điều chỉnh số lượng.
- Tổng tiền tạm tính.
- Nút thêm sản phẩm vào giỏ và xem giỏ.
- Ghi chú về chi phí đặt in.

Trang sử dụng tham số `id` trên URL để xác định sản phẩm cần hiển thị.

Ví dụ:

- `product-detail.html?id=1`: Fabric Slogan.
- `product-detail.html?id=2`: Custom Printed Slogan.
- `product-detail.html?id=3`: Uchiwa Fan.

Các chức năng tương tác:

- Hiển thị thông tin theo ID sản phẩm.
- Tăng hoặc giảm số lượng.
- Giới hạn số lượng tối thiểu là 1.
- Tự động cập nhật tổng tiền tạm tính.
- Thêm sản phẩm vào giỏ hàng.
- Điều hướng đến trang giỏ hàng.
- Hiển thị thông báo khi sản phẩm không tồn tại.

Quy cách in trong phiên bản HTML hiện được trình bày dưới dạng thông tin tham khảo. Chức năng lựa chọn đầy đủ kích thước, chất liệu, số mặt in và tải file thiết kế thuộc phạm vi phát triển ở các giai đoạn tiếp theo.

### 2.4. Trang giỏ hàng – Shopping Cart

**File:** [`cart.html`](../ecommerce-project/cart.html)

Trang giỏ hàng cho phép khách hàng kiểm tra và điều chỉnh các sản phẩm đã lựa chọn trước khi tiếp tục trao đổi về yêu cầu đặt in.

Các thành phần chính:

- Header và badge giỏ hàng.
- Breadcrumb.
- Tiêu đề trang.
- Danh sách sản phẩm trong giỏ.
- Hình ảnh và tên sản phẩm.
- Đơn giá tham khảo.
- Bộ điều chỉnh số lượng.
- Thành tiền của từng sản phẩm.
- Nút xóa sản phẩm.
- Khu vực tóm tắt giỏ hàng.
- Tổng số lượng sản phẩm.
- Tổng tiền dự kiến.
- Nút tiếp tục mua sắm.
- Nút liên hệ tư vấn đặt in.
- Trạng thái giỏ hàng trống.
- Footer.

Dữ liệu giỏ hàng trong phiên bản HTML được lưu trữ bằng `localStorage`, giúp duy trì thông tin khi khách hàng chuyển trang hoặc tải lại trình duyệt.

Tổng tiền trên giỏ hàng chỉ mang tính chất tham khảo. Chi phí đặt in cuối cùng phụ thuộc vào quy cách, số lượng, thiết kế và báo giá được xác nhận.

### 2.5. Trang giới thiệu – About Us

**File:** [`about.html`](../ecommerce-project/about.html)

Trang giới thiệu cung cấp thông tin về thương hiệu Ichigo Printing, dịch vụ đặt in và quy trình thực hiện đơn hàng.

Các thành phần chính:

- Header và thanh điều hướng.
- Nội dung giới thiệu thương hiệu.
- Hình ảnh minh họa sản phẩm.
- Quy trình đặt in.
- Thông tin liên hệ.
- Footer.

Quy trình đặt in được trình bày dưới dạng bốn bước tổng quát:

1. Chọn sản phẩm.
2. Gửi thiết kế.
3. Xác nhận báo giá.
4. Sản xuất và giao hàng.

Đây là phiên bản trình bày rút gọn nhằm giúp khách hàng dễ hiểu quy trình đặt in. Quy trình nghiệp vụ chi tiết được mô tả trong tài liệu `business-workflow.md`.

---

## 3. Sơ đồ điều hướng giao diện

```mermaid
flowchart TD
    A[Trang chủ] --> B[Danh sách sản phẩm]
    A --> C[Chi tiết sản phẩm]
    A --> E[Giới thiệu]
    B --> C
    B -->|Thêm sản phẩm| D[Giỏ hàng]
    C -->|Thêm vào giỏ và xem giỏ| D
    D -->|Tiếp tục mua sắm| B
    D -->|Liên hệ tư vấn đặt in| E
    E --> B
```

Header được sử dụng xuyên suốt các trang nhằm giúp khách hàng dễ dàng chuyển đổi giữa trang chủ, danh sách sản phẩm, trang giới thiệu và giỏ hàng.

---

## 4. Các thành phần giao diện tái sử dụng

### 4.1. Header và thanh điều hướng

Header là thành phần giao diện dùng chung trên toàn bộ website.

Các thành phần bao gồm:

- Logo Ichigo Printing.
- Liên kết Trang chủ.
- Liên kết Sản phẩm.
- Liên kết Giới thiệu.
- Biểu tượng tìm kiếm.
- Biểu tượng giỏ hàng.
- Badge hiển thị số lượng sản phẩm trong giỏ.

Các CSS class chính:

- `.header`
- `.site-header`
- `.header__inner`
- `.logo`
- `.nav`
- `.header__icon`

Các file liên quan:

- `css/style.css`
- `css/header.css`

Khi chuyển sang ASP.NET Core MVC, header có thể được đưa vào `_Layout.cshtml` để sử dụng thống nhất trên các View.

### 4.2. Badge giỏ hàng

Badge giỏ hàng hiển thị tổng số lượng sản phẩm hiện có trong giỏ hàng của khách hàng.

Các thành phần liên quan:

- `.cart-header-link`
- `.cart-badge`
- Thuộc tính `data-cart-count`

File xử lý:

- `css/cart.css`
- `js/module/cart.js`

Badge được cập nhật khi khách hàng thêm sản phẩm, thay đổi số lượng hoặc xóa sản phẩm khỏi giỏ hàng.

### 4.3. Thẻ sản phẩm – Product Card

Thẻ sản phẩm được sử dụng tại trang chủ và trang danh sách sản phẩm.

Cấu trúc cơ bản:

- Hình ảnh sản phẩm.
- Tên sản phẩm.
- Thông tin mô tả ngắn.
- Giá tham khảo.
- Nút xem chi tiết.
- Nút thêm vào giỏ hàng tại các khu vực hỗ trợ.

Các CSS class chính:

- `.product`
- `.product__thumb`
- `.product__body`
- `.product__title`
- `.product__meta`
- `.product__price`
- `.product__footer`

Khi chuyển sang MVC, thẻ sản phẩm có thể được tách thành Partial View nhằm giảm trùng lặp mã nguồn và đảm bảo tính nhất quán.

### 4.4. Bộ lọc sản phẩm – Product Filter

Bộ lọc giúp khách hàng thu hẹp phạm vi tìm kiếm sản phẩm.

Các thành phần:

| Thành phần | ID |
|---|---|
| Tìm kiếm theo tên | `search-input` |
| Lọc danh mục | `category-select` |
| Sắp xếp theo giá | `sort-select` |
| Giá tối thiểu | `min-price` |
| Giá tối đa | `max-price` |
| Đặt lại bộ lọc | `reset-filters` |

Các file liên quan:

- `css/product-filter.css`
- `js/module/search-filter.js`

Bộ lọc sử dụng các thành phần nhập liệu và nút bấm có phong cách thống nhất với giao diện chung.

### 4.5. Danh sách giỏ hàng – Cart Items

Khu vực danh sách giỏ hàng hiển thị các sản phẩm mà khách hàng đã lựa chọn.

Mỗi dòng sản phẩm bao gồm:

- Hình ảnh sản phẩm.
- Tên sản phẩm.
- Đơn giá tham khảo.
- Số lượng.
- Thành tiền.
- Thao tác xóa sản phẩm.

Các CSS class chính:

- `.cart-layout`
- `.cart-products`
- `.cart-items`
- `.cart-item`
- `.cart-item__image`
- `.cart-item__info`
- `.cart-item__subtotal`
- `.cart-qty`
- `.cart-remove`

Phiên bản HTML hiện sử dụng bố cục danh sách kết hợp CSS Grid thay vì phần tử bảng HTML `<table>`.

### 4.6. Tóm tắt giỏ hàng – Cart Summary

Khu vực tóm tắt giỏ hàng hiển thị:

- Tổng số lượng sản phẩm.
- Tổng tiền dự kiến.
- Ghi chú về giá tham khảo.
- Nút liên hệ tư vấn đặt in.

Các CSS class chính:

- `.cart-summary`
- `.cart-summary__row`
- `.cart-summary__total`
- `.cart-summary__note`

### 4.7. Footer

Footer cung cấp thông tin thương hiệu và các liên kết hỗ trợ khách hàng.

Các thành phần chính:

- Tên thương hiệu Ichigo Printing.
- Slogan thương hiệu.
- Liên kết điều hướng.
- Liên kết hỗ trợ.
- Biểu tượng mạng xã hội.
- Thông tin bản quyền.

Các CSS class chính:

- `.footer`
- `.footer__grid`
- `.footer__socials`
- `.footer__bottom`

Footer hiện được sử dụng tại trang chủ, danh sách sản phẩm, giỏ hàng và giới thiệu. Khi chuyển sang MVC, footer sẽ được chuẩn hóa trong Layout dùng chung để đảm bảo tính nhất quán trên toàn bộ website.

### 4.8. Nút bấm – Button

Các nút bấm sử dụng hệ thống CSS dùng chung nhằm duy trì tính nhất quán về màu sắc, kích thước và trạng thái tương tác.

| CSS class | Mục đích |
|---|---|
| `.btn` | Nút hành động chính |
| `.btn--outline` | Nút hành động phụ |
| `.btn--light` | Nút nền sáng |
| `.btn--lg` | Nút kích thước lớn |
| `.btn--sm` | Nút kích thước nhỏ |
| `.btn--block` | Nút chiếm toàn bộ chiều rộng |

---

## 5. Design System

Hệ thống thiết kế được xây dựng dựa trên các biến CSS khai báo trong file `css/style.css`, giúp duy trì sự thống nhất giữa các màn hình.

### 5.1. Color Palette

Màu chủ đạo của Ichigo Printing là đỏ burgundy, kết hợp với các màu nền trung tính và hồng nhạt để tạo giao diện trẻ trung, dễ nhận diện và phù hợp với lĩnh vực đặt in K-pop goods.

| CSS Variable | Mã màu | Mục đích sử dụng |
|---|---|---|
| `--primary` | `#991F37` | Màu thương hiệu, nút chính, giá sản phẩm |
| `--primary-dark` | `#7A1829` | Màu nhấn đậm và trạng thái hover |
| `--primary-light` | `#B8324D` | Màu nhấn sáng và focus |
| `--primary-soft` | `#F8E9EC` | Nền hồng nhạt |
| `--ink` | `#2A1E21` | Văn bản chính |
| `--ink-soft` | `#6B5A5E` | Văn bản phụ |
| `--line` | `#E8DEE0` | Đường viền và phân cách |
| `--bg` | `#FFFFFF` | Nền chính |
| `--bg-alt` | `#FAF6F6` | Nền phụ |
| `--white` | `#FFFFFF` | Màu trắng |
| `--success` | `#2E7D4F` | Trạng thái thành công |
| `--warning` | `#C9821A` | Trạng thái cảnh báo |
| `--danger` | `#C62828` | Trạng thái lỗi |

### 5.2. Typography

Website sử dụng font chữ **Roboto** làm font chính nhằm đảm bảo khả năng đọc, hỗ trợ tiếng Việt và duy trì tính nhất quán trên nhiều thiết bị.

Font được tải từ Google Fonts với các độ đậm:

- 400 – Regular.
- 500 – Medium.
- 700 – Bold.
- 900 – Black.

Font dự phòng:

```css
--font: 'Roboto', system-ui, -apple-system, 'Segoe UI', Arial, sans-serif;
```

Hệ thống kích thước chữ:

| CSS Variable | Giá trị |
|---|---|
| `--fs-xs` | `0.8125rem` |
| `--fs-sm` | `0.9375rem` |
| `--fs-base` | `1rem` |
| `--fs-lg` | `1.125rem` |
| `--fs-xl` | `1.5rem` |
| `--fs-2xl` | `clamp(1.75rem, 3vw, 2.25rem)` |
| `--fs-3xl` | `clamp(2.25rem, 5vw, 3.5rem)` |

Tiêu đề H1 sử dụng độ đậm 900. Các tiêu đề H2, H3 và H4 sử dụng độ đậm 700. Nội dung chính sử dụng line-height 1.65 nhằm cải thiện khả năng đọc.

### 5.3. Layout and Spacing

| Thuộc tính | Giá trị |
|---|---|
| Chiều rộng container tối đa | `1200px` |
| Khoảng cách lề ngang | `20px` |
| Khoảng cách giữa các phần tử grid | `24px` |
| Padding dọc section | `clamp(48px, 7vw, 96px)` |
| Border radius nhỏ | `4px` |
| Border radius mặc định | `8px` |
| Border radius lớn | `14px` |
| Transition mặc định | `0.2s ease` |

Các CSS class hỗ trợ bố cục:

- `.container`
- `.section`
- `.section--alt`
- `.section--primary`
- `.grid`
- `.grid--2`
- `.grid--3`
- `.grid--4`
- `.flex`

### 5.4. Hình ảnh và nhận diện thương hiệu

Logo chính thức của website:

```text
images/logo.png
```

Hình ảnh sản phẩm mẫu:

```text
images/product-1.jpg
images/product-2.jpg
images/product-3.jpg
images/product-4.jpg
images/product-5.jpg
images/product-6.jpg
images/product-7.jpg
images/product-8.jpg
```

Hình ảnh sản phẩm được trình bày nổi bật trong các thẻ sản phẩm và trang chi tiết nhằm hỗ trợ khách hàng nhận diện đặc điểm của từng loại sản phẩm.

---

## 6. Responsive Design

Website sử dụng CSS Flexbox, CSS Grid và Media Queries để điều chỉnh bố cục phù hợp với nhiều kích thước màn hình.

Các breakpoint chính trong CSS dùng chung:

| Breakpoint | Mục đích |
|---|---|
| `992px` | Điều chỉnh số lượng cột và bố cục trên màn hình nhỏ hơn desktop |
| `768px` | Điều chỉnh header và bố cục trên tablet |
| `576px` | Tối ưu giao diện trên thiết bị di động |

Trang giỏ hàng sử dụng thêm các breakpoint `900px` và `600px` để điều chỉnh danh sách sản phẩm và khu vực tổng tiền.

Các nguyên tắc responsive:

- Điều chỉnh số lượng cột của lưới sản phẩm theo chiều rộng màn hình.
- Chuyển bố cục chi tiết sản phẩm từ hai cột sang một cột trên màn hình nhỏ.
- Chuyển khu vực tóm tắt giỏ hàng xuống dưới danh sách sản phẩm khi cần thiết.
- Điều chỉnh khoảng cách, kích thước chữ và hình ảnh.
- Hạn chế tình trạng tràn nội dung theo chiều ngang.
- Duy trì khả năng sử dụng các nút bấm và trường nhập liệu.

Các kích thước màn hình được sử dụng trong kế hoạch kiểm thử HTML:

- Desktop: 1280px.
- Tablet: 768px.
- Mobile: 375px.

---

## 7. Trạng thái tương tác và trải nghiệm người dùng

Giao diện cần duy trì các trạng thái tương tác nhằm cung cấp phản hồi rõ ràng cho khách hàng trong quá trình sử dụng website.

| Trạng thái | Mô tả |
|---|---|
| Default | Trạng thái mặc định của thành phần |
| Hover | Thay đổi màu sắc hoặc hiệu ứng khi đưa chuột vào |
| Active | Hiển thị trạng thái đang được lựa chọn |
| Focus | Làm nổi bật thành phần khi được điều hướng bằng bàn phím |
| Disabled | Vô hiệu hóa thao tác không hợp lệ |
| Success | Thông báo thao tác thành công |
| Error | Thông báo lỗi hoặc dữ liệu không hợp lệ |
| Empty | Hiển thị khi không có sản phẩm hoặc giỏ hàng trống |

Các tình huống tương tác cần được hỗ trợ:

- Không tìm thấy sản phẩm phù hợp.
- Khoảng giá tìm kiếm không hợp lệ.
- Sản phẩm không tồn tại.
- Số lượng sản phẩm đạt giới hạn tối thiểu.
- Thêm sản phẩm vào giỏ hàng thành công.
- Thay đổi số lượng sản phẩm.
- Xóa sản phẩm khỏi giỏ hàng.
- Giỏ hàng đang trống.

---

## 8. Cấu trúc các file giao diện

```text
ecommerce-website-project-gr2/
│
├── ecommerce-project/
│   ├── index.html
│   ├── product.html
│   ├── product-detail.html
│   ├── cart.html
│   └── about.html
│
├── css/
│   ├── style.css
│   ├── header.css
│   ├── product-filter.css
│   ├── product-detail-cart.css
│   ├── cart.css
│   └── about.css
│
├── js/
│   ├── data/
│   │   └── product.js
│   └── module/
│       ├── search-filter.js
│       ├── cart.js
│       ├── cart-list.js
│       └── product-detail-cart.js
│
├── images/
│   ├── logo.png
│   └── product-1.jpg đến product-8.jpg
│
└── docs/
    └── ui-design.md
```

### 8.1. Vai trò của các file CSS

| File | Vai trò |
|---|---|
| `style.css` | Khai báo Design System, màu sắc, typography, bố cục và component dùng chung |
| `header.css` | Định dạng header và thanh điều hướng |
| `product-filter.css` | Định dạng bộ tìm kiếm và lọc sản phẩm |
| `product-detail-cart.css` | Định dạng khu vực số lượng và thao tác thêm giỏ tại trang chi tiết |
| `cart.css` | Định dạng giỏ hàng, badge và các thao tác liên quan |
| `about.css` | Định dạng trang giới thiệu |

### 8.2. Vai trò của các file JavaScript

| File | Vai trò |
|---|---|
| `product.js` | Lưu dữ liệu sản phẩm mẫu |
| `search-filter.js` | Hiển thị, tìm kiếm, lọc và sắp xếp sản phẩm |
| `cart.js` | Quản lý giỏ hàng bằng localStorage và đồng bộ badge |
| `cart-list.js` | Xử lý thêm sản phẩm vào giỏ từ danh sách sản phẩm |
| `product-detail-cart.js` | Xử lý chi tiết sản phẩm, số lượng, tạm tính và thêm vào giỏ |

---

## 9. Thiết kế giao diện trên Figma

Bản thiết kế giao diện khách hàng thuộc công việc GD3-03 được lưu trữ trên Figma.

**Tên thiết kế:** GD3-03 – Ichigo Printing Customer UI

**Link Figma:**

[https://www.figma.com/design/U3Xndxfd41oW8Qqu5kckLd/GD3-03---Ichigo-Printing-Customer-UI](https://www.figma.com/design/U3Xndxfd41oW8Qqu5kckLd/GD3-03---Ichigo-Printing-Customer-UI?node-id=3-2055)

Bản thiết kế Figma là tài liệu tham chiếu trực quan cho quá trình phát triển giao diện khách hàng. Các màn hình khi chuyển đổi sang ASP.NET Core MVC cần được đối chiếu với bản thiết kế này, đồng thời đảm bảo sự nhất quán với nhận diện thương hiệu và yêu cầu nghiệp vụ của dự án.

---

## 10. Định hướng chuyển đổi sang ASP.NET Core MVC

Năm trang HTML hiện có được sử dụng làm giao diện cơ sở cho quá trình phát triển các View trong ASP.NET Core MVC.

Định hướng chuyển đổi dự kiến:

| Thành phần HTML | Thành phần MVC dự kiến |
|---|---|
| Header | Shared Layout |
| Footer | Shared Layout |
| Badge giỏ hàng | Thành phần dùng chung trong Layout |
| Product Card | Partial View |
| Product Filter | Partial View hoặc View |
| Cart Items | Partial View hoặc View |
| Trang chủ | Home View |
| Danh sách sản phẩm | Products Index View |
| Chi tiết sản phẩm | Products Details View |
| Giỏ hàng | Cart Index View |
| Giới thiệu | Home About View |

Khi chuyển đổi sang MVC, nhóm cần:

- Duy trì hệ thống màu sắc và typography hiện có.
- Tách các thành phần lặp lại thành Layout hoặc Partial View phù hợp.
- Sử dụng Razor để hiển thị dữ liệu động.
- Kết nối dữ liệu giao diện với Controller, Model và ViewModel.
- Hạn chế trùng lặp mã nguồn.
- Đảm bảo giao diện responsive.
- Bổ sung các màn hình nghiệp vụ theo tài liệu yêu cầu chức năng.
- Đối chiếu giao diện triển khai với bản thiết kế Figma GD3-03.

Các chức năng nâng cao như lựa chọn quy cách in đầy đủ, tải file thiết kế, xem trước mockup 2D, gửi yêu cầu đặt in, xác nhận báo giá, thanh toán và theo dõi đơn hàng sẽ được thực hiện theo phạm vi và kế hoạch phát triển của dự án.

---

## 11. Kết luận

Giao diện cơ sở của Ichigo Printing gồm năm trang HTML, đáp ứng các nhu cầu cơ bản về giới thiệu thương hiệu, tìm kiếm sản phẩm, xem chi tiết và quản lý giỏ hàng.

Việc xác định các thành phần tái sử dụng, hệ thống màu sắc, typography, bố cục và nguyên tắc responsive giúp nhóm duy trì tính nhất quán trong quá trình phát triển website.

Các trang HTML hiện có cùng với bản thiết kế Figma GD3-03 là cơ sở tham chiếu để nhóm tiếp tục xây dựng và hoàn thiện giao diện trên nền tảng ASP.NET Core MVC.

**Lưu ý:** Tài liệu này mô tả giao diện HTML mẫu và định hướng phát triển, không phải tài liệu xác nhận đã hoàn thành toàn bộ View MVC hoặc các chức năng nghiệp vụ của hệ thống.
