# UC3. Xem video có giám sát khoảng cách

> Trạng thái: ✅ Đã duyệt (Q3-1 tạm hoãn theo Q6 tổng quan)
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Phụ thuộc: UC1.6 (máy trẻ đã ghép đôi), UC2 (có danh sách video), UC4 (giới hạn thời gian, nghỉ mắt).

## 1. Đặc tả Use Case (dùng cho báo cáo khóa luận)

### Tổng quan UC3

| Mục | Nội dung |
|---|---|
| **Tên Use Case** | Xem video có giám sát khoảng cách |
| **Mã** | UC3 (gồm UC3.1 – UC3.6) |
| **Tác nhân chính** | Trẻ em |
| **Tác nhân phụ** | Phụ huynh (hiệu chuẩn, thoát bằng PIN); Hệ thống (module đo khoảng cách, server) |
| **Mô tả** | Trẻ chọn và xem video trong danh sách được phép. Trong lúc xem, camera trước ước lượng khoảng cách mắt – màn hình; ngồi quá gần liên tục thì video tự dừng và app nhắc bằng giọng nói, lùi ra đủ xa thì video phát tiếp. Phiên xem và các lần cảnh báo được ghi lại gửi lên server. |
| **Tiền điều kiện** | Máy của trẻ đã ghép đôi (UC1.6); app đang ở chế độ Trẻ em và đã ghim màn hình; còn thời gian xem trong ngày (UC4). |
| **Hậu điều kiện** | Phiên xem (thời gian xem thực, khoảng cách trung bình) và các lần cảnh báo được lưu trên server. |
| **Điểm kích hoạt** | Trẻ mở app trên máy của mình. |

### UC3.1. Chọn video trong danh sách được phép

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Trẻ em |
| **Tiền điều kiện** | Như tổng quan UC3. |
| **Hậu điều kiện** | Màn hình xem video mở với video đã chọn. |

**Luồng chính**
1. App tải danh sách video được phép của trẻ từ server.
2. App hiển thị danh sách dạng lưới: ảnh thu nhỏ lớn + tiêu đề, chữ to.
3. Trẻ chạm vào một video.
4. App mở màn hình xem video (UC3.2).

**Luồng thay thế**
- **A1.1** (bước 2): danh sách trống → hiện "Chưa có video nào, con nhờ bố mẹ thêm nhé".

**Ngoại lệ**
- **E1.1** (bước 1): không tải được danh sách (mất mạng, lỗi server) → hiện "Không tải được danh sách" + nút Thử lại.
- **E1.2**: hết thời gian xem trong ngày → không mở danh sách, hiện màn hình khóa của UC4.3.

### UC3.2. Xem video

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Trẻ em |
| **Tiền điều kiện** | Đã chọn video (UC3.1); app có quyền camera. |
| **Hậu điều kiện** | Phiên xem được ghi nhận (UC3.6). |
| **Quan hệ** | ≪include≫ UC3.3 Giám sát khoảng cách; ≪include≫ UC3.6 Ghi nhận phiên xem. |

**Luồng chính**
1. App nạp video vào trình phát YouTube chính thức và bật camera trước.
2. Trẻ bấm Phát; video phát, đồng thời bắt đầu giám sát khoảng cách (UC3.3) và bắt đầu phiên xem (UC3.6).
3. Trẻ có thể bấm Dừng / Phát.
4. Video kết thúc → app quay về danh sách (UC3.1), kết thúc phiên xem.

**Luồng thay thế**
- **A2.1** (bước 3): trẻ bấm Dừng → camera tắt để tiết kiệm pin; bấm Phát lại → camera bật lại.
- **A2.2** (bất kỳ lúc nào): trẻ bấm Quay lại → dừng video, quay về danh sách, kết thúc phiên xem.
- **A2.3**: đến giờ nghỉ mắt hoặc hết giờ → xử lý theo UC4.2 / UC4.3.

**Ngoại lệ**
- **E2.1** (bước 1): video không phát được trong app (giới hạn độ tuổi, bị chặn nhúng, bị xóa) → hiện "Video này không xem được, con chọn video khác nhé", quay về danh sách; hệ thống báo về server để đánh dấu video "không xem được" (phụ huynh thấy ở UC2.2).
- **E2.2** (bước 1): không có quyền camera hoặc camera lỗi → KHÔNG phát video, hiện "Nhờ bố mẹ bật camera để con xem video nhé".

