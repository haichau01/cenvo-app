# Tiến độ refactor Clean Code + SOLID: backend GĐ1

> Cập nhật: 2026-11-27. Plan: `docs/PLAN.md`.

## Trạng thái hiện tại: ✅ REFACTOR GĐ1 HOÀN TẤT

- `dotnet build`: 0 lỗi, 0 cảnh báo.
- `dotnet test`: **28/28 qua**, gồm 16 unit test và 12 integration test. 2 test cô lập chi nhánh từng hỏng nay đã qua.
- Ngày 2026-11-27 làm thêm:
  - Viết lại `Program.cs` và `DataSeeder.cs`.
  - Tạo lại migration `Initial`.
  - Thêm `PaymentCalculatorTests` và `KitchenIsolationTests`.
  - Sửa lỗi sai tên bảng trong `DocumentNumberGenerator`: câu SQL ghi `document_sequences`, trong khi bảng thật tên `document_sequence`.
  - CORS mặc định `http://localhost:5173` (Vite).
- Đã cập nhật tài liệu: `CLAUDE.md`, skill `cenvo-backend`, skill `cenvo-review` và `docs/PLAN.md`.
- **Frontend ReactJS (2026-11-27):**
  - ✅ Khởi tạo `frontend/`: Vite + React 19 + TS + React Router + TanStack Query + Tailwind v4 + token Cenvo + font Barlow.
  - ✅ Màn đăng nhập.
  - ✅ Chọn và đổi chi nhánh.
  - ✅ Trang chủ tạm.
  - ✅ Phiên đăng nhập: tự refresh token, giữ phiên khi tải lại trang, đăng xuất có thu hồi token.
  - Kiểm chứng:
    - `npm run build`, `npm run lint` sạch; `npm test` 3/3.
    - Chạy thử bằng Playwright + Edge ở tablet, điện thoại và desktop: sai mật khẩu báo lỗi tiếng Việt; thu ngân vào thẳng Quận 1; admin vào toàn chuỗi rồi đổi sang Thủ Đức; tải lại trang vẫn giữ phiên.
  - Backend: bật `NonNullableReferenceTypesAsRequired` trong Swagger để sinh kiểu TS chính xác.
- **Màn POS cà phê `/pos` (2026-11-27):** ✅
  - Sơ đồ bàn theo khu + hóa đơn mang đi; thực đơn theo nhóm; tùy chọn món (số lượng, topping mỗi ly, ghi chú).
  - Panel hóa đơn: tăng/giảm/xóa món, gửi pha chế, thanh toán (tiền mặt gợi ý mệnh giá, chuyển khoản, thẻ), hủy có lý do.
  - Mở ca / đóng ca **đếm mù** (không hiện tiền mặt dự kiến trước khi nhập số đếm; báo lệch sau khi đóng).
  - Realtime SignalR `ordersChanged` → máy khác thấy bàn đổi ngay; banner khi mất kết nối.
  - Các thao tác trên hóa đơn chạy tuần tự (TanStack `scope`) — trước đó chạm nhanh gây 409 và mất món.
  - Backend: sửa `/api/cafe/menu` trả 500 (OrderBy trên DTO), thêm `PosMenuTests`; Swagger sinh enum dạng chuỗi.
  - Kiểm chứng: `dotnet test` 29/29; `npm test` 15/15, lint, build sạch; chạy Playwright + Edge 1180×820 trọn luồng.
  - Chưa làm: chuyển/gộp bàn, giảm giá, in hóa đơn, sửa ghi chú dòng đã thêm.
- **Refactor query dễ đọc (2026-11-27):** ✅
  - Query Object `ProductQueries` (FinishedGoods/ActiveOnly/Matching/WithSellingPrice): giá bán chi nhánh từng chép 3 nơi, nay chỉ viết một lần.
  - `MenuQueryService` tách khỏi `MenuService`; `CafeItem.Configure`; trạng thái pha chế đi qua `CafeOrder.ChangeKitchenStatus` + `KitchenFlow` (tiến tùy ý, lùi 1 bước).
  - `LowStock` tính trong SQL; DTO dựng trong SQL đổi sang thuộc tính init (JSON không đổi).
  - Sửa 2 lỗi có từ trước: báo cáo `/api/reports/cafe-sales` trả 500; số hóa đơn hủy đếm theo `PaidAt` (luôn thiếu).
  - Skill mới `cenvo-readable-query`. Test: 41/41.
- **Màn pha chế `/pha-che` (2026-11-27):** ✅
  - 3 cột Chờ pha → Đang pha → Chờ mang ra; một chạm để chuyển cột, nút "Lùi" để sửa chạm nhầm (khớp `KitchenFlow`).
  - Realtime: món gửi từ POS hiện sau khoảng 50 ms, nháy nền `lane` một lần; POS thấy trạng thái món đổi theo.
  - Cờ "Chờ lâu" khi món chưa xong sau 10 phút; chế độ tối cho ca đêm, lưu trên máy.
  - Thao tác tuần tự (TanStack scope) + cập nhật lạc quan; kiểm bằng Playwright 2 máy.
- **Màn kho (2026-11-27):** ✅ bố cục desktop (`CoreLayout`, sidebar 240px), chỉ thủ kho/quản lý vào được (`RequireRole`).
  - `/kho/ton-kho`: lọc kho, dưới mức tối thiểu, tìm không dấu (lọc ở trình duyệt); bấm dòng mở thẻ kho theo khoảng ngày.
  - `/kho/phieu`: danh sách lọc theo loại/trạng thái; báo phiếu chuyển kho đang chờ nhận.
  - `/kho/phieu/:id`: soạn 6 loại phiếu (cấu hình `DOCUMENT_TYPES`, không switch), chọn đơn vị quy đổi, lưu nháp/ghi sổ/xóa nháp; xem phiếu đã ghi sổ; hủy có lý do (quản lý); xác nhận nhận hàng chuyển kho; kiểm kê hiện sổ sách/thực tế/chênh lệch.
  - Kiểm chứng: Playwright 1440×900 với thukho1, quanly1, quanly2, thungan1 — nhập 2 hộp = 2.000 ml, hủy hoàn kho, kiểm kê điều chỉnh, chuyển kho 2 chi nhánh.
  - Còn treo: `/api/catalog/products?q=` và `/api/inventory/balances?q=` dùng ILIKE nên phân biệt dấu (cần extension `unaccent` nếu muốn tìm ở server).
