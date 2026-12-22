# UC4. Quản lý giới hạn thời gian và nhắc nghỉ mắt

> Trạng thái: ✅ Đã duyệt
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Phụ thuộc: UC1 (hồ sơ trẻ, PIN, máy trẻ đã ghép đôi), UC3 (trẻ đang xem video). Được dùng bởi: UC5 (báo cáo thời gian xem, số lần nghỉ/hết giờ).

## 1. Đặc tả Use Case (dùng cho báo cáo khóa luận)

### Tổng quan UC4

| Mục | Nội dung |
|---|---|
| **Tên Use Case** | Quản lý giới hạn thời gian và nhắc nghỉ mắt |
| **Mã** | UC4 (gồm UC4.1 – UC4.5) |
| **Tác nhân chính** | Phụ huynh (cài đặt, cho thêm giờ); Hệ thống (đếm giờ, nhắc nghỉ, khóa) |
| **Tác nhân phụ** | Trẻ em (nhận nhắc nhở); Firebase Cloud Messaging (gửi thông báo) |
| **Mô tả** | Phụ huynh đặt giới hạn thời gian xem mỗi ngày và chu kỳ nghỉ mắt. Khi trẻ xem, hệ thống đếm thời gian xem thực, nhắc nghỉ mắt theo quy tắc 20-20-20, nhắc khi sắp hết giờ, khóa xem khi hết giờ và báo cho phụ huynh. |
| **Tiền điều kiện** | Hồ sơ trẻ đã có cài đặt (mặc định nếu phụ huynh chưa chỉnh); máy trẻ đã ghép đôi. |
| **Hậu điều kiện** | Thời gian xem không vượt giới hạn (trừ khi phụ huynh cho thêm); các lần nghỉ mắt và hết giờ được ghi lại cho báo cáo. |
| **Điểm kích hoạt** | Phụ huynh mở "Cài đặt của con"; hoặc trẻ bắt đầu xem video (hệ thống bắt đầu đếm giờ). |

| Mã | Use Case con | Tác nhân |
|---|---|---|
| UC4.1 | Cài đặt giám sát | Phụ huynh |
| UC4.2 | Nhắc nghỉ mắt 20-20-20 | Hệ thống → Trẻ em |
| UC4.3 | Nhắc sắp hết giờ và khóa khi hết giờ | Hệ thống → Trẻ em |
| UC4.4 | Cho thêm thời gian xem | Phụ huynh (trên máy trẻ) |
| UC4.5 | Gửi thông báo hết giờ cho phụ huynh | Hệ thống (FCM) → Phụ huynh |

### UC4.1. Cài đặt giám sát

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (trên điện thoại phụ huynh) |
| **Tiền điều kiện** | Phụ huynh đã đăng nhập; có hồ sơ trẻ. |
| **Hậu điều kiện** | Cài đặt mới lưu trên server; máy trẻ áp dụng ở lần tải cài đặt kế tiếp (khi mở app, trước mỗi video). |

**Luồng chính**
1. Phụ huynh chọn trẻ → "Cài đặt".
2. Hệ thống hiện cài đặt hiện tại:
   - Giới hạn **ngày thường** (thứ 2 – thứ 6), phút/ngày.
   - Giới hạn **cuối tuần** (thứ 7, chủ nhật), phút/ngày.
   - **Chu kỳ nghỉ mắt** (phút).
   - **Ngưỡng khoảng cách** (cm).
3. Phụ huynh chỉnh và bấm "Lưu".
4. Hệ thống kiểm tra giá trị trong phạm vi cho phép (BR4.1), lưu và báo "Đã lưu".

**Ngoại lệ**
- **E1.1** (bước 4): giá trị ngoài phạm vi → giao diện không cho chọn (dùng thanh trượt / nút +/− có giới hạn); server vẫn kiểm tra lại và trả lỗi nếu sai.
- **E1.2** (bước 4): mất mạng → "Chưa lưu được, thử lại sau"; giữ nguyên giá trị trên màn hình.

### UC4.2. Nhắc nghỉ mắt 20-20-20

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Hệ thống; Trẻ em nhận nhắc nhở |
| **Tiền điều kiện** | Trẻ đang xem video. |
| **Hậu điều kiện** | Trẻ đã nghỉ 20 giây; bộ đếm nghỉ mắt bắt đầu lại; sự kiện "Break" được ghi lại. |