### UC3.3. Giám sát khoảng cách

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Hệ thống (module đo khoảng cách); Trẻ em nhận cảnh báo |
| **Tiền điều kiện** | Video đang phát; camera trước đang bật. |
| **Hậu điều kiện** | Mỗi lần ngồi quá gần được ghi thành một sự kiện cảnh báo (UC3.6). |

**Luồng chính**
1. Hệ thống phân tích ~5 khung hình/giây, ước lượng khoảng cách bằng phương pháp A (ML Kit) và B (MediaPipe), làm mượt ~1 giây.
2. Khi có nhiều khuôn mặt, hệ thống đo người gần màn hình nhất.
3. Khoảng cách < ngưỡng (mặc định 30 cm) **liên tục ≥ 3 giây** → hệ thống dừng video và đọc "Con ngồi xa màn hình ra một chút nhé"; nếu trẻ vẫn ngồi gần thì **nhắc lại mỗi 10 giây**.
4. Trẻ lùi ra, khoảng cách ≥ ngưỡng **liên tục ≥ 1 giây** → hệ thống phát tiếp video.
5. Hệ thống ghi sự kiện cảnh báo: thời điểm, khoảng cách nhỏ nhất, thời gian bị dừng.

**Luồng thay thế**
- **A3.1** (bước 3): trẻ chỉ ghé lại gần < 3 giây rồi lùi ra → không cảnh báo.
- **A3.2** (sau bước 3): không thấy mặt trẻ → video giữ nguyên trạng thái dừng; chỉ phát tiếp khi thấy lại trẻ ngồi đủ xa.
- **A3.4** (bất kỳ lúc nào video đang phát): không thấy mặt trẻ liên tục **5 giây** → dừng video, nhắc "Con nhìn vào màn hình nhé"; thấy lại mặt trẻ ngồi đủ xa → phát tiếp. Video cũng chỉ bắt đầu phát khi đã thấy mặt trẻ.
- **A3.3** (bước 4): trẻ đã tự bấm Dừng trong lúc cảnh báo → khi lùi ra video KHÔNG tự phát lại.

**Quy tắc nghiệp vụ**
- **BR3.1**: Chỉ dừng video bằng lệnh của trình phát YouTube; không vẽ lớp che lên trình phát (điều khoản YouTube).
- **BR3.2**: Hình ảnh camera chỉ xử lý trong bộ nhớ, không lưu, không gửi đi; chỉ con số khoảng cách được ghi lại.
- **BR3.3**: Camera vẫn chạy trong lúc video bị dừng do cảnh báo (để biết khi nào trẻ lùi ra); chỉ tắt khi trẻ tự dừng video hoặc app ra nền.
- **BR3.4**: Ngưỡng khoảng cách lấy từ cài đặt của trẻ (UC4.1), mặc định 30 cm, phạm vi 25–45 cm.

### UC3.4. Hiệu chuẩn khoảng cách (tùy chọn)

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (thao tác trên máy của trẻ) |
| **Tiền điều kiện** | Phụ huynh đã nhập PIN để vào phần cài đặt trên máy trẻ. |
| **Hậu điều kiện** | Hằng số hiệu chuẩn được lưu trên máy trẻ và được ưu tiên dùng để đo. |

**Luồng chính**
1. Phụ huynh chọn "Tăng độ chính xác (hiệu chuẩn)".
2. App hiện hướng dẫn: cho trẻ ngồi cách màn hình đúng 30 cm (dùng thước), nhìn thẳng.
3. App hiện khoảng cách đang đo; khi thấy mặt, nút "Hiệu chuẩn" sáng lên.
4. Phụ huynh bấm "Hiệu chuẩn" → app lưu hằng số và báo thành công.

**Luồng thay thế**
- **A4.1**: phụ huynh bấm "Xóa hiệu chuẩn" → quay về đo tự động.

**Ngoại lệ**
- **E4.1** (bước 4): không thấy khuôn mặt → báo "Chưa thấy khuôn mặt", không lưu.

