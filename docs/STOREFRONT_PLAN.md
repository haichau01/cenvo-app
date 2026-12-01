# Kế hoạch: Trang bán hàng cho khách (Cenvo Shop)

> Trạng thái: **bản nháp, đã chốt một phần (mục 0), còn câu hỏi ở mục 9**. Code là nguồn sự thật; kế hoạch này bám vào các module hiện có.

## 0. Quyết định đã chốt (2026-11-30)

| Chủ đề | Quyết định |
|---|---|
| Giao hàng | **Shipper của quán** (cả cà phê và gia dụng), không dùng Ahamove/Grab/GHN |
| Thanh toán | **VietQR có ngay từ MVP**, song song với trả khi nhận/tại quầy |
| QR tại bàn | Món khách gọi **chờ thu ngân duyệt** rồi mới vào bếp |
| Đặt lịch rửa xe | **Có đặt cọc** (chuyển khoản VietQR) |
| Gia dụng | **Chỉ nội thành hoặc nhận tại cửa hàng**, không giao toàn quốc |
| App khách | **App riêng** `shop/`, domain riêng |
| Tài khoản khách | MVP **không cần đăng nhập** (SĐT + mã theo dõi); OTP để S7 |
| Xác nhận chuyển khoản | **Thu ngân tự bấm** "Đã nhận chuyển khoản" (không dùng webhook SePay/Casso ở MVP) |
| Tài khoản nhận tiền | **Một tài khoản ngân hàng chung** cho cả chuỗi |
| Hiển thị online | Cờ `ShowOnline` trên sản phẩm, **mặc định bật cho mọi sản phẩm** (cà phê và gia dụng); quản lý tắt món không muốn bán online |
| Ảnh sản phẩm | **Có tải ảnh lên** từ S1 (màn "Bán online" của quản lý) |
| QR gọi món tại bàn (S3) | Khách **trả tại quầy cuối bữa**; mã QR của bàn **đổi sau mỗi lần thanh toán** (và khi bàn trống vì hủy/chuyển bàn) |
| Cà phê lấy tại quán (S2) | Khách chọn **VietQR hoặc trả tại quầy**. VietQR: **khách chuyển khoản ngay khi đặt**, thu ngân bấm "Đã nhận tiền" → hóa đơn đã thanh toán → pha chế; nếu phải từ chối sau khi khách đã trả → ghi "cần hoàn tiền" và đánh dấu khi đã hoàn. Lấy **sớm nhất có thể**. **Có topping** |
| Giá gia dụng online | **Giá lẻ của chi nhánh** (giá chi nhánh nếu có, không thì giá mặc định); không áp giá nhóm khách |

## 1. Mục tiêu

Một trang **dành cho khách hàng** (khác hẳn UI nội bộ cho nhân viên), gồm 3 phần:

| Phần | Khách làm được gì |
|---|---|
| **Cà phê** | Xem quán (ảnh, giờ mở cửa, bản đồ, khu vực bàn), xem menu có ảnh/topping; đặt trước lấy tại quán; đặt giao tận nơi; quét QR tại bàn để gọi món |
| **Rửa xe** | Xem bảng giá theo loại xe, gói thành viên; đặt lịch theo khung giờ; theo dõi xe đang rửa (realtime); xem lịch sử, lượt gói còn lại |
| **Gia dụng** | Xem danh mục, tìm/lọc, chi tiết sản phẩm (ảnh, thông số, bảo hành); giỏ hàng, đặt giao/nhận tại cửa hàng; theo dõi đơn; tra cứu bảo hành theo serial/SĐT |

Nguyên tắc liên thông vẫn giữ: **đơn online không tự trừ kho**. Đơn online chỉ là *yêu cầu*; khi nhân viên xác nhận, hệ thống tạo chứng từ nội bộ có sẵn (`CafeOrder`, `WashTicket`, `RetailInvoice`) → kho, hoa hồng, giờ chạy thiết bị chạy đúng luồng hiện tại.

## 2. Kiến trúc tổng thể