**Luồng chính**
1. Hệ thống đếm **thời gian xem thực** (chỉ lúc video đang phát; không tính lúc dừng vì ngồi gần – BR4.3).
2. Đủ chu kỳ nghỉ (mặc định 20 phút) → hệ thống dừng video và đọc "Đến giờ nghỉ mắt rồi, con nhìn ra xa thật xa nhé".
3. Màn hình nghỉ mắt hiện **đếm ngược 20 giây** (thay cho màn hình video, không vẽ đè lên trình phát – BR3.1).
4. Hết 20 giây → hệ thống đọc "Giỏi lắm, mình xem tiếp nhé" và **tự phát tiếp** video. Trẻ không bỏ qua được lần nghỉ.
5. Bộ đếm nghỉ mắt bắt đầu lại từ 0; hệ thống ghi sự kiện "Break".

**Luồng thay thế**
- **A2.1** (bước 2): đúng lúc đó trẻ đang bị dừng vì ngồi gần (UC3) → chờ trẻ lùi ra rồi mới bắt đầu nghỉ.
- **A2.2** (bất kỳ lúc nào): trẻ **không xem liên tục > 5 phút** (tắt app hoặc không phát video) → bộ đếm nghỉ mắt bắt đầu lại từ 0 (quyết định 8c: tắt app, ở màn danh sách hoặc tự dừng video đều tính là không xem).
- **A2.3** (bước 2): còn < 2 phút là hết giờ trong ngày → bỏ qua lần nghỉ này (sắp khóa xem rồi).

### UC4.3. Nhắc sắp hết giờ và khóa khi hết giờ

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Hệ thống; Trẻ em |
| **Tiền điều kiện** | Trẻ đang ở chế độ Trẻ em. |
| **Hậu điều kiện** | Hết giờ → không xem được video đến ngày hôm sau (trừ khi phụ huynh cho thêm – UC4.4). |

**Luồng chính**
1. Hệ thống tính **thời gian đã xem hôm nay** = tổng của mọi máy của trẻ (lấy từ server) + phần máy này chưa gửi lên.
2. Còn **5 phút** → hệ thống đọc "Còn 5 phút nữa là hết giờ xem hôm nay rồi nhé" (không dừng video).
3. Hết giờ → hệ thống **dừng video ngay** (kể cả đang giữa video), đọc "Hết giờ xem hôm nay rồi, mai mình xem tiếp nhé", hiện **màn hình khóa**.
4. Hệ thống ghi sự kiện "TimeLimit" và gửi lên server (kích hoạt UC4.5).
5. Màn hình khóa có nút "Bố mẹ cho thêm giờ" (UC4.4) và nút "Thoát" bằng PIN (UC3.5).

**Luồng thay thế**
- **A3.1** (khi mở app): hôm nay đã hết giờ → vào thẳng màn hình khóa, không mở danh sách video.
- **A3.2** (qua 0 giờ đêm): sang ngày mới → thời gian xem về 0, giới hạn lấy theo ngày mới (ngày thường/cuối tuần).

**Ngoại lệ**
- **E3.1**: mất mạng → máy dùng số liệu lưu lần gần nhất cộng phần đã xem trên máy này (có thể lệch nếu trẻ vừa xem trên máy khác – chấp nhận).

### UC4.4. Cho thêm thời gian xem

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (trên máy trẻ) |
| **Tiền điều kiện** | Máy trẻ đang ở màn hình khóa hết giờ . |
| **Hậu điều kiện** | Giới hạn hôm nay tăng thêm số phút đã chọn; lần cho thêm được ghi lại cho báo cáo. |

**Luồng chính**
1. Phụ huynh bấm "Bố mẹ cho thêm giờ".
2. App yêu cầu nhập PIN (kiểm tra trên máy như UC3.5).
3. App hiện lựa chọn: **+15 / +30 / +60 phút**.
4. Phụ huynh chọn → app mở khóa, trẻ xem tiếp; app gửi lần cho thêm lên server.

**Ngoại lệ**
- **E4.1** (bước 2): PIN sai → như UC3.5 (sai 5 lần khóa nhập 1 phút).
- **E4.2** (bước 4): mất mạng → vẫn cho thêm trên máy; gửi lên server khi có mạng.