### UC3.5. Thoát chế độ Trẻ em bằng PIN

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | App đang ghim màn hình ở chế độ Trẻ em. |
| **Hậu điều kiện** | App bỏ ghim màn hình; phụ huynh dùng được máy bình thường hoặc vào cài đặt trên máy trẻ. |

**Luồng chính**
1. Phụ huynh bấm nút "Thoát" (nhỏ, ở góc màn hình).
2. App hiện bàn phím nhập PIN.
3. Phụ huynh nhập PIN; app **so khớp ngay trên máy** với bản băm PIN đã đồng bộ từ server (không cần mạng).
4. App bỏ ghim màn hình và mở menu: Thoát app / Cài đặt trên máy này / Hiệu chuẩn (UC3.4).

**Luồng thay thế**
- **A5.2** (đồng bộ PIN): phụ huynh đổi PIN trên điện thoại phụ huynh (UC1.3) → server lưu bản băm mới; máy trẻ nhận bản băm mới ở lần tải cài đặt kế tiếp (khi mở app và trước mỗi video). Chưa có mạng → máy trẻ dùng bản băm đã lưu trước đó.
- **A5.1** (lần đầu mở chế độ Trẻ em): app bật ghim màn hình; Android hỏi xác nhận; app hướng dẫn phụ huynh bật "Yêu cầu mã PIN trước khi bỏ ghim" trong Cài đặt.

**Ngoại lệ**
- **E5.1** (bước 3): PIN sai → báo "Mã PIN chưa đúng"; sai 5 lần liên tiếp → khóa nhập 1 phút.

### UC3.6. Ghi nhận phiên xem và cảnh báo

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Hệ thống |
| **Tiền điều kiện** | Video bắt đầu phát (UC3.2). |
| **Hậu điều kiện** | Server lưu phiên xem và các sự kiện cảnh báo của phiên. |

**Luồng chính**
1. Khi video bắt đầu phát lần đầu, app tạo phiên xem (trẻ, video, thời điểm bắt đầu).
2. Trong phiên, app cộng dồn **thời gian video thực sự phát** (không tính lúc dừng, lúc bị cảnh báo, lúc nghỉ mắt) và tính khoảng cách trung bình.
3. Mỗi lần cảnh báo ngồi gần (UC3.3) được thêm vào phiên.
4. Khi phiên kết thúc (video hết, quay lại danh sách, app ra nền, hết giờ), app gửi phiên + cảnh báo lên server.

**Ngoại lệ**
- **E6.1** (bước 4): gửi không được (mất mạng) → lưu tạm trên máy, tự gửi lại khi có mạng; người dùng không phải làm gì.

## 2. Yêu cầu phi chức năng liên quan
- Độ trễ từ lúc ngồi quá gần đến lúc dừng video ≤ 4 giây (gồm 3 giây chống báo nhầm).
- Phân tích tối đa ~5 khung hình/giây; camera tắt khi trẻ tự dừng video hoặc app ra nền (tiết kiệm pin, mục tiêu ≤ 3%/giờ).
- Quyền riêng tư: không lưu, không gửi hình ảnh (BR3.2).
- Giao diện cho trẻ 4–12 tuổi: chữ to, ít chữ, giọng nói tiếng Việt.

## 3. Thiết kế kỹ thuật

### Màn hình (mockup – làm trên Figma)
- Danh sách video (lưới ảnh lớn).
- Xem video: trình phát ở trên; dòng trạng thái khoảng cách; nút Quay lại; nút Thoát nhỏ ở góc.
- Hộp nhập PIN.
- Hiệu chuẩn (chế độ phụ huynh trên máy trẻ).

### API liên quan (bản nháp – chốt ở bước thiết kế API chung)
| Phương thức | Đường dẫn | Mô tả | Quyền |
|---|---|---|---|
| GET | `/api/devices/me/videos` | Danh sách video được phép của trẻ gắn với máy này | Token thiết bị |
| GET | `/api/devices/me/config` | Ngưỡng khoảng cách, giới hạn thời gian, chu kỳ nghỉ, **bản băm PIN** phụ huynh | Token thiết bị |
| POST | `/api/sessions` | Gửi một phiên xem (kèm các cảnh báo của phiên) | Token thiết bị |

### Bảng CSDL liên quan
- `AllowedVideo` (đọc), `ChildProfile.DistanceThresholdCm` (đọc), `WatchSession` (ghi), `AlertEvent` (ghi, Type = TooClose).