- **Báo cáo bán hàng `/bao-cao` (2026-11-27):** ✅ chỉ quản lý.
  - Chọn kỳ: Hôm nay / Hôm qua / 7 ngày / Tháng này / Tháng trước hoặc ngày tùy chọn (giờ VN).
  - Ô số: doanh thu (nổi bật), lãi gộp + biên, giá vốn, số hóa đơn, trung bình, số hủy.
  - Biểu đồ cột doanh thu theo ngày (SVG tự vẽ, không thêm thư viện; tooltip bằng chuột và bàn phím; có dạng bảng).
  - Món bán chạy, hình thức thanh toán, đối soát ca (chênh lệch tiền mặt), nguyên liệu đã dùng.
  - Định dạng ngày giờ gom về `lib/format` (`formatDate`, `formatDateTime`, `formatShortDateTime`).
- **In hóa đơn (2026-11-27):** ✅
  - Backend `GET /api/cafe/orders/{id}/receipt` (`ReceiptQueryService`; thông tin chi nhánh qua contract mới `IBranchDirectory`; tên thu ngân lấy từ ca) + 3 integration test (có cô lập chi nhánh).
  - POS: "In tạm tính"; ô "In hóa đơn sau khi thanh toán" (nhớ theo máy, mặc định bật); "In lại" hóa đơn đã thanh toán hôm nay.
  - `/in/hoa-don/:id`: xem trước, chọn khổ 80/58 mm theo máy, in.
  - In trong trang (không dùng iframe, để không xoay refresh token); khổ giấy đo theo chiều cao thật, PDF kiểm được 80 × 121 mm, 1 trang.
- **Phân hệ Rửa xe (2026-11-28):** ✅ chưa commit.
  - Nghiệp vụ đã chốt với người dùng: chỉ nhận ô tô (4–5 chỗ, 7 chỗ, bán tải, SUV); thu tiền tại POS, **chung ca thu ngân**; hoa hồng cấu hình theo dịch vụ (% giá hoặc số tiền/xe), chia đều cho người rửa, tính trên giá niêm yết kể cả khi gói trả.
  - Backend `Cenvo.Modules.CarWash` (phụ thuộc Cafe):
    - Dịch vụ (`WashOffering`): giá theo loại xe, định mức hóa chất mỗi xe.
    - Phiếu: Chờ → Đang rửa → Xong → Đã giao. "Rửa xong" chia hoa hồng và phát `WashTicketCompleted` để trừ hóa chất qua `ISaleStockIssuer`. Hủy phiếu đã rửa thì hoàn kho; phiếu đã rửa hoặc đã thu tiền cần quản lý.
    - Khách nhận diện bằng SĐT, xe bằng biển số chuẩn hóa; cả hai dùng chung toàn chuỗi. Không nhập SĐT thì phiếu thuộc chủ xe đã biết.
    - Gói thành viên: bán trong ca; trừ lượt khi thêm dịch vụ vào phiếu, hoàn lượt khi bỏ dịch vụ hoặc hủy phiếu; chỉ hủy được gói chưa dùng, tại chi nhánh đã bán.
    - Ảnh hiện trạng: kiểm định dạng bằng byte đầu (JPEG/PNG/WebP, ≤ 5 MB, ≤ 8 ảnh). Lưu đĩa ngoài web root (`Storage:Photos:Root`), chỉ đọc được qua phiếu (có lọc chi nhánh).
    - Cafe thêm `ICashierShifts` và `IShiftTakingsSource`: đóng ca đối soát cả tiền rửa xe và tiền bán gói. Organization thêm `IStaffDirectory`, role `Washer`.
    - Hub `/hubs/carwash`, tín hiệu `ticketsChanged`. Migration `AddCarWash` (chỉ tạo bảng mới). Seed rửa xe chạy riêng một lần, nên DB cũ cũng được bổ sung (`ruaxe1..3`).
  - Frontend:
    - `/rua-xe`: hàng chờ 4 làn, realtime, chế độ tối, sheet chi tiết (dịch vụ, người rửa, ảnh, thu tiền, hủy).
    - `/rua-xe/tiep-nhan`: tra biển số, tự điền xe quen và dùng gói.
    - `/rua-xe/khach-hang`: lịch sử, bán và hủy gói.
    - `/rua-xe/dich-vu` và `/rua-xe/hoa-hong` cho quản lý.
    - Chip `<Plate>`; realtime nhiều hub; `TouchRail` dùng chung.
  - Kiểm chứng:
    - `dotnet test` 77/77 (unit: hoa hồng, biển số, SĐT, ảnh, vòng đời phiếu; integration: trừ/hoàn hóa chất, tiền vào ca, gói, tra biển số, washer bị 403 khi thu tiền, ảnh và cô lập chi nhánh).
    - `npm test` 54/54, lint và build sạch.
    - Playwright + Edge 1180×820 / 1440×900: tiếp nhận → ảnh → máy thứ hai bắt đầu và xong → máy thu ngân thấy realtime → thu tiền; không có lỗi console.
  - Còn lại: in phiếu rửa xe; nhắc khách quay lại; báo cáo doanh thu rửa xe; Payroll đọc hoa hồng (event đã mang sẵn dữ liệu).
- Rửa xe đã commit (`766e1b3`, nhánh `feat/cafe-pos`).
- **POS: giảm giá + chuyển/gộp/tách bàn (2026-11-28, nhánh `feat/pos-table-discount`):** ✅ chưa commit.
  - Quy tắc người dùng chốt:
    - Thu ngân tự giảm tối đa 10% hóa đơn; tổng giảm tính cả giảm theo món và giảm cả hóa đơn.
    - Vượt 10% thì quản lý nhập tài khoản của mình ngay trên máy thu ngân (`IManagerApproval`). Quản lý đang đăng nhập thì tự duyệt.
    - Bắt buộc lý do; giảm được cả hóa đơn lẫn từng món.
  - Duyệt chỉ phủ khoản giảm bằng hoặc nhỏ hơn lúc duyệt: giảm thêm thì phải duyệt lại. Lúc thanh toán kiểm lại một lần nữa (phòng trường hợp bỏ món hoặc gộp bàn làm vượt mức).
  - Giảm theo % lưu `DiscountPercent`, nên tự tính lại khi thêm, bỏ hoặc tách món. Trước đây % bị lưu thành số tiền cố định: tách món thì 20% thành 33%.
  - Ghi người giảm và người duyệt trên hóa đơn; `ShiftSummary.Discounts` liệt kê từng hóa đơn có giảm giá (lý do, người duyệt), hiện ở dialog đóng ca.
  - Rate limit `Credentials` (10 lần/phút theo người dùng, hoặc theo IP khi chưa đăng nhập) cho đăng nhập và giảm giá. Test nâng giới hạn qua `RateLimits:CredentialAttemptsPerMinute`.
  - API đổi:
    - `PUT /orders/{id}/lines/{lineId}` không còn nhận `discountAmount`.
    - Thêm `PUT /orders/{id}/lines/{lineId}/discount`.
    - Giảm giá được tách sang `DiscountService`.
  - Migration `AddDiscountAudit`: chỉ thêm cột nullable.
  - Frontend:
    - `DiscountDialog`: %/số tiền, lý do nhanh, ô quản lý duyệt chỉ hiện khi vượt mức.
    - `MoveDialog`: chọn món, chọn bàn trống (chuyển hoặc tách), bàn có khách (gộp), hoặc hóa đơn mang đi mới.
  - Kiểm chứng:
    - `dotnet test` 92/92; `npm test` 58/58; lint và build sạch.
    - Playwright + Edge 1180×820: sai mật khẩu quản lý bị chặn; quản lý duyệt 20%; giảm theo món phải duyệt lại; tách món sang mang đi.