### UC4.5. Gửi thông báo hết giờ cho phụ huynh

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Hệ thống (server + FCM); Phụ huynh nhận |
| **Tiền điều kiện** | Điện thoại phụ huynh đã đăng nhập và đã cho phép thông báo. |
| **Hậu điều kiện** | Phụ huynh nhận thông báo trên điện thoại. |

**Luồng chính**
1. Server nhận sự kiện "TimeLimit" từ máy trẻ (UC4.3 bước 4).
2. Server gửi thông báo qua FCM đến **mọi điện thoại phụ huynh** đã đăng nhập tài khoản đó: "<Tên trẻ> đã hết giờ xem hôm nay (<x> phút)".
3. Phụ huynh bấm thông báo → mở báo cáo hôm nay của trẻ (UC5.1).

**Ngoại lệ**
- **E5.1**: phụ huynh tắt thông báo / chưa có FCM token → không gửi; sự kiện vẫn có trong báo cáo.
- **E5.2**: máy trẻ mất mạng lúc hết giờ → sự kiện gửi lên muộn; server chỉ gửi thông báo nếu sự kiện xảy ra trong vòng 1 giờ trước, muộn hơn thì chỉ ghi vào báo cáo.

### Quy tắc nghiệp vụ
- **BR4.1**: Mặc định: ngày thường 60 phút, cuối tuần 90 phút, nghỉ mỗi 20 phút, ngưỡng 30 cm. Phạm vi: giới hạn mỗi ngày 15–240 phút (bước 15); chu kỳ nghỉ 10–40 phút; ngưỡng khoảng cách 25–45 cm.
- **BR4.2**: Cuối tuần = thứ 7 và chủ nhật, theo ngày giờ trên máy trẻ. Không xử lý ngày lễ.
- **BR4.3**: Thời gian xem chỉ tính lúc video **đang phát**. Không tính: lúc nghỉ mắt, lúc dừng vì ngồi gần, lúc dừng vì không thấy mặt, lúc trẻ tự dừng (quyết định 8b).
- **BR4.4**: Giới hạn **tính chung** cho mọi máy của cùng một trẻ (quyết định Q2 tổng quan).
- **BR4.5**: Thời gian nghỉ mắt cố định **20 giây** (quy tắc 20-20-20); phụ huynh chỉ chỉnh chu kỳ.
- **BR4.6**: Thời gian cho thêm chỉ có hiệu lực **trong ngày hôm đó**.

## 2. Yêu cầu phi chức năng liên quan
- Sai lệch thời gian xem đếm được so với bấm giờ thật ≤ 5 giây / 30 phút.
- Câu nhắc bằng giọng nói tiếng Việt, đọc chậm (như UC3).
- Màn hình nghỉ mắt và màn hình khóa chữ to, có hình minh họa đơn giản cho trẻ.

## 3. Thiết kế kỹ thuật

### Màn hình (mockup – làm trên Figma)
- Phụ huynh: màn "Cài đặt của con" (2 giới hạn, chu kỳ nghỉ, ngưỡng khoảng cách).
- Trẻ: màn nghỉ mắt (đếm ngược 20 giây); màn khóa hết giờ (nút "Bố mẹ cho thêm giờ", "Thoát").
- Hộp thoại nhập PIN + chọn số phút cho thêm.

### API liên quan (bản nháp – chốt ở bước thiết kế API chung)
| Phương thức | Đường dẫn | Mô tả | Quyền |
|---|---|---|---|
| GET | `/api/children/{id}/settings` | Xem cài đặt của trẻ | Token phụ huynh |
| PUT | `/api/children/{id}/settings` | Lưu cài đặt | Token phụ huynh |
| GET | `/api/devices/me/config` | (đã có ở UC3) thêm: giới hạn hôm nay, số giây đã xem hôm nay trên mọi máy, số phút cho thêm hôm nay | Token thiết bị |
| POST | `/api/devices/me/extensions` | Ghi lần cho thêm giờ | Token thiết bị |
| POST | `/api/sessions` | (đã có ở UC3) phiên xem kèm sự kiện Break / TimeLimit; server gửi FCM khi có TimeLimit | Token thiết bị |
| PUT | `/api/auth/fcm-token` | Điện thoại phụ huynh đăng ký nhận thông báo | Token phụ huynh |