### Đã có từ thử nghiệm kỹ thuật (tái sử dụng)
- `DistanceMonitor`, `FaceDistanceAnalyzer`, `FaceSelector` (đo, chọn người gần nhất), `TooCloseDetector` (quy tắc 3 giây / 1 giây), `VoiceReminder` (TTS tiếng Việt), `GuardedVideoPlayer` (dừng / phát tiếp).

## 4. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

## 5. Tiêu chí chấp nhận
> (UT) unit test · (TB) thử trên thiết bị · (API) gọi API

- [ ] AC1. Danh sách chỉ hiện video phụ huynh đã thêm cho đúng trẻ đó — (TB) + (API) · 2026-12-22: **đạt một phần** – API `devices/me/videos` chỉ trả video của đúng trẻ, ẩn video đã xóa và video ⚠ (test + MySQL); còn thử trên app
- [x] AC2. Ngồi < 30 cm liên tục 3 giây → video dừng trong ≤ 4 giây và nghe câu nhắc tiếng Việt — (UT) `TooCloseDetectorTest` + (TB) thử nghiệm 2026-12-21
- [x] AC3. Ghé lại gần < 3 giây rồi lùi ra → không dừng video — (UT)
- [x] AC4. Lùi ra ≥ ngưỡng ~1 giây → video tự phát tiếp — (UT) + (TB) thử nghiệm 2026-12-21
- [ ] AC5. Trẻ tự bấm Dừng thì khi lùi ra video không tự phát lại — (TB) _(đã có trong code thử nghiệm, chưa kiểm tra riêng)_
- [ ] AC6. Đang cảnh báo mà không thấy mặt → video vẫn dừng — (UT ✅) + (TB)
- [ ] AC7. Có 2 người trong khung hình → đo người gần hơn — (UT ✅) + (TB: đo lại thực nghiệm "2 người")
- [ ] AC8. Video không phát được → hiện thông báo và quay về danh sách — (TB)
- [ ] AC9. Bấm Home/Back khi đang ghim không thoát được app; thoát chỉ bằng PIN đúng — (TB)
- [ ] AC10. Sau khi xem, server có phiên với thời gian xem thực (sai lệch ≤ 5 giây so với bấm giờ) và đủ các lần cảnh báo — (API) + (TB) · 2026-12-22: **đạt một phần** – server lưu đúng phiên + đủ cảnh báo, giờ đổi đúng sang UTC (test + MySQL); còn đo bấm giờ trên máy
- [ ] AC11. Mất mạng khi kết thúc phiên → có mạng lại thì phiên được gửi lên, không mất — (TB) · 2026-12-22: **đạt một phần** – server nhận gửi lại cùng mã phiên không ghi trùng (test + MySQL); còn phần lưu tạm trên app
- [ ] AC12. Không có ảnh camera nào được lưu trong bộ nhớ máy hoặc gửi đi — (kiểm tra code + thư mục app)
- [ ] AC14. Che camera / không thấy mặt trong lúc phát → video dừng sau 5 giây; thấy lại mặt → phát tiếp — (UT) + (TB)
- [ ] AC15. Vẫn ngồi gần sau câu nhắc đầu → câu nhắc lặp lại khoảng mỗi 10 giây — (UT) + (TB)
- [ ] AC16. Từ chối quyền camera → không phát được video, hiện câu nhờ bố mẹ — (TB)
- [ ] AC13. Chạy liên tục 30 phút không văng; ghi lại % pin tiêu thụ — (TB)