- POS giảm giá + chuyển bàn đã commit (`fcab949`).
- **In phiếu rửa xe + báo cáo doanh thu rửa xe (2026-11-28, nhánh `feat/pos-table-discount`):** ✅ chưa commit.
  - Người dùng chốt: in cả phiếu nhận xe, hóa đơn rửa xe, phiếu bán gói; báo cáo là tab trong `/bao-cao` (Cà phê / Rửa xe / Tổng) với doanh thu, số xe, theo dịch vụ/loại xe, gói, hóa chất, hoa hồng, lãi gộp.
  - In: `GET /api/carwash/tickets/{id}/receipt` (WashStaff, lọc chi nhánh), `GET /api/carwash/memberships/{id}/receipt` (thu ngân, chỉ chi nhánh đã bán, nơi khác 404). Tên thu ngân qua `ICashierShifts.CashierName`. Một phiếu in theo trạng thái: chưa thu tiền = "Phiếu nhận xe" (giữ để nhận xe), đã thu = "Hóa đơn rửa xe".
  - Frontend: khung phiếu chung `components/cenvo/Slip.tsx` (hóa đơn cà phê cũng dùng); ô "In phiếu nhận xe" ở tiếp nhận, "In hóa đơn sau khi thu tiền / bán gói" (nhớ theo máy, mặc định bật); nút In trong sheet phiếu; "In lại" gói ở trang khách hàng. `vehicle.ts` chuyển lên `lib/`.
  - Báo cáo: `GET /api/reports/carwash-sales` (`WashSalesReportService`, gom nhóm trong SQL, cắt ngày VN bằng `AT TIME ZONE`). Phiếu tính theo **giờ thu tiền** (khớp đối soát ca). Doanh thu = tiền rửa + tiền bán gói; lãi gộp = doanh thu − hóa chất − hoa hồng; lượt trừ gói tính theo giá niêm yết, không phải tiền trong kỳ. Giá vốn hóa chất qua contract mới `Inventory/Contracts/ISaleCostQuery` (trả `IQueryable` để ghép SQL). Migration `AddWashSalesIndexes`: chỉ thêm 2 index.
  - Biểu đồ tổng quát (cột chồng Cà phê robusta / Rửa xe foam, có chú giải + bảng). Validator dataviz: cặp màu tách tốt (ΔE ≥ 14), robusta dưới ngưỡng chroma, bù bằng chú giải/khe/bảng.
  - Kiểm chứng: `dotnet test` 102/102; `npm test` 64/64, lint, build sạch; Playwright + Edge: in 3 loại phiếu (khổ 80 × 126 mm), báo cáo 3 tab, không lỗi console.
- In phiếu rửa xe + báo cáo đã commit (`96a6d84`).
- **Nhắc khách quay lại (2026-11-28, nhánh `feat/carwash-print-report`):** ✅ đã commit (`e9eb981`).
  - Người dùng chốt: đến hạn theo **số ngày cố định** mỗi chi nhánh; nhắc thêm **gói sắp hết hạn** và **gói sắp hết lượt**; **quản lý bấm gửi** (không job tự động); khách **mặc định nhận tin, tắt được**; gửi qua Zalo OA/SMS nhưng **chưa có tài khoản** → làm khung, bộ gửi giả lập chỉ ghi log.
  - Backend:
    - `Customer` thêm `AcceptsReminders`, `LastWashAt/LastWashBranchId/LastTicketId` (lần rửa cuối **toàn chuỗi**). `CustomerLastWashHandler` cập nhật khi "Rửa xong", tính lại khi hủy phiếu đã rửa. `WashTicketCompleted/Cancelled` mang thêm `CustomerId`.
    - `ReminderSettings` (theo chi nhánh: số ngày, ngưỡng lượt, 3 mẫu tin có chỗ điền `{ten}` `{bienso}` `{chinhanh}`…), `ReminderTemplate` (hàm thuần).
    - `CustomerReminder` = nhật ký gửi; unique `(Kind, RefId)`. Lý do là phiếu rửa cuối hoặc gói, nên mỗi lý do chỉ gửi 1 lần. Gửi lỗi thì gửi lại được. Có `Pending` giữ chỗ và hết hạn sau 10 phút; `Version` chống 2 máy gửi trùng.
    - Mỗi loại nhắc là một `IReminderStrategy` (ReturnVisit / MembershipExpiring / MembershipLowUses). Gói nhắc ở chi nhánh đã bán; nhắc quay lại ở chi nhánh rửa cuối.
    - `IReminderSender` (Contracts) ← Api `LogReminderSender` (che SĐT trong log). Có tài khoản thật thì chỉ thay đăng ký ở `Program.cs`.
    - API `/api/carwash/reminders/{settings,due,history,send}` (quản lý, tối đa 100 tin/lần, lọc lại "đến hạn" ở server trước khi gửi), `PUT /customers/{id}/reminders` (thu ngân).
    - Migration `AddCustomerReminders`: khách cũ mặc định nhận tin, backfill lần rửa cuối từ `wash_ticket`. `PlateNumber.Format` để tin có biển số dạng 51A-123.45.
  - Frontend: `/rua-xe/nhac-khach` (menu "Quản lý rửa xe"): 3 tab đến hạn + "Đã gửi", chọn rồi xác nhận gửi (xem trước tin), "Ngừng nhắc", dialog cài đặt; ô "Nhận tin nhắc" ở trang khách hàng.
  - Kiểm chứng: `dotnet test` 123/123; `npm test` 67/67, lint, build sạch; Playwright + Edge 1440×900 (dữ liệu "đến hạn" giả lập bằng route mock, không ghi DB dev).