```
khách ─► shop.cenvo.vn (SPA khách, Vite)        nhân viên ─► app.cenvo.vn (SPA nội bộ hiện tại)
              │  /api/shop/*  (public + JWT khách)              │  /api/*  (JWT nhân viên)
              ▼                                                  ▼
        Cenvo.Api ── Cenvo.Modules.Storefront ──(Contracts)──► Cafe / CarWash / Retail / Catalog / Organization
                         OnlineOrder, WashBooking, ShopAccount      tạo CafeOrder / WashTicket / RetailInvoice khi xác nhận
```

### Backend — module mới `Cenvo.Modules.Storefront`
- Nằm **cuối chuỗi phụ thuộc** (phụ thuộc Organization, Catalog, Inventory, Cafe, CarWash, Retail; không module nào phụ thuộc ngược lại).
- Entity:
  - `OnlineOrder` (`IBranchScoped`, `[Timestamp] Version`): `Kind` (Cafe / Retail), `Fulfillment` (Pickup / Delivery / AtTable), `Status` (Pending → Confirmed → Preparing → Ready/Delivering → Completed | Rejected | Cancelled), khách, địa chỉ, phí giao, dòng hàng chụp giá, `TrackingToken` (ngẫu nhiên, không đoán được), `LinkedDocumentId` (id `CafeOrder`/`RetailInvoice` sau khi xác nhận). Mã `DH` qua `IDocumentNumberGenerator`.
  - `WashBooking` (`IBranchScoped`): biển số, loại xe, dịch vụ chọn, khung giờ, trạng thái (Booked → CheckedIn → NoShow | Cancelled), `LinkedTicketId`.
  - `BookingSlotSettings` theo chi nhánh: độ dài khung, số xe tối đa/khung (≈ số làn), giờ mở cửa.
  - `ShopAccount` (giai đoạn sau): SĐT đã xác thực OTP; tra khách `Customer` (rửa xe) và `RetailCustomer` theo SĐT — **không gộp** hai bảng khách (đúng quy tắc GĐ3).
- Module nguồn mở **interface nhỏ trong `Contracts/`** để Storefront gọi khi xác nhận đơn, ví dụ `ICafeOrderIntake.CreateFromOnline(...)`, `IWashTicketIntake`, `IRetailInvoiceIntake`, và các query công khai `IPublicMenuQuery`, `IPublicWashPriceQuery`, `IPublicCatalogQuery`.
- Trạng thái chứng từ nội bộ đổi (đã pha xong, xe rửa xong…) → domain event → handler ở Storefront cập nhật `OnlineOrder`/`WashBooking` + đẩy SignalR cho khách.

### API công khai `/api/shop/*`
- Đọc (menu, bảng giá, sản phẩm, chi nhánh): `AllowAnonymous`, cache ngắn (output cache 30–60s), DTO **riêng cho khách**: không giá vốn, không tồn kho chính xác (chỉ `Còn hàng / Sắp hết / Hết hàng`), không dữ liệu nội bộ.
- Ghi (đặt đơn, đặt lịch): rate limit theo IP + SĐT, kiểm tra giá/khuyến mãi **ở server** (không tin giá từ client), idempotency key chống bấm đúp.
- Chi nhánh: khách không có `BranchId` trong JWT → endpoint nhận `branchId` tường minh, chạy trong `CurrentUser.RunAs(SystemUser.ForBranch(id))` để global filter vẫn đúng; kiểm tra chi nhánh tồn tại và đang nhận đơn online.
- Xác thực khách: **scheme JWT riêng** (audience `shop`), policy nhân viên không bao giờ chấp nhận token khách và ngược lại. Theo dõi đơn không cần đăng nhập: `GET /api/shop/orders/{trackingToken}`.
- Realtime: hub `/hubs/shop` — khách chỉ join nhóm theo `trackingToken` của mình; nhân viên nhận đơn mới qua hub nội bộ (mở rộng `KitchenHub`/`WashHub` hoặc hub `OnlineOrderHub`).

