# UC5. Xem báo cáo thống kê

> Trạng thái: ✅ Đã duyệt
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Phụ thuộc: UC1 (hồ sơ trẻ), UC3 (phiên xem, cảnh báo ngồi gần), UC4 (nghỉ mắt, hết giờ, cho thêm giờ).

## 1. Đặc tả Use Case (dùng cho báo cáo khóa luận)

### Tổng quan UC5

| Mục | Nội dung |
|---|---|
| **Tên Use Case** | Xem báo cáo thống kê |
| **Mã** | UC5 (gồm UC5.1 – UC5.4) |
| **Tác nhân chính** | Phụ huynh |
| **Tác nhân phụ** | Server (tổng hợp số liệu) |
| **Mô tả** | Phụ huynh xem trẻ đã xem bao lâu, xem những video nào, ngồi cách màn hình trung bình bao xa, bao nhiêu lần ngồi quá gần, nghỉ mắt và hết giờ, theo ngày, theo tuần và theo tháng. |
| **Tiền điều kiện** | Phụ huynh đã đăng nhập; có hồ sơ trẻ. |
| **Hậu điều kiện** | Không thay đổi dữ liệu. |
| **Điểm kích hoạt** | Phụ huynh mở "Báo cáo" của một trẻ, hoặc bấm vào thông báo hết giờ (UC4.5). |

| Mã | Use Case con | Tác nhân |
|---|---|---|
| UC5.1 | Xem báo cáo theo ngày | Phụ huynh |
| UC5.2 | Xem báo cáo theo tuần (biểu đồ) | Phụ huynh |
| UC5.3 | Xem chi tiết các lần cảnh báo | Phụ huynh |
| UC5.4 | Xem báo cáo theo tháng (biểu đồ theo tuần) | Phụ huynh |

### UC5.1. Xem báo cáo theo ngày

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | — |

**Luồng chính**
1. Phụ huynh chọn trẻ → "Báo cáo" (mặc định là **hôm nay**).
2. Hệ thống hiện:
   - **Thời gian xem** / giới hạn (ví dụ 45 / 60 phút), kèm số phút được cho thêm nếu có.
   - **Khoảng cách trung bình** (cm) và ngưỡng đang dùng.
   - **Số lần ngồi quá gần** và tổng thời gian video bị dừng vì ngồi gần; **số lần không thấy mặt**.
   - **Số lần nghỉ mắt**; có **hết giờ** hay không; các lần **cho thêm giờ** (giờ, số phút).
   - **Danh sách video đã xem**: tiêu đề, số phút xem, khoảng cách trung bình của video đó.
3. Phụ huynh bấm mũi tên ‹ › để xem ngày trước / sau.

**Tóm tắt ở màn hình chính:** danh sách các con hiện mỗi con một thẻ "Hôm nay: 45/60 phút · 3 lần ngồi gần"; bấm vào thẻ → báo cáo hôm nay.

**Luồng thay thế**
- **A1.1** (bước 2): ngày đó trẻ chưa xem → "Hôm nay con chưa xem video nào".
- **A1.2** (bước 1): mở từ thông báo hết giờ → vào thẳng báo cáo hôm nay của đúng trẻ đó.

### UC5.2. Xem báo cáo theo tuần (biểu đồ)

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | — |

**Luồng chính**
1. Phụ huynh chuyển sang tab "Tuần" (tuần từ thứ 2 đến chủ nhật, mặc định tuần này).
2. Hệ thống hiện:
   - **Biểu đồ cột**: số phút xem mỗi ngày, có **vạch giới hạn** của ngày đó.
   - **Biểu đồ cột**: số lần ngồi quá gần mỗi ngày.
   - Tổng kết tuần: tổng phút xem, trung bình mỗi ngày, khoảng cách trung bình, tổng số lần ngồi gần, số ngày vượt giới hạn (có cho thêm giờ).
3. Phụ huynh bấm vào một cột → mở báo cáo ngày đó (UC5.1).
4. Phụ huynh bấm ‹ › để xem tuần trước / sau.