- **Nhân sự (2026-11-28, GĐ4 bước 1):** ✅ đã commit (`dd0d507`).
  - Người dùng chốt:
    - Làm theo đúng PLAN (Nhân sự → Lịch trực → Chấm công → Lương), không làm bảng lương với công nhập tay.
    - Chỉ lương tháng; kỳ lương = tháng dương lịch; trừ ngày nghỉ theo số ngày thực của tháng.
    - Mỗi nhân viên = một tài khoản đăng nhập.
    - CCCD và lương: **chỉ chủ quán (Admin)**. Quản lý chi nhánh không vào màn Nhân sự, nhưng ghi được tạm ứng/thưởng/phạt cho nhân viên chi nhánh mình và chỉ hủy khoản mình ghi.
    - Đổi lương = dòng mới có ngày hiệu lực + lý do, giữ lịch sử.
    - Hoa hồng của phiếu bị hủy sau khi chốt lương: trừ vào kỳ sau (dòng điều chỉnh âm).
  - Backend:
    - Module mới `Cenvo.Modules.Hr` (→ Organization).
      - `Employee`: `Id` = `AppUser.Id`. Gồm bộ phận, chức vụ, ngày vào/nghỉ, CCCD 12 số, SĐT, ngày sinh, địa chỉ.
      - `EmploymentContract`.
      - `SalaryRate`: áp dụng từ ngày 1 của tháng, chỉ thêm. Chỉ xóa được mức chưa tới ngày áp dụng.
      - `PayAdjustment`: `IBranchScoped`, chỉ hủy có lý do, `Version`.
      - Hàm thuần: `SalaryHistory.EffectiveOn`, `ContractAlerts` (báo trước 30 ngày), `PersonalData`.
    - Organization thêm contract `IUserAccounts`: `Stage` ghi tài khoản vào change tracker, không tự lưu, nên tài khoản và hồ sơ lưu chung một transaction.
    - `UserService` kiểm tra tên đăng nhập (định dạng, trùng), họ tên, mật khẩu ≥ 6 ký tự và chi nhánh có tồn tại. Trước đây trùng tên đăng nhập thì trả 500.
    - `IStaffDirectory.InBranch` nhận `role` null = mọi vai trò.
    - Cho nghỉ việc thì khóa tài khoản, đi làm lại thì mở. Không tự cho mình nghỉ và không tự bỏ quyền Admin được.
    - API: `/api/hr/employees/*` (Admin), `/api/hr/adjustments/*` (Managers). Migration `AddHr`: chỉ tạo bảng mới.
    - CCCD và SĐT **mã hóa trong DB** (AES-256-GCM, `Infrastructure/Security/PersonalDataCipher`, EF value converter `IsEncrypted`):
      - Lưu dạng `v1:` + base64, nên không tìm hay sắp xếp theo hai cột này được.
      - Khóa `PersonalData:Key` (32 byte base64). Dev dùng khóa trong `appsettings.Development.json`; môi trường khác đặt biến `PersonalData__Key`. Thiếu khóa thì app không khởi động.
  - Frontend `features/hr`:
    - `/nhan-su`: danh sách, tìm không dấu, trạng thái Sắp hết hợp đồng / Chưa có hồ sơ / Đã nghỉ.
    - `/nhan-su/moi` và `/nhan-su/:id`: tài khoản + hồ sơ, hợp đồng, lịch sử lương, cho nghỉ/đi làm lại. Chỉ chủ quán vào được.
    - `/thuong-phat` (quản lý): theo tháng, tổng theo loại, ghi khoản, hủy có lý do.
    - Menu "Nhân sự" ẩn từng mục theo vai trò.
  - Kiểm chứng:
    - `dotnet test` 142/142; `npm test` 72/72, lint, build sạch.
    - Playwright + Edge 1440×900, không lỗi console. Dữ liệu HR mock vì DB dev chưa chạy `AddHr`: API :5001 chạy với `Database__Migrate=false`.
- **Lịch trực (2026-11-28, GĐ4 bước 2, nhánh `feat/schedule` tạo từ `feat/carwash-print-report`):** ✅ đã commit (`a92ac6a`).
  - Người dùng chốt:
    - Phạm vi: ca mẫu, lưới tuần, cảnh báo, lịch của tôi. Đăng ký ca rảnh / đổi ca / nghỉ phép để bước sau.
    - Không có bước công bố: nhân viên thấy ca ngay khi được xếp.
    - Vượt 48 giờ/tuần (chỉnh theo chi nhánh) chỉ cảnh báo.
    - Trùng giờ bị chặn, kể cả khác chi nhánh; hai ca nối tiếp vẫn được.
    - Thiếu người theo bộ phận chỉ cảnh báo.
  - Backend:
    - Module mới `Cenvo.Modules.Schedule` (→ Hr).
      - `ShiftTemplate`: theo chi nhánh, xóa mềm, có ca qua đêm, tối đa 16 giờ. `ShiftRequirement` là số người tối thiểu theo bộ phận.
      - `ShiftAssignment` chụp lại tên và giờ ca, lưu `StartsAt/EndsAt` UTC và `Minutes`; unique (người, ngày, ca).
      - `ScheduleSettings` (giờ tối đa/tuần).
      - Hàm thuần: `ShiftWindow` (giờ VN → UTC, qua đêm, chồng giờ), `Week`, `Staffing.Shortfalls`.
    - Hr thêm contract `IEmployeeDirectory.Departments`. Nhân viên chưa có hồ sơ được tính là bộ phận Chung.
    - Không sửa lịch của ngày đã qua (để đối chiếu chấm công).
    - API `/api/schedule/*` (Managers); `/api/schedule/mine` (mọi người, chỉ ca của mình, mọi chi nhánh).
    - Migration `AddSchedule`: chỉ tạo bảng mới.
  - Frontend `features/schedule`:
    - `/lich-truc`: lưới ca × 7 ngày, thêm/bỏ người, nhãn "Thiếu n …" cho ngày tới, giờ/tuần từng người. Dialog "Ca làm" có giới hạn giờ.
    - `/lich-cua-toi`: một cột cho điện thoại, tuần này và tuần sau.
    - Nút ở trang chủ, mục "Lịch trực" trong menu Nhân sự.
  - Kiểm chứng: `dotnet test` 162/162; `npm test` 75/75, lint, build sạch; Playwright 1440×900 và 390×844 (dữ liệu mock), không lỗi console.