### Frontend — app khách riêng
- Đề xuất **app Vite thứ hai** `shop/` (cạnh `frontend/`), không nhét vào SPA nội bộ: bundle nhỏ, không lộ route/quyền nội bộ, deploy domain riêng, có thể prerender trang menu/sản phẩm cho SEO.
- Dùng lại: Tailwind v4 + shadcn/ui, token màu từ design system, `lib/format.ts`, `plate.ts`, client API sinh từ Swagger (lọc tag `Shop`).
- Mobile-first (khách chủ yếu dùng điện thoại); điều hướng dưới đáy: **Cà phê · Rửa xe · Gia dụng · Đơn của tôi**.
- Giỏ hàng **tách theo phần** (cà phê giao trong ~30 phút từ chi nhánh, gia dụng giao/ship khác hẳn) — một khách, nhiều giỏ, lưu `localStorage`.

Route dự kiến:
```
/                          trang chủ: chọn chi nhánh gần nhất, 3 lối vào
/ca-phe                    menu + giới thiệu quán     /ca-phe/mon/:id   chi tiết món, topping
/ca-phe/gio-hang           chọn Lấy tại quán | Giao tận nơi
/ban/:qrToken              gọi món tại bàn (QR dán trên bàn)
/rua-xe                    bảng giá theo loại xe, gói thành viên
/rua-xe/dat-lich           chọn dịch vụ → loại xe/biển số → ngày giờ → xác nhận
/gia-dung                  danh mục, lọc, tìm         /gia-dung/:slug  chi tiết
/gia-dung/gio-hang         /bao-hanh  (tra cứu theo serial/SĐT)
/don/:trackingToken        theo dõi đơn/lịch (realtime)
/tai-khoan                 (GĐ sau) lịch sử đơn, xe, gói rửa xe
```

### Phía nội bộ (bổ sung vào app hiện tại)
- Màn **"Đơn online"**: hộp đơn mới (âm báo + SignalR), Xác nhận / Từ chối (có lý do), in phiếu, gán shipper.
- Rửa xe: lịch đặt trong ngày hiện ở màn hàng chờ; nút **"Khách đã đến"** → tạo `WashTicket` từ booking.
- Thiết lập: bật/tắt nhận đơn online theo chi nhánh, giờ nhận đơn, phí giao, bán kính giao, khung giờ đặt lịch, in QR bàn.

## 3. Dữ liệu cần bổ sung vào module hiện có

| Module | Thêm |
|---|---|
| Organization `Branch` | Giờ mở cửa, tọa độ, ảnh quán, mô tả, `AcceptsOnlineOrders` |
| Catalog `Product` | `Description`, nhiều ảnh (bảng `ProductImage`), `Slug`, thông số (JSON key–value) cho gia dụng |
| Cafe `CafeItem` | `ShowOnline`, có thể tạm hết món (`IsSoldOutToday`) |
| Cafe `OrderType` | Thêm `Delivery` (hiện chỉ DineIn/TakeAway) hoặc giữ TakeAway + cờ nguồn `Source = Online` |
| Cafe `DiningTable` | `QrToken` (xoay được khi lộ) |
| CarWash `WashOffering` | `ShowOnline`, thời lượng dự kiến (phút) để tính khung giờ |
| Retail | `ShowOnline` theo sản phẩm; giá online = giá lẻ mặc định (không dùng giá nhóm) |

Mỗi thay đổi entity theo `/cenvo-db-migration` (cột mới nullable/default, không phá dữ liệu đang chạy).

## 4. Thanh toán (VietQR từ MVP)

**Cách khách trả:** trả khi nhận / tại quầy, hoặc **VietQR** (bắt buộc với tiền cọc đặt lịch rửa xe).

**VietQR:**
- Chuỗi QR theo chuẩn EMVCo/NAPAS **tự sinh ở server** (hàm thuần `VietQrPayload.Build(bank, account, amount, content)`, có unit test checksum CRC), không gọi dịch vụ ngoài để vẽ QR. **Một tài khoản nhận chung cho cả chuỗi**, cấu hình trong thiết lập chung (chỉ chủ quán sửa); vì tài khoản chung nên mã đơn trong nội dung CK là thứ duy nhất phân biệt chi nhánh → thu ngân chỉ thấy và xác nhận đơn của chi nhánh mình.
- Nội dung chuyển khoản = mã đơn/mã lịch (`DH...`, `DL...`) để đối soát.
- Mỗi đơn có `PaymentIntent` (số tiền, mã, hạn 15 phút, trạng thái Pending → Paid | Expired). Hết hạn mà chưa trả → đơn tự hủy, khung giờ được nhả.
- **Xác nhận đã nhận tiền: thu ngân bấm tay** "Đã nhận chuyển khoản" sau khi xem app ngân hàng. Ghi lại ai xác nhận, lúc nào, số tiền; cần quyền thu ngân/quản lý của đúng chi nhánh; một `PaymentIntent` chỉ xác nhận được một lần (chống bấm đúp bằng `Version`). Màn "Chờ xác nhận CK" hiện mã đơn + số tiền to, dễ đối chiếu với tin báo ngân hàng.
- Webhook SePay/Casso: để S7 nếu cần tự động.