### UC5.3. Xem chi tiết các lần cảnh báo

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | — |

**Luồng chính**
1. Từ báo cáo ngày, phụ huynh bấm "Xem chi tiết cảnh báo".
2. Hệ thống hiện danh sách theo thời gian, mới nhất ở trên: **giờ**, **loại** (ngồi quá gần / nghỉ mắt / hết giờ / cho thêm giờ / không thấy mặt), **khoảng cách nhỏ nhất** (với ngồi gần), **thời gian bị dừng**, **video** đang xem.
3. Phụ huynh lọc theo loại cảnh báo.

### UC5.4. Xem báo cáo theo tháng (biểu đồ theo tuần)

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | — |

**Luồng chính**
1. Phụ huynh chuyển sang tab "Tháng" (mặc định tháng này).
2. Hệ thống hiện:
   - **Biểu đồ cột theo tuần** (4–6 cột): mỗi cột là tổng phút xem của một tuần (thứ 2 – chủ nhật) **trong tháng**; tuần vắt sang tháng khác chỉ tính những ngày thuộc tháng đang xem. Nhãn cột ghi khoảng ngày, ví dụ "1–6", "7–13".
   - Tổng kết tháng: tổng phút xem, trung bình mỗi ngày, khoảng cách trung bình, tổng số lần ngồi gần, số ngày vượt giới hạn.
3. Phụ huynh bấm vào một cột → mở báo cáo tuần đó (UC5.2).
4. Phụ huynh bấm ‹ › để xem tháng trước / sau.

**Luồng thay thế**
- **A4.1** (bước 2): cả tháng trẻ chưa xem → "Tháng này con chưa xem video nào".

### Quy tắc nghiệp vụ
- **BR5.1**: Ngày tính theo **giờ Việt Nam (UTC+7)**; server lưu thời điểm dạng UTC và đổi khi tổng hợp.
- **BR5.2**: Thời gian xem chỉ tính lúc video đang phát (BR4.3).
- **BR5.3**: Khoảng cách trung bình theo ngày/tuần = trung bình **có trọng số theo thời gian xem** của các phiên (phiên xem lâu ảnh hưởng nhiều hơn); mỗi phiên chỉ tính lúc video phát và thấy mặt (UC3 Q3-8).
- **BR5.4**: Video đã bị xóa khỏi danh sách vẫn hiện tiêu đề trong báo cáo (xóa mềm – UC2).
- **BR5.7**: Báo cáo cập nhật sau mỗi video (khi máy trẻ gửi phiên xem); dữ liệu cũ không tự xóa.
- **BR5.5**: Báo cáo chỉ có **số liệu**, không có hình ảnh (camera không lưu gì).
- **BR5.6**: Phụ huynh chỉ xem được báo cáo của **con mình**.

## 2. Yêu cầu phi chức năng liên quan
- Báo cáo ngày / tuần tải xong trong **≤ 2 giây** với dữ liệu thử nghiệm (20 tài khoản, 300 phiên, 500 cảnh báo).
- Biểu đồ tự vẽ bằng Canvas của Compose (không thêm thư viện).
- Biểu đồ đọc được trên màn hình điện thoại dọc; màu phân biệt rõ cột vượt giới hạn.

## 3. Thiết kế kỹ thuật

### Màn hình (mockup – làm trên Figma)
- Báo cáo ngày (thẻ số liệu + danh sách video).
- Báo cáo tuần (2 biểu đồ cột + tổng kết).
- Báo cáo tháng (biểu đồ cột theo tuần + tổng kết).
- Danh sách cảnh báo có bộ lọc.

### API liên quan (bản nháp – chốt ở bước thiết kế API chung)
| Phương thức | Đường dẫn | Mô tả | Quyền |
|---|---|---|---|
| GET | `/api/children/{id}/reports?from=&to=` | Tổng hợp **theo từng ngày** trong khoảng (phút xem, giới hạn, phút cho thêm, khoảng cách TB, số lần ngồi gần, nghỉ, hết giờ). Báo cáo ngày = khoảng 1 ngày; báo cáo tuần = khoảng 7 ngày | Token phụ huynh |
| GET | `/api/children/{id}/reports/videos?date=` | Video đã xem trong ngày (tiêu đề, phút, khoảng cách TB) | Token phụ huynh |
| GET | `/api/children/{id}/alerts?from=&to=&type=` | Danh sách cảnh báo | Token phụ huynh |