- **Chấm công (2026-11-28, GĐ4 bước 3, nhánh `feat/attendance` tạo từ `feat/schedule`):** ✅ đã commit (`9c45c6e`).
  - Người dùng chốt:
    - Vào/ra ca: quét mã QR động trên máy ở quán bằng điện thoại; dự phòng PIN 4–6 số trên máy ở quán (nhân viên tự đặt, sai 5 lần khóa 15 phút).
    - Một ngày công = có ít nhất một ca đã xếp được chấm vào + ra. Đi muộn/về sớm chỉ ghi nhận.
    - Chấm ngoài lịch: được chấm, chỉ tính công sau khi quản lý duyệt.
    - Quên chấm ra: quản lý sửa giờ, bắt buộc lý do, giữ lịch sử.
    - Tăng ca = phần làm sau giờ kết thúc ca, chỉ trả phần quản lý duyệt; đơn giá tăng ca cố định/giờ theo từng nhân viên (dòng mức lương).
    - Ngày lễ làm luôn: đi làm ngày lễ = hệ số × 1 công, tăng ca ngày lễ × hệ số; nghỉ lễ vẫn tính 1 công.
  - Backend:
    - Module mới `Cenvo.Modules.Attendance` (→ Schedule). `AttendanceRecord` (chụp giờ ca, `[Timestamp]`, unique theo ca đã xếp), `AttendanceEdit` (lịch sử sửa), `Holiday` (toàn chuỗi, xóa mềm).
    - Hàm thuần: `PunchCode` (mã HMAC theo chi nhánh + người mở máy + cửa sổ 30 giây, nhận thêm 1 cửa sổ), `Timesheet.Calculate` (ngày công, lễ, vắng, muộn, tăng ca).
    - Chấm công theo chi nhánh của mã QR / máy ở quán, không theo chi nhánh đang đăng nhập. Quét lần 2 trong 1 phút bị bỏ qua.
    - Quản lý không tự duyệt/sửa chấm công của mình (chỉ Admin). Lượt chấm trên máy đăng nhập chính tài khoản của người chấm được đánh dấu `OnOwnScreen`.
    - Schedule thêm contract `IShiftRoster`; Organization thêm `IStaffPin` + PIN trên `AppUser`; HR thêm `OvertimeHourlyRate` vào mức lương.
    - API: `/api/attendance/punch`, `/mine`, `/holidays` (mọi người); `/kiosk/*` (Cashiers, PIN có rate limit); `/day`, `/to-review`, `/timesheet`, `/records/*` (Managers); thêm/sửa/xóa ngày lễ (Admin); `/api/auth/me/pin`.
    - Migration `AddAttendance`: chỉ thêm bảng và cột mới (cột mới có mặc định).
  - Frontend `features/attendance` (thêm gói `uqr` để vẽ QR):
    - `/may-cham-cong` (tablet thu ngân): QR tự đổi + chọn tên nhập PIN.
    - `/cham-cong/quet?ma=…` (camera điện thoại mở link): chấm một lần, báo kết quả. `/cham-cong`: tháng của tôi + đặt PIN.
    - `/cham-cong/quan-ly`: Cần xử lý, Theo ngày (nhập giờ cho ca chưa chấm), Bảng công tháng, Ngày lễ (Admin sửa).
    - Mức lương có thêm "Tiền tăng ca mỗi giờ".
  - Kiểm chứng: `dotnet test` 179/179; `npm test` 82/82, lint, build sạch; Playwright 1180×820, 390×844, 1440×900 (dữ liệu mock), không lỗi console.
  - Còn mở (người dùng để sau): đăng ký thiết bị chấm công để chặn hẳn chấm hộ từ xa; hiện chỉ đánh dấu.
- **Lương (2026-11-29, GĐ4 bước 4, nhánh `feat/payroll` tạo từ `feat/attendance`):** ✅
  - Người dùng chốt:
    - Mỗi tháng một bảng lương cho cả chuỗi, chỉ chủ quán. Mỗi người một dòng, cộng dồn công và hoa hồng ở mọi chi nhánh.
    - Phụ cấp chia theo ngày công như lương cứng. Không trừ bảo hiểm và thuế TNCN.
    - Quy trình: Nháp → Chốt → Đã trả. Chốt khi còn việc dở chỉ cảnh báo. Nhân viên xem phiếu lương của mình.
    - Tháng đã chốt thì chặn ghi lùi (thưởng, phạt, tạm ứng; chấm công; ngày lễ; mức lương). Không chuyển sang kỳ sau.
  - Backend: module `Cenvo.Modules.Payroll`.
    - `MonthlyPayroll`, `Payslip`, `PayslipEntry` là bản chụp lúc chốt; nháp tính trực tiếp, không lưu.
    - `PayCalculator` là hàm thuần.
    - Chốt lần lượt từng tháng, và chỉ khi tháng đã hết.
    - Hủy chốt phải có lý do, chỉ cho tháng chốt gần nhất và khi chưa trả cho ai.
    - Hoa hồng của phiếu rửa bị hủy sau khi tháng của nó đã chốt được trừ ở kỳ sau, kèm mã phiếu. Cửa sổ tính từ lúc chốt tháng trước, nên mỗi phiếu chỉ bị trừ một lần.
    - Contract mới:
      - `IPayrollInputs`, `IPayPeriodLock` (Hr)
      - `IMonthTimesheets` (Attendance)
      - `IWashCommissions` (CarWash)
    - Bảng công có thêm phút tăng ca ngày lễ đã nhân hệ số.
    - API `/api/payroll` chạy toàn chuỗi qua `RunChainWide()` (Admin).
    - Migration `AddPayroll`.
  - Frontend:
    - `/luong` (chủ quán): bảng tháng, xem phiếu, chốt, hủy chốt, trả từng người hoặc tất cả.
    - `/luong-cua-toi` (điện thoại).
    - `PhoneShell` và `lib/month.ts` chuyển sang chỗ dùng chung.
  - Kiểm chứng: `dotnet test` 193/193; `npm test` 86/86, lint, build sạch; Playwright 1440×900 và 390×844 (dữ liệu mock), không lỗi console.
  - Sửa luôn: ngày lễ không đi làm chỉ trả công trong thời gian làm việc (từ ngày vào làm đến ngày nghỉ việc).