### Bảng CSDL liên quan
- `ChildProfile`: thay `DailyLimitMinutes` bằng **`WeekdayLimitMinutes`, `WeekendLimitMinutes`** (đã chốt ở 8a); giữ `BreakIntervalMinutes`, `DistanceThresholdCm`.
- `AlertEvent.Type`: dùng `Break`, `TimeLimit` (đã có trong bản nháp).
- **Bảng mới `TimeExtension`** (Id, ChildId, Date, Minutes, CreatedAt).
- **Bảng mới `ParentDevice`** (Id, ParentId, FcmToken, LastSeenAt) – mỗi điện thoại phụ huynh đã đăng nhập một dòng.

## 4. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

## 5. Tiêu chí chấp nhận
> (UT) unit test, (TB) thử trên thiết bị, (API) gọi API.

- [ ] AC1. Lưu cài đặt trên máy phụ huynh → máy trẻ áp dụng ở video kế tiếp — (TB) · 2026-12-22: **đạt một phần** – lưu xong, API cấu hình của máy trẻ trả ngay giá trị mới (test + MySQL); còn thử trên app
- [x] AC2. Server từ chối giá trị ngoài phạm vi — (API) + (UT) · 2026-12-22: 13 test `SettingsPolicyTests` + API trả 400 kèm câu tiếng Việt, giữ giá trị cũ
- [ ] AC3. Bộ đếm chỉ tính lúc video đang phát (không tính nghỉ mắt, dừng vì ngồi gần, tự dừng) — (UT)
- [ ] AC4. Đủ chu kỳ nghỉ → video dừng, nghe câu nhắc, đếm ngược 20 giây rồi xem tiếp — (UT) + (TB, đặt chu kỳ 10 phút để thử)
- [ ] AC5. Không xem > 5 phút → bộ đếm nghỉ mắt về 0 — (UT)
- [ ] AC6. Còn 5 phút → nghe câu nhắc; hết giờ → video dừng, hiện màn hình khóa — (UT) + (TB, đặt giới hạn 15 phút)
- [ ] AC7. Giới hạn ngày thường / cuối tuần áp dụng đúng theo thứ trong tuần — (UT) · 2026-12-22: **đạt một phần** – server chọn đúng giới hạn thứ 2–6 / thứ 7–CN (UT); còn bộ đếm trên app
- [x] AC8. Xem 10 phút trên máy 1 rồi mở máy 2 → máy 2 hiện đúng thời gian còn lại — (TB, cần 2 máy) hoặc (API) · 2026-12-22: máy 1 gửi phiên → cấu hình máy 2 có `watchedSecondsToday` cộng cả 2 máy (test + MySQL)
- [ ] AC9. Hết giờ → điện thoại phụ huynh nhận thông báo trong ≤ 1 phút (khi có mạng) — (TB)
- [ ] AC10. Cho thêm 15 phút bằng PIN → xem tiếp được đúng 15 phút; báo cáo ghi lần cho thêm — (TB) + (API) · 2026-12-22: **đạt một phần** – server lưu lần cho thêm, gửi lại không cộng 2 lần, cấu hình có `extensionMinutesToday` (test + MySQL); còn thử trên app và kiểm tra báo cáo (UC5)
- [ ] AC11. Qua 0 giờ → thời gian xem về 0 — (UT) · 2026-12-22: **đạt một phần** – server tính "hôm nay" theo 0 giờ Việt Nam (UT); còn bộ đếm trên app
- [x] AC12. Unit test cho service cài đặt và tính thời gian xem theo ngày ở server — (UT) · 2026-12-22: `SettingsPolicyTests`, `WatchTimeServiceTests` đạt