**Ghi nhận tiền** (giữ đúng sổ sách hiện tại):
- Đơn cà phê / gia dụng trả trước bằng VietQR: khi thu ngân xác nhận đơn → tạo `CafeOrder` / `RetailInvoice` kèm một dòng thanh toán `Transfer` đúng số tiền đã nhận → vào ca/sổ quỹ ngân hàng như thanh toán chuyển khoản thường.
- **Tiền cọc rửa xe** là tiền nhận *trước khi có phiếu*: lưu ở `WashBooking.Deposit` (đã nhận, lúc nào, mã giao dịch). Khi "Khách đã đến" → tạo `WashTicket` và trừ cọc như một `WashPayment` loại Transfer. Vắng mặt / hủy → xử lý theo chính sách cọc (mục 9) và ghi vào sổ quỹ bằng `CashEntry` có lý do — không để tiền "treo".
- Báo cáo thêm: tổng cọc đang giữ, cọc đã trừ, cọc bị mất, cọc đã hoàn.

Cổng VNPay/MoMo: để sau, cần `/cenvo-security` riêng.

## 4b. Giao hàng bằng shipper của quán

- Một màn cho shipper (điện thoại, trong app nội bộ): danh sách đơn được giao, địa chỉ + nút mở Google Maps, gọi khách, "Đã lấy hàng" → "Đã giao" / "Giao không thành" (lý do), thu tiền COD.
- Shipper là nhân viên (`Employee`) có vai trò mới `Shipper` (hoặc thu ngân kiêm). COD shipper thu nộp vào ca thu ngân khi về (đối chiếu "tiền shipper đang giữ").
- Vùng giao: danh sách **quận/phường nội thành** theo chi nhánh (đơn giản, không cần tính km). Phí giao theo vùng, miễn phí từ X đồng (mục 9).
- Gia dụng: thêm lựa chọn **nhận tại cửa hàng**; giao nội thành dùng cùng luồng shipper.

## 5. Bảo mật & chống lạm dụng (bắt buộc trước khi mở public)

- Token khách ≠ token nhân viên (scheme/audience riêng); không endpoint nội bộ nào `AllowAnonymous` thêm.
- Không lộ: giá vốn, tồn kho số, tên/SĐT nhân viên, dữ liệu chi nhánh khác.
- `trackingToken` ≥ 128 bit ngẫu nhiên; QR bàn là token xoay được, không phải `TableId`.
- Rate limit đặt đơn/đặt lịch theo IP + SĐT; giới hạn đơn chờ trên mỗi SĐT; captcha nhẹ khi vượt ngưỡng; (GĐ sau) OTP cho đơn giao hàng.
- Giá, phí giao, tổng tiền tính lại ở server; chụp giá vào dòng đơn.
- CORS thêm domain shop; ảnh upload chỉ qua nội bộ.
- **Trước khi mở public sau reverse proxy:** bật `UseForwardedHeaders` với `KnownProxies` đúng IP proxy. Nếu không, mọi khách chung một IP (của proxy) → chung một hạn mức `PublicShop` 120 lượt/phút → trang khách nghẽn. Không tin `X-Forwarded-For` từ mọi nguồn (khách giả IP để né rate limit).

## 6. Giai đoạn triển khai

Mỗi giai đoạn một nhánh `feat/shop-<tên>`, kết thúc bằng `/cenvo-security` + `/cenvo-review`, build + test qua.