- **Ca rảnh, đổi ca, nghỉ phép (2026-11-29, GĐ4 bước 5, nhánh `feat/shift-requests` tạo từ `feat/payroll`):** ✅
  - Người dùng chốt:
    - Ca rảnh theo cả hai cách: nhân viên báo lịch rảnh, và nhận ca đang thiếu người (quản lý duyệt).
    - Đổi hoặc nhường ca: đồng nghiệp đồng ý, rồi quản lý duyệt.
    - Nghỉ phép xin theo từng ca đã xếp, trừ theo số giờ của ca.
    - Phép năm có lương: mặc định 12 ngày/năm, Admin sửa theo từng người. Năm vào làm chia theo số tháng còn lại, làm tròn xuống. Không cộng dồn sang năm sau. Hết phép thì nghỉ không lương.
    - Quản lý chi nhánh duyệt phép, không ai tự duyệt đơn của mình. Mỗi chi nhánh tự đặt số giờ phải báo trước.
  - Backend (Schedule):
    - Entity mới: `Availability`, `ShiftClaim`, `ShiftSwap`, `LeaveRequest`.
    - `ShiftAssignment.Reassign`.
    - `OverlapChecker` dùng chung cho xếp ca, nhận ca và đổi ca.
    - `LeaveAllowance` tính phép theo phút, 1 ngày = 8 giờ.
    - `ScheduleSettings.RequestLeadHours`.
    - Contract `IHolidayCalendar`, do Attendance cài.
    - Duyệt phép thì gỡ ca khỏi lịch. Ca được tính có lương khi phép còn lại đủ cho cả ca. Tháng đã chốt lương thì không duyệt được (`IPayPeriodLock`).
  - Liên thông:
    - Nghỉ phép ngày lễ bị chặn, vì ngày lễ vẫn được tính công.
    - Bảng công cộng ngày phép có lương (`PaidLeaveDays`) vào công tính lương. Người nghỉ phép cả tháng vẫn có tên trong bảng công.
    - Phiếu lương lưu thêm số ngày phép và số ca nghỉ không lương.
    - Hồ sơ nhân viên có thêm `AnnualLeaveDays`.
    - Migration `AddShiftRequests`: dữ liệu cũ nhận mặc định 24 giờ báo trước và 12 ngày phép.
  - Frontend:
    - `/lich-cua-toi`: có nút Xin nghỉ / Đổi ca.
    - `/yeu-cau-ca` (điện thoại): phép còn lại, đổi ca đồng nghiệp gửi tới, ca thiếu người, yêu cầu của tôi, lịch rảnh.
    - `/lich-truc/yeu-cau` (quản lý): duyệt hoặc từ chối kèm lý do, xem ai rảnh 2 tuần tới.
    - Cài đặt lịch trực có thêm "báo trước (giờ)". Form nhân viên có thêm "Phép năm".
  - Kiểm chứng: `dotnet test` 206/206; `npm test` 89/89, lint, tsc, build sạch; Playwright 390×844 và 1440×900 (dữ liệu mock), không lỗi console.
- **Thiết bị ô tô (nhánh `feat/equipment`, 2026-11-29):** module `Cenvo.Modules.Equipment` (phụ thuộc CarWash).
  - Nghiệp vụ người dùng chốt:
    - Giờ chạy: mỗi dịch vụ rửa khai báo số phút cố định cho từng máy. Rửa xong thì cộng (`WashRunTimeHandler`), hủy phiếu đã rửa thì bút toán trừ lại.
    - Giờ chạy là sổ chỉ ghi thêm (`AssetRunEntry`), không có bộ đếm trên máy nên không ghi đè khi rửa đồng thời. Quản lý chỉnh theo đồng hồ máy bằng một dòng chênh lệch.
    - Bảo trì định kỳ theo ngày và/hoặc giờ chạy, cái nào đến trước thì nhắc. Sắp đến hạn: còn ≤ 7 ngày hoặc ≤ 10% chu kỳ giờ (tối thiểu 1 giờ). Ghi bảo trì xong thì dời mốc; hủy phiếu thì mốc về lần còn hiệu lực gần nhất.
    - Sửa chữa: nhân viên báo hỏng → quản lý giao người sửa → hoàn tất (tiền công + phụ tùng xuất kho). Có cờ "máy ngừng" → máy hiện Đang hỏng tới khi đóng phiếu.
    - Phụ tùng xuất kho qua contract mới `IInternalStockIssuer` (phiếu xuất dùng nội bộ XN, theo chính sách tồn âm của chi nhánh), giá vốn bình quân cộng vào chi phí. Hủy phiếu đã xong thì trả phụ tùng về kho.
    - Khấu hao đường thẳng theo tháng (`Depreciation`, hàm thuần): tháng mua tính đủ tháng, tháng cuối gánh phần làm tròn, ngừng sau tháng thanh lý. `ForMonth` dành cho báo cáo lợi nhuận ở GĐ Báo cáo.
  - Inventory: tách lõi `RefIssueService` dùng chung cho `SaleStockIssuer` và `InternalStockIssuer`; `StockDocument.CreateSaleIssue` → `CreateRefIssue(type, ...)`.
  - Migration `AddEquipment`: chỉ tạo bảng mới.
  - Frontend:
    - `/thiet-bi`: danh sách máy, khối "Cần bảo trì".
    - `/thiet-bi/:id`: thông tin + khấu hao, bảo trì định kỳ, dịch vụ dùng máy, giờ chạy, lịch sử phiếu.
    - `/thiet-bi/phieu`: phiếu sửa chữa/bảo trì (giao sửa, hoàn tất, hủy).
    - `/bao-hong` (điện thoại, mọi nhân viên).
  - Kiểm chứng: `dotnet test` 219/219; `npm test` 93/93, lint, build sạch. Chưa chụp màn hình (không có Playwright trên máy).
  - Để sau: ảnh kèm báo hỏng.
- **Việc tiếp theo:** theo PLAN là GĐ3 bán gia dụng hoặc GĐ5 Báo cáo & Dashboard. Khi có tài khoản Zalo OA/SMS: cài `IReminderSender` thật.
- Còn treo: 2 cảnh báo EF về global filter (Unit ↔ ProductUnit, Branch ↔ UserBranch). Chưa ảnh hưởng hành vi.

> Phần dưới là nhật ký quá trình refactor, giữ lại để tham khảo.

## Đã xong