### Bảng CSDL liên quan
- Đọc từ `WatchSession`, `AlertEvent`, `TimeExtension`, `AllowedVideo`, `ChildProfile` – **không thêm bảng tổng hợp** (tính khi xem; dữ liệu nhỏ).
- Chỉ mục (index) `WatchSession(ChildId, StartAt)`, `AlertEvent(SessionId, OccurredAt)` để truy vấn nhanh.

## 4. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

## 5. Tiêu chí chấp nhận
> (UT) unit test, (TB) thử trên thiết bị, (API) gọi API.

- [ ] AC1. Xem 10 phút bằng bấm giờ → báo cáo hôm nay hiện 10 phút (sai lệch ≤ 5 giây) — (TB)
- [ ] AC2. Số lần ngồi gần, nghỉ mắt, hết giờ, cho thêm giờ trong báo cáo khớp với những gì đã làm khi thử — (TB) + (API)
  - 🟡 Phần API đạt (2026-12-22): gửi phiên có 1 ngồi gần (9 giây), 1 hết giờ + cho thêm 15 phút → báo cáo và danh sách cảnh báo khớp (test `ReportsApiTests` + chạy thật MySQL). Còn thử trên thiết bị.
- [x] AC3. Khoảng cách trung bình tính có trọng số theo thời gian xem — (UT) service báo cáo
  - ✅ 2026-12-22: 40 phút ở 40 cm + 5 phút ở 20 cm → 37,8 cm (`ReportServiceTests.WeightedAverage_WeightsByWatchTime`, `Daily_DistanceIsWeighted`); chạy thật MySQL cũng ra 37,8.
- [x] AC4. Phiên lúc 23:50 và 00:10 giờ Việt Nam được tính vào hai ngày khác nhau — (UT)
  - ✅ 2026-12-22: `Daily_SessionsAt2350And0010_GoToDifferentDays`; chạy thật MySQL: phiên 23:50 vào ngày 20/12, phiên 00:10 vào ngày 21/12.
- [ ] AC5. Biểu đồ tuần hiện đủ 7 ngày (ngày không xem = 0), có vạch giới hạn; bấm cột mở đúng ngày — (TB)
  - 🟡 Phần server đạt (2026-12-22): API trả đủ 7 ngày, ngày không xem = 0, mỗi ngày có `limitMinutes` (thứ 7, CN dùng giới hạn cuối tuần). Còn vẽ biểu đồ trên app.
- [x] AC6. Video đã xóa vẫn hiện đúng tiêu đề trong báo cáo cũ — (API)
  - ✅ 2026-12-22: `Videos_RemovedVideoStillHasTitle`; chạy thật: xóa video rồi xem báo cáo → vẫn có tiêu đề, `isRemoved: true`.
- [x] AC7. Phụ huynh A không xem được báo cáo con của phụ huynh B (403/404) — (API)
  - ✅ 2026-12-22: cả 3 API trả 404 với phụ huynh khác, 403 với token máy trẻ (`OtherParent_Gets404_DeviceGets403`).
- [ ] AC8. Báo cáo tải ≤ 2 giây với dữ liệu thử nghiệm — (API, đo thời gian phản hồi)
  - 🟡 2026-12-22: với dữ liệu nhỏ, báo cáo 2 ngày 0,07 giây, báo cáo tuần 0,01 giây. Đo lại khi có đủ dữ liệu thử nghiệm (tuần 9).
- [x] AC9. Unit test cho service tổng hợp báo cáo ở server — (UT)
  - ✅ 2026-12-22: `ReportServiceTests` (9 test) + `ReportsApiTests` (8 test).