| GĐ | Nội dung | Tiêu chí kiểm chứng |
|---|---|---|
| **S0** ✅ | Design system cho khách (`references/storefront.md`); app `shop/` (:5180, chọn chi nhánh, 4 tab); module Storefront + `GET /api/shop/branches`; rate limit `PublicShop` theo IP; Swagger riêng `/swagger/shop` để app khách chỉ sinh kiểu của API công khai. Scheme JWT khách **dời sang S7** (MVP không đăng nhập) | Test: khách xem chi nhánh chỉ có id/tên/địa chỉ/SĐT; API nội bộ trả 401 khi không đăng nhập; tài liệu Swagger shop chỉ chứa `/api/shop/*`. Ảnh 390×844 không tràn ngang |
| **S1** ✅ | **Trang xem:** menu cà phê theo giá chi nhánh (`/branches/{id}/cafe-menu`), bảng giá rửa xe + gói (`/car-wash`), danh mục gia dụng + chi tiết + nhóm (`/branches/{id}/products`); khách xem theo chi nhánh chạy dưới `ShopVisitor` (không vai trò). Sản phẩm thêm `ShowOnline` (mặc định bật), `Description`, ảnh tải lên (≤ 1 MB, kiểm byte đầu, phục vụ công khai `/api/shop/products/{id}/image`). App nội bộ: màn **Bán online** (`/ban-online`, quản lý) | 14 test mới: ảnh không bị hạn mức API chặn, giá theo chi nhánh, ẩn online vẫn còn trên POS, gia dụng chỉ có trạng thái tồn (không số lượng/giá vốn), chi nhánh lạ 404, tải ảnh (thu ngân 403, không phải ảnh 400), mô tả quá dài 400, quy tắc trạng thái tồn. Ảnh 390×844 không tràn. Chưa đo Lighthouse |
| **S2** ✅ | **VietQR + cà phê lấy tại quán:** tài khoản nhận tiền chung (Thiết lập, chủ quán); mã VietQR (EMVCo, tự sinh ở server); khách chọn món + topping, trả tại quầy hoặc chuyển khoản ngay khi đặt; thu ngân nhận đơn / "Đã nhận tiền" → hóa đơn mang đi (giá chụp lúc khách đặt) gửi pha chế, chuyển khoản ghi vào ca; từ chối sau khi đã nhận tiền → cần hoàn, **chỉ quản lý** đánh dấu đã hoàn; khách theo dõi đơn (hỏi lại mỗi 10 giây), hủy khi quán chưa nhận; thu ngân nhận realtime + số đơn chờ trên thanh Cà phê. Chống lạm dụng: 10 lượt đặt/phút/IP, tối đa 3 đơn chờ mỗi SĐT, gửi trùng trả lại đơn cũ | 13 test tích hợp + 5 unit (VietQR/CRC). Chạy thật trên trình duyệt: đặt → QR → thu ngân xác nhận → hóa đơn HD… → khách thấy "Đang pha" |
| **S3** ✅ | **QR gọi món tại bàn, thu ngân duyệt:** mỗi bàn có mã bí mật 128 bit trong QR (`/ca-phe/ban/{chiNhánh}/{mã}` trên app khách); khách chọn món + topping, tên không bắt buộc, không cần SĐT, trả tại quầy cuối bữa; yêu cầu vào hộp "Đơn online" của thu ngân → "Duyệt món" → thêm thành dòng riêng vào hóa đơn đang mở của bàn (chưa có thì mở mới) và **chỉ các món đó** gửi pha chế. Bàn trống (thanh toán xong, hủy hóa đơn, chuyển/gộp sang bàn khác) → **mã tự đổi**, yêu cầu còn chờ của mã cũ tự bị từ chối. Quản lý in thẻ QR (`/in/ma-qr-ban`, từ màn Bán online) và có nút "Đổi mã". Tối đa 5 yêu cầu chờ mỗi bàn | 5 test tích hợp: món chưa duyệt không lên màn pha chế, món thu ngân chưa gửi không bị gửi theo; thanh toán / hủy / chuyển bàn đều đổi mã, QR cũ bị từ chối; khách chỉ thấy tên bàn và món mình gọi; QR chỉ dùng được ở đúng chi nhánh; thu ngân không xem/đổi được mã. Chưa chụp màn hình (phiên không có trình duyệt) |
| **S4** | **Đặt lịch rửa xe có cọc**: chọn khung → trả cọc VietQR → giữ chỗ; "Khách đã đến" → `WashTicket` trừ cọc; vắng mặt/hủy theo chính sách cọc; tra gói thành viên theo SĐT | Chưa trả cọc trong hạn → nhả khung; không đặt quá sức chứa; cọc luôn kết thúc ở đúng 1 trạng thái (trừ vào phiếu / hoàn / mất) và có bút toán sổ quỹ; hoa hồng/hóa chất chạy như phiếu thường |
| **S5** | **Giao cà phê bằng shipper của quán**: vùng giao nội thành, phí theo vùng, màn shipper, COD nộp ca | Địa chỉ ngoài vùng bị từ chối; phí giao tính ở server; tiền COD shipper giữ khớp khi nộp ca |
| **S6** | **Gia dụng online nội thành / nhận tại cửa hàng**: giỏ, đặt hàng, xác nhận → `RetailInvoice` (chọn serial lúc xác nhận), giao bằng shipper S5, tra cứu bảo hành | Serial chỉ chọn khi xác nhận; hủy trước xác nhận không đụng kho; không có lựa chọn giao ngoài nội thành |
| **S7** | Tài khoản khách (OTP), lịch sử; (tùy chọn) webhook SePay/Casso tự xác nhận chuyển khoản; tích điểm | Không thể xem đơn của SĐT khác; webhook giả / gửi lặp bị từ chối |