### Bước 0: Lưới an toàn ✅
- Cài `dotnet-ef` làm local tool (`backend/.config/dotnet-tools.json`).
- Có migration `Initial` (`src/Cenvo.Infrastructure/Persistence/Migrations`). **Cần tạo lại**, xem bước còn lại số 2.
- Test trong `tests/Cenvo.Tests`:
  - Integration (Testcontainers + `WebApplicationFactory`, gọi HTTP thật, đọc JSON bằng `JsonNode` nên không phụ thuộc kiểu C#):
    - `CafeSaleFlowTests`: bán trừ kho theo công thức rồi hủy thì hoàn kho; topping trừ theo từng ly; thanh toán khi chưa mở ca bị chặn; đóng ca đối soát tiền mặt.
    - `InventoryFlowTests`: nhập mua; chuyển kho 2 chi nhánh; kiểm kê; hủy phiếu nhập; chặn xuất âm.
    - `BranchIsolationTests`: không xem được hóa đơn và tồn kho của chi nhánh khác; thu ngân không vào được kho (403).
  - Unit: `CostCalculatorTests`, `RecipeExpanderTests`, `UnitConverterTests`.

### Lỗi đã phát hiện nhờ test
1. `/api/inventory/balances` trả 500, do lọc `ILike` *sau* khi `Select` sang record. **Đã sửa** trong `StockQueryService` mới.
2. **Rò rỉ dữ liệu giữa chi nhánh:** `IgnoreQueryFilters()` có hiệu lực với *toàn bộ* câu query, nên join `Product`/`Unit` kèm `IgnoreQueryFilters` sẽ tắt luôn filter chi nhánh của `StockBalance`. Lỗi tương tự có ở hàng chờ bếp (join `DiningTable`). **Đã sửa trong code mới:**
   - Không dùng `IgnoreQueryFilters` trong query có lọc chi nhánh.
   - Tên hiển thị được tra bằng query riêng theo danh sách id, rồi dựng dictionary.
   - Chỗ nào bắt buộc dùng thì có comment nêu lý do.

### Bước 1: SharedKernel / Infrastructure ✅
- SharedKernel tách mỗi kiểu một file. Thêm:
  - `SystemUser` (danh tính hệ thống, quyền Admin tường minh) để thay `CurrentUser.Override`, vốn trả `IsInRole = true` với mọi role.
  - `Roles.IsManager()`.
  - `Limits.MaxListSize`.
  - `IDocumentNumberGenerator`.
- Infrastructure:
  - `DocumentNumberGenerator` + bảng `document_sequences`: upsert nguyên tử, thay cho 3 bản `NextCode` đang lặp.
  - Khóa Guid được đặt `ValueGeneratedNever`, nên chỉ cần thêm dòng con vào collection là EF tự hiểu là bản ghi mới (không cần `db.Add`).
  - `AddModule` đăng ký lớp có hậu tố `Service|Issuer|Checker|Policy|Factory|Strategy`, kèm các interface `Cenvo.*` mà lớp đó cài.

### Bước 2–4: các module ✅ (cấu trúc `Domain/ Application/<Feature>/ Contracts/ Persistence/ Integration/`, mỗi project có `GlobalUsings.cs`)
- **Organization:**
  - `AppUser.SetPassword/VerifyPassword/SetRoles/SetBranches`.
  - Tách thành `AuthService`, `BranchService`, `UserService`.
  - Thêm `Contracts/IBranchStockPolicy` (`BranchService` cài).
  - Thêm `OrganizationErrors`.
- **Catalog:**
  - Tách thành `UnitService`, `CategoryService`, `ProductService`, `ProductQueryService`, `UnitConverterFactory`.
  - Thêm `Contracts/IUnitConverterFactory`, `Contracts/IProductUsageChecker` (Inventory cài; thay câu raw SQL vào `stock_movements`).
  - Thêm `CatalogErrors`.
- **Inventory:**
  - `StockDocument` tự giữ vòng đời: `CreateDraft`, `SetHeader`, `ReplaceLines`, `MarkPosted`, `MarkReceived`, `MarkCancelled`.
  - `StockBalance` tự tính giá vốn: `Receive`, `Issue`, `ReverseReceipt`.
  - `Posting/`: `StockService` (sổ kho) và 4 `IStockPostingStrategy` (Receipt, Issue, Transfer, Stocktake), thay cho `switch`.
  - Service: `WarehouseService`, `SupplierService`, `StockDocumentService`, `StockDocumentQueryService`, `StockQueryService`, `SaleStockIssuer : Contracts/ISaleStockIssuer`, `ProductUsageChecker`.
  - Thêm `InventoryErrors`.
- **Cafe:**
  - `CafeOrder` giữ toàn bộ quy tắc: `Open`, `AddLine`, `UpdateLine`, `RemoveLine`, `ApplyDiscount`, `MoveToTable`, `MoveLinesTo`, `SendToKitchen`, `Pay`, `Cancel`.
  - `Shift.Open/Close`.
  - Hàm thuần trong `Domain/Calculations/`: `PaymentCalculator`, `RecipeExpander`.
  - Service: `OrderQueryService`, `OrderEditingService`, `TableTransferService` (bỏ `goto`), `CheckoutService`, `KitchenService`, `ShiftService`, `AreaTableService`, `MenuService`, `RecipeService` (lưu công thức atomic, bỏ `ExecuteDelete`), `SalesReportService` (gom nhóm bằng SQL).
  - Handler chỉ phụ thuộc `ISaleStockIssuer` và `IUnitConverterFactory`.
  - Thêm `CafeErrors`; hằng số `CafeOrder.StockRefType` / `CodePrefix`.

### Bước 5: Api 🟡 (đang làm)
- ✅ Đã xóa `Controllers/`. Đã có `Endpoints/{Auth,Organization,Catalog,Inventory,Cafe}Endpoints.cs` (Minimal API, `MapGroup`), giữ **nguyên route và JSON** để test cũ chạy được.
- ✅ `Auth/Policies.cs` (Admin, Managers, Cashiers, Storekeepers); `CurrentUser.RunAs(ICurrentUser)`; claim đổi tên thành `CenvoClaims`.
- ✅ `ErrorHandler`: concurrency → 409, `BadHttpRequestException` → 400.
- ✅ `GlobalUsings.cs` (Api), `Hubs/KitchenHub.cs` (đã đổi using).

## Còn lại (làm theo thứ tự)

1. **`Program.cs`:**
   - `AddModule(typeof(OrganizationModel/CatalogModel/InventoryModel/CafeModel).Assembly)`.
   - Thêm using `Cenvo.Modules.Cafe.Contracts` cho `IKitchenNotifier`.
   - Bỏ `AddControllers`/`MapControllers`; thay bằng `ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()))`.
   - `AddAuthorization(o => o.AddCenvoPolicies())`.
   - Gọi `app.MapAuthEndpoints(); MapOrganizationEndpoints(); MapCatalogEndpoints(); MapInventoryEndpoints(); MapCafeEndpoints();`.
   - Khối migrate đổi `Override(...)` thành `RunAs(SystemUser.AllBranches)`.
2. **`Seed/DataSeeder.cs`:**
   - Tách thành `SeedBranchesAndUsers`, `SeedCatalog`, `SeedMenu`, `SeedFloorPlans`, `SeedOpeningStock`.
   - Dùng `RunAs(SystemUser.AllBranches / ForBranch(id))`.
   - Đổi `InventoryService` thành `StockDocumentService` (`StockDocumentInput`, `StockDocumentLineInput`).
   - Mật khẩu đặt bằng `user.SetPassword(...)`, role bằng `SetRoles`.
3. **Migration:** chưa có dữ liệu thật, nên xóa thư mục `Persistence/Migrations` rồi tạo lại `Initial` (thêm bảng `document_sequences` và vài index mới):
   `dotnet ef migrations add Initial -p src/Cenvo.Infrastructure -s src/Cenvo.Api -o Persistence/Migrations`.
   Còn 2 cảnh báo EF về global filter (Unit ↔ ProductUnit, Branch ↔ UserBranch); chưa xử lý, chỉ ghi lại.
4. **Test:**
   - Sửa namespace trong unit test: `Cenvo.Modules.Inventory.Domain` (CostCalculator), `Cenvo.Modules.Catalog.Domain` (UnitConverter), `Cenvo.Modules.Cafe.Domain` + `.Domain.Calculations` (SoldItem, RecipeItem, RecipeExpander).
   - Thêm `PaymentCalculatorTests` (tiền thối, chia tiền mặt + chuyển khoản, thiếu tiền, non-cash vượt tổng).
   - Thêm test cô lập hàng chờ bếp giữa 2 chi nhánh.
   - Chạy `dotnet test` (cần Docker) → **phải qua 100%**.
5. **Kiểm tra tiêu chí đọc code** bằng grep: không còn `goto`; không còn file `Entities.cs`; không còn raw SQL chéo module; không còn service nào trên khoảng 200 dòng.
6. **Tài liệu:**
   - Cập nhật `CLAUDE.md` và `.claude/skills/cenvo-backend/SKILL.md` theo cấu trúc mới: `Domain/`, `Application/<Feature>/`, `Contracts/`; hậu tố DI; quy tắc **không dùng `IgnoreQueryFilters` trong query có lọc chi nhánh**; `IDocumentNumberGenerator`; `ISaleStockIssuer`.
   - Thêm mục Clean Code & SOLID vào checklist review.
   - Chép plan vào `docs/PLAN.md`.

## Quyết định đã chốt (khác plan gốc, có lý do)
- **Không thêm `IClock`:** chưa có test nào cần giả lập thời gian; nguyên tắc "đơn giản trước" của dự án.
- **Không dùng FluentValidation:** các kiểm tra như "số lượng > 0" là quy tắc nghiệp vụ, đặt luôn trong method của entity.
- **Frontend:** chốt **ReactJS SPA (Vite + React Router)** theo yêu cầu 2026-11-27, không dùng Next.js.

## Lệnh hay dùng
```bash
cd backend
dotnet build
dotnet test                      # cần Docker Desktop đang chạy
dotnet run --project src/Cenvo.Api   # http://localhost:5000/swagger — admin/Admin@123, thungan1/123456
```

## GĐ3 Bán gia dụng — backend (2026-11-29) ✅

- Quy tắc đã chốt: khách gia dụng riêng (không dùng chung khách rửa xe), chung chuỗi theo SĐT, công nợ theo chi nhánh; giá cố định theo nhóm khách
  (thiếu thì dùng giá chi nhánh); serial nhập từ lúc nhập kho; sổ quỹ riêng (tiền mặt + ngân hàng), không qua ca thu ngân cà phê.
- Catalog: `Product.HasSerial` (chỉ hàng hóa), `WarrantyMonths`.
- Inventory: `StockSerial` + `StockSerialEvent` (lịch sử). Nhập/tồn đầu → InStock; xuất hủy/dùng → Disposed; chuyển kho → InTransit → nhận;
  bán → Sold; trả hàng → InStock (phiếu NT, giá vốn lúc bán). Hủy phiếu hoàn đúng thay đổi của nó, chặn khi serial đã có giao dịch sau.
  Kiểm kê không nhận hàng có serial (chỉnh lệch bằng phiếu nhập / xuất hủy). `ISaleStockIssuer.ReturnFromSale`, `IPurchaseQuery`.
- Retail: hóa đơn BH (sửa giá hoặc giảm > 10% cần quản lý duyệt, bán nợ cần khách + trong hạn mức), thu nợ PT phân bổ hóa đơn cũ trước,
  trả hàng TH (chỉ quản lý; trừ nợ, hoàn tiền phần đã trả dư), hủy hóa đơn/phiếu trả có lý do, sổ quỹ (thu/chi tay, trả NCC), phiếu bảo hành PB.
- Kiểm chứng: `dotnet test` 243/243.
- Chưa làm: giao diện; chuyển quỹ tiền mặt ↔ ngân hàng (tạm dùng 2 phiếu tay); hủy phiếu trả hàng khi serial đã bán lại bị chặn.

## GĐ3 Bán gia dụng — giao diện (2026-11-30) ✅

- `features/retail`: Bán hàng `/gia-dung/ban` (giá theo nhóm khách, chọn/quét serial, tiền mặt + chuyển khoản, phần thiếu ghi nợ,
  hộp duyệt quản lý khi sửa giá/giảm > 10%), Hóa đơn + chi tiết (in, trả hàng, hủy), Khách hàng (thu nợ), Bảo hành (tra serial/SĐT/mã HĐ,
  nhận máy → xử lý xong → trả khách). Quản lý: Công nợ (khách + NCC), Sổ quỹ (2 quỹ, phiếu thu/chi tay, hủy), Bảng giá nhóm.
- Kho: phiếu nhập có ô serial cho hàng có serial (mỗi dòng/1 serial, tự viết hoa, bỏ trùng); loại phiếu NT (nhập hàng trả) chỉ xem.
- Kiểm chứng: lint, `npm test` 98/98, build; chạy thật bán nợ có serial → hóa đơn, công nợ, sổ quỹ, tra bảo hành đúng.
- Chưa có: màn sửa sản phẩm để bật `HasSerial`/`WarrantyMonths` (hiện qua API/seed).

## GĐ5 Báo cáo & Dashboard (2026-11-30) ✅

- Quy tắc đã chốt: lãi ròng = lãi gộp cà phê + rửa xe + gia dụng − lương (bảng lương đã chốt, bỏ hoa hồng vì đã trừ ở lãi gộp rửa xe)
  − sửa chữa/bảo trì − khấu hao − hao hụt/xuất dùng/lệch kiểm kê − chi khác sổ quỹ + thu khác sổ quỹ; xem theo tháng (tối đa 12).
  Lương chia cho chi nhánh theo giờ công trong tháng (không có giờ → chia đều chi nhánh được gán). Lãi lỗ chỉ Admin (có lương).
- Module `Cenvo.Modules.Reports` (chỉ đọc, không module nào phụ thuộc): `SalesFiguresQueryService` (bán hàng theo chi nhánh × ngày),
  `ExpenseQueryService`, `MonthlyCostQueryService` (lương, khấu hao), `ProfitReportService`, `DashboardService` + `DashboardAlertService`,
  báo cáo tồn kho / gia dụng / nhân viên / thiết bị. Hàm thuần `PayrollSplit`, `ReportPeriod`, `DebtAging`.
- API `/api/reports/{dashboard,profit,inventory,retail,staff,equipment}`.
- Giao diện: trang chủ quản lý có "Hôm nay" (doanh thu từng mảng so hôm qua, đơn mở, xe chờ, cảnh báo tồn thấp / bảo trì / gói sắp hết /
  nợ quá 30 ngày); Admin toàn chuỗi thấy bảng các chi nhánh. `/bao-cao` thêm tab Gia dụng, Lãi lỗ, Tồn kho, Nhân viên, Thiết bị.
- Kiểm chứng: `dotnet test` 251/251, `npm test` 104/104, lint, build; chạy thật trên DB tạm và chụp màn hình.
- Chưa làm: xuất Excel; so sánh chi nhánh chỉ hiện chi nhánh có phát sinh.