## 6. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q4-1 | Mặc định và phạm vi | Ngày thường 60 phút, cuối tuần 90 phút, nghỉ mỗi 20 phút, ngưỡng 30 cm. Giới hạn 15–240 phút (bước 15), chu kỳ nghỉ 10–40 phút | 2026-12-21 |
| Q4-2 | Hết giờ giữa chừng video | Dừng ngay | 2026-12-21 |
| Q4-3 | Bỏ qua nghỉ mắt | Không cho bỏ qua | 2026-12-21 |
| Q4-4 | Hết 20 giây nghỉ | Tự phát tiếp | 2026-12-21 |
| Q4-5 | "Không xem > 5 phút" (8c) | Mọi lúc video không phát quá 5 phút liền (tắt app, ở danh sách, tự dừng) | 2026-12-21 |
| Q4-6 | Nghỉ mắt khi sắp hết giờ | Còn < 2 phút thì bỏ qua lần nghỉ | 2026-12-21 |
| Q4-7 | Cho thêm giờ ở đâu | Chỉ ở màn hình khóa hết giờ | 2026-12-21 |
| Q4-8 | Thông báo hết giờ đến muộn | Chỉ gửi nếu sự kiện trong vòng 1 giờ trước; muộn hơn chỉ ghi báo cáo | 2026-12-21 |
| Q4-9 | Lưu lần cho thêm giờ | Thêm bảng `TimeExtension` | 2026-12-21 |
| Q4-10 | Nhiều điện thoại phụ huynh | Thêm bảng `ParentDevice`; mọi điện thoại đã đăng nhập đều nhận thông báo | 2026-12-21 |
| (tổng quan Q8) | Giới hạn thời gian | 8a giới hạn riêng ngày thường/cuối tuần; 8b nghỉ mắt và lúc dừng vì ngồi gần không tính giờ xem; 8c không xem > 5 phút thì bộ đếm nghỉ bắt đầu lại | 2026-12-20 |
| (tổng quan Q9) | Thông báo cho phụ huynh | Chỉ gửi khi hết giờ; còn lại xem trong báo cáo | 2026-12-20 |
| Q4-11 | Có cần FCM không, có cách khác? | **Giữ FCM** (miễn phí, thông báo đến ngay kể cả khi app tắt). Dự phòng: nếu cấu hình Firebase bị kẹt thì tạm dùng thông báo trong app (thẻ "hết giờ lúc …" ở màn chính, UC5 Q5-5) và ghi FCM là hướng phát triển. Đã cân nhắc và không chọn: app tự hỏi server định kỳ (trễ ≥ 15 phút), email, OneSignal (bên dưới vẫn là FCM) | 2026-12-22 |

## 7. Thay đổi so với đặc tả ban đầu
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-21 | `ChildProfile`: `DailyLimitMinutes` → `WeekdayLimitMinutes` + `WeekendLimitMinutes` | Quyết định 8a | Bạn (2026-12-20) |
| 2026-12-21 | Thời gian dừng vì **không thấy mặt** cũng không tính giờ xem (BR4.3) | Đồng bộ với UC3 A3.4 | Bạn (2026-12-21) |
| 2026-12-21 | Thêm bảng `TimeExtension` | Ghi lần cho thêm giờ cho báo cáo (Q4-9) | Bạn (2026-12-21) |
| 2026-12-21 | Thêm bảng `ParentDevice` | Bố và mẹ cùng nhận thông báo (Q4-10) | Bạn (2026-12-21) |
| 2026-12-22 | `GET/PUT /api/children/{id}/settings`: gửi/nhận cả 4 giá trị một lúc; sai phạm vi → 400 kèm câu tiếng Việt, giữ giá trị cũ; con nhà khác → 404 | Đặc tả chưa quy định chi tiết | Chờ bạn xác nhận |
| 2026-12-22 | "Hôm nay" do server tính theo giờ Việt Nam (0 giờ VN); phiên vắt qua 0 giờ tính cho ngày **bắt đầu**. API cấu hình trả thêm `today`, `todayLimitMinutes`, `watchedSecondsToday`, `extensionMinutesToday`; app so `today` với ngày trên máy (BR4.2) | Đặc tả chưa quy định cách chia ngày | Chờ bạn xác nhận |
| 2026-12-22 | `POST /api/devices/me/extensions`: app gửi số phút + **thời điểm bấm** (`grantedAt`). Ngày được cộng = ngày lúc bấm (gửi muộn qua 0 giờ vẫn tính đúng ngày cũ). Gửi lại cùng thời điểm + số phút → 200, không cộng 2 lần. Từ chối: số phút khác 15/30/60, thời điểm ở tương lai quá 5 phút hoặc cũ quá 7 ngày | Chống cộng trùng khi mất mạng (E4.2) mà **không phải thêm cột** vào bảng `TimeExtension` | Chờ bạn xác nhận |