VietQR đi trước (S2) vì cả đặt cọc rửa xe (S4) và đơn trả trước đều cần.

## 7. Ước lượng thô

S0: 2–3 ngày · S1: 4–5 ngày · S2: 5–6 ngày · S3: 2–3 ngày · S4: 5 ngày · S5: 3–4 ngày · S6: 5–6 ngày · S7: 6–8 ngày.

## 8. Rủi ro

- **Đơn ảo / spam** đặt lịch chiếm khung → rate limit, giới hạn đơn chờ/SĐT, OTP ở S7.
- **Hết món/hết hàng** sau khi khách đặt → nhân viên từ chối có lý do; cờ tạm hết món trong ngày.
- **SEO** của SPA yếu → prerender trang menu/sản phẩm; nếu SEO là ưu tiên số 1, cân nhắc SSR riêng cho `shop` (quyết định ở S0).
- **Đụng hiệu năng POS** → API shop đọc qua cache, ghi chỉ tạo `OnlineOrder` nhẹ; tạo chứng từ nội bộ chỉ khi xác nhận.

## 9. Câu hỏi còn mở

Câu 1–4 cũ (app riêng, không đăng nhập, thu ngân bấm tay, tài khoản chung) đã chốt — xem mục 0. Đủ để bắt đầu S0–S2.

**Cần trước S3–S4:**
5. ~~**QR tại bàn**~~ — chốt 2026-12-01: trả tại quầy cuối bữa; mã đổi sau mỗi lần bàn thanh toán (S3).
6. **Cọc rửa xe**: bao nhiêu (số tiền cố định hay % giá dịch vụ)? Khách đến muộn quá bao nhiêu phút thì tính vắng? Vắng mặt thì **mất cọc**, hay hoàn? Hủy trước bao lâu thì được hoàn cọc? Tiền cọc bị mất tính vào doanh thu chi nhánh?
7. **Khung giờ**: mỗi khung nhận bao nhiêu xe (= số làn?) và dài bao lâu (30/60 phút)?

**Cần trước S5–S6:**
8. **Phí giao**: đồng giá, theo vùng (quận/phường), miễn phí từ X đồng? Đơn tối thiểu?
9. **Shipper**: nhân viên chuyên giao (vai trò mới) hay thu ngân/phục vụ kiêm?
10. **Gia dụng**: giá online = giá lẻ mặc định (không áp giá nhóm khách)?

**Khác:**
11. **Khuyến mãi online** (mã giảm giá, giá riêng online) có trong phạm vi không?
12. **SEO** có quan trọng (khách tìm thấy trên Google) hay chủ yếu chia sẻ link/QR?