## 6. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q3-1 | Con số dùng để cảnh báo | **Tạm hoãn** (cùng câu Q6 tổng quan). Tạm dùng thứ tự ưu tiên hiện có; chốt sau 60 lượt đo | 2026-12-21 |
| Q3-2 | Trẻ vẫn ngồi gần sau câu nhắc đầu | Nhắc lại mỗi 10 giây cho đến khi lùi ra | 2026-12-21 |
| Q3-3 | Không có camera | Không cho xem video, hiện câu nhờ bố mẹ cấp quyền camera. **Thêm:** phải thấy mặt trẻ thì video mới phát (xem Q3-10) | 2026-12-21 |
| Q3-7 | Một "phiên xem" là gì | Một lần xem một video: từ lúc bắt đầu phát đến khi rời màn hình video | 2026-12-21 |
| Q3-8 | Khoảng cách trung bình của phiên | Chỉ tính lúc video đang phát và thấy mặt trẻ | 2026-12-21 |
| Q3-9 | Hiệu chuẩn lưu ở đâu | Chỉ trên máy trẻ, không gửi server | 2026-12-21 |
| Q3-10 | Không thấy mặt trẻ khi đang phát | Không thấy mặt liên tục 5 giây → dừng video, nhắc "Con nhìn vào màn hình nhé"; thấy lại mặt ngồi đủ xa → phát tiếp | 2026-12-21 |
| Q3-6 | Kiểm tra PIN thoát ở đâu | Lưu và đổi PIN trên **server** (dạng băm BCrypt); máy trẻ tải **bản băm** về khi lấy cài đặt và **kiểm tra ngay trên máy**, không cần mạng. Sai 5 lần → khóa nhập 1 phút. Cần thư viện BCrypt nhỏ cho Android | 2026-12-21 |
| Q3-4 | Video kết thúc | Quay về danh sách, không tự phát video tiếp theo | 2026-12-21 |
| Q3-5 | Video không phát được | Báo cho trẻ + quay về danh sách; **và** báo về server để video có dấu "⚠ Không xem được" trong danh sách của phụ huynh (thêm cột ở bảng `AllowedVideo`) | 2026-12-21 |

## 7. Thay đổi so với đặc tả ban đầu
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-22 | `GET /api/devices/me/videos`: chỉ video của trẻ gắn với máy, bỏ video đã xóa và video ⚠, mới nhất ở trên | Đặc tả chưa quy định | Bạn (2026-12-22) |
| 2026-12-22 | `GET /api/devices/me/config` trả: tên + năm sinh trẻ, ngưỡng khoảng cách, giới hạn ngày thường/cuối tuần, chu kỳ nghỉ, bản băm PIN (null nếu chưa đặt PIN). Phần "đã xem hôm nay, cho thêm hôm nay" thêm ở UC4 | Đặc tả chưa quy định chi tiết | Bạn (2026-12-22) |
| 2026-12-22 | `POST /api/sessions`: phiên mới → 201; gửi lại cùng `ClientSessionId` → 200, trả phiên cũ, **không ghi đè**; mã phiên của trẻ khác → 409 | Chống trùng khi gửi lại (E6.1) | Bạn (2026-12-22) |
| 2026-12-22 | Server từ chối (400) số liệu vô lý: kết thúc trước bắt đầu, phiên dài quá 1 ngày, thời gian xem dài hơn phiên quá 5 giây, cảnh báo nằm ngoài phiên, cảnh báo ngồi gần không có khoảng cách, quá 500 cảnh báo. Giờ gửi kèm múi giờ, lưu UTC; số làm tròn 1 chữ số | Giữ báo cáo UC5 không bị sai | Bạn (2026-12-22) |
| 2026-12-22 | Phiên của video đã bị xóa trong lúc trẻ đang xem vẫn được nhận (A3.2); video của trẻ khác → 404. API nhận sẵn cả 4 loại cảnh báo (Break, TimeLimit dùng ở UC4; gửi FCM làm ở UC4.5) | Đặc tả chưa quy định | Bạn (2026-12-22) |
| 2026-12-21 | BR3.3: camera vẫn chạy khi video bị dừng do cảnh báo (CLAUDE.md mục 6 ghi "dừng camera khi video tạm dừng") | Nếu tắt camera thì không biết khi nào trẻ lùi ra để phát tiếp | Bạn (2026-12-21) |
| 2026-12-21 | Thêm A3.4: không thấy mặt trẻ thì dừng video, chỉ phát khi thấy mặt | Chặn việc che camera để lách giám sát | Bạn (2026-12-21) |
| 2026-12-21 | Bảng `AllowedVideo` thêm cột đánh dấu "không xem được" | Phụ huynh biết video lỗi để xóa (Q3-5) | Bạn (2026-12-21) |
| 2026-12-20 | Thêm luồng nhiều khuôn mặt: đo người gần nhất | Thực nghiệm lần 1 phát hiện đo nhầm người khi có 2 người → bỏ sót cảnh báo | Bạn (2026-12-20) |