- [ ] AC10. Báo cáo tháng hiện đủ các tuần của tháng (tuần không xem = 0), tổng phút các cột bằng tổng phút cả tháng; bấm cột mở đúng tuần — (TB) + (UT) hàm chia tuần trên app
  - 🟡 Phần server đạt (2026-12-22): API `reports` nhận khoảng đến 31 ngày nên gọi `from=ngày 1&to=ngày cuối tháng` là có đủ số liệu từng ngày và tổng kết tháng (không cần API mới). Còn chia tuần và vẽ trên app.

## 6. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q5-1 | Vẽ biểu đồ | Tự vẽ bằng Canvas của Compose, không thêm thư viện | 2026-12-21 |
| Q5-2 | Ghi "không thấy mặt" | Có: thêm loại `NoFace` vào `AlertEvent.Type`, hiện trong báo cáo | 2026-12-21 |
| Q5-3 | Báo cáo cập nhật khi nào | Sau mỗi video (khi máy trẻ gửi phiên xem) | 2026-12-21 |
| Q5-4 | Xem lại được bao lâu | Không giới hạn, không tự xóa dữ liệu cũ | 2026-12-21 |
| Q5-5 | Tóm tắt ở màn hình chính | Có: mỗi con một thẻ "Hôm nay: x/y phút · n lần ngồi gần" | 2026-12-21 |
| Q5-6 | Xuất PDF/Excel | Không (hướng phát triển) | 2026-12-21 |
| Q5-7 | Có báo cáo theo tháng không | Có: thêm UC5.4, biểu đồ 4–6 cột, mỗi cột một tuần (cách A – dễ đọc trên điện thoại hơn 31 cột ngày) | 2026-12-22 |
| (tổng quan Q9) | Thông báo cho phụ huynh | Chỉ gửi khi hết giờ; mọi sự kiện khác xem trong báo cáo | 2026-12-20 |

## 7. Thay đổi so với đặc tả ban đầu
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-21 | `AlertEvent.Type` thêm `NoFace` | Phụ huynh biết trẻ hay che camera (UC3 A3.4) | Bạn (2026-12-21) |
| 2026-12-22 | **API báo cáo:** `GET /reports?from=&to=` trả số liệu **từng ngày** + **tổng kết** (tổng phút, TB/ngày, khoảng cách TB, số lần ngồi gần, số ngày vượt giới hạn). Bỏ trống ngày = hôm nay; tối đa **31 ngày** một lần hỏi; ngày sai → 400. Con nhà khác → 404 | Đặc tả chưa quy định chi tiết; tổng kết tính ở server để app chỉ việc hiện | Chờ bạn xác nhận |
| 2026-12-22 | **Cách chia ngày:** phiên xem tính vào ngày nó **bắt đầu** (giống UC4); cảnh báo tính vào ngày nó **xảy ra** (để số trong báo cáo ngày khớp danh sách cảnh báo ngày đó). "Vượt giới hạn" = thời gian xem > giới hạn gốc của ngày đó. Giới hạn của các ngày cũ lấy theo **cài đặt hiện tại** (không lưu lịch sử cài đặt, để không thêm bảng) | Đặc tả chưa quy định | Chờ bạn xác nhận |
| 2026-12-22 | **Danh sách cảnh báo** gộp thêm các lần **cho thêm giờ** (từ bảng `TimeExtension`, loại `Extension`, có số phút); lọc bằng `type=TooClose\|NoFace\|Break\|TimeLimit\|Extension`; mới nhất ở trên. **Video trong ngày**: gộp các phiên cùng video, xem lâu nhất ở trên, có cờ `isRemoved` | Đặc tả liệt kê "cho thêm giờ" trong danh sách cảnh báo nhưng dữ liệu nằm ở bảng khác | Chờ bạn xác nhận |
| 2026-12-22 | Thêm **UC5.4 – báo cáo theo tháng** (biểu đồ theo tuần, cách A) và **AC10**. Server dùng lại API `reports` (khoảng ≤ 31 ngày); app tự gộp ngày thành tuần | Phụ huynh xem được xu hướng dài hạn; ít công vì server đã sẵn | Bạn (2026-12-22) |
