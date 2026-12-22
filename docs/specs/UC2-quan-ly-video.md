# UC2. Quản lý danh sách video được phép

> Trạng thái: ✅ Đã duyệt
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Phụ thuộc: UC1 (phụ huynh đã đăng nhập, đã có hồ sơ trẻ). Được dùng bởi: UC3 (trẻ chỉ xem video trong danh sách).

## 1. Đặc tả Use Case (dùng cho báo cáo khóa luận)

### Tổng quan UC2

| Mục | Nội dung |
|---|---|
| **Tên Use Case** | Quản lý danh sách video được phép |
| **Mã** | UC2 (gồm UC2.1 – UC2.3) |
| **Tác nhân chính** | Phụ huynh |
| **Tác nhân phụ** | YouTube (dịch vụ oEmbed: kiểm tra link, lấy tiêu đề và ảnh), Server |
| **Mô tả** | Phụ huynh xây dựng danh sách video YouTube mà từng trẻ được phép xem. Trẻ chỉ xem được video trong danh sách của mình (UC3). |
| **Tiền điều kiện** | Phụ huynh đã đăng nhập trên điện thoại phụ huynh; đã tạo ít nhất một hồ sơ trẻ. |
| **Hậu điều kiện** | Danh sách video của trẻ trên server được cập nhật; máy trẻ nhận danh sách mới ở lần tải kế tiếp. |
| **Điểm kích hoạt** | Phụ huynh mở mục "Video của con", hoặc bấm Chia sẻ trong app YouTube. |

| Mã | Use Case con | Tác nhân |
|---|---|---|
| UC2.1 | Thêm video (dán link / chia sẻ từ app YouTube) | Phụ huynh |
| UC2.2 | Xem danh sách video của từng trẻ | Phụ huynh |
| UC2.3 | Xóa video | Phụ huynh |

### UC2.1. Thêm video

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Phụ huynh đã đăng nhập; có ít nhất một hồ sơ trẻ. |
| **Hậu điều kiện** | Video được lưu vào danh sách của trẻ đã chọn, kèm tiêu đề và ảnh thu nhỏ. |

**Luồng chính – cách 1: dán link**
1. Phụ huynh mở hồ sơ trẻ → "Video của con" → bấm "Thêm video".
2. Phụ huynh dán link YouTube (app tự điền nếu bộ nhớ tạm đang có link YouTube).
3. Hệ thống tách mã video từ link, kiểm tra qua oEmbed và hiện **xem trước**: ảnh, tiêu đề, tên kênh.
4. Phụ huynh chọn một hoặc nhiều trẻ (mặc định trẻ đang mở) → bấm "Thêm".
5. Hệ thống lưu video vào danh sách của trẻ và báo "Đã thêm".

**Luồng chính – cách 2: chia sẻ từ app YouTube**
1. Phụ huynh đang xem video trên app YouTube → bấm **Chia sẻ** → chọn **SafeEyes Kids**.
2. App SafeEyes Kids mở màn hình thêm video với link đã được điền sẵn, hiện xem trước (như bước 3 ở trên).
3. Phụ huynh chọn một hoặc nhiều trẻ (mặc định trẻ đang mở) → bấm "Thêm" → tiếp tục như bước 5 ở trên.

**Luồng thay thế**
- **A1.1** (cách 2, bước 2): phụ huynh chưa đăng nhập → mở màn đăng nhập; đăng nhập xong quay lại màn thêm video với link cũ.
- **A1.2** (bước 3): link có thêm tham số (`&t=30s`, `&list=…`, `?si=…`) → chỉ lấy mã video, bỏ qua phần còn lại.

**Ngoại lệ**
- **E1.1** (bước 3): không phải link YouTube hoặc không tách được mã video → "Link không hợp lệ, hãy dán link video YouTube".
- **E1.2** (bước 3): YouTube báo video không tồn tại / riêng tư / không cho nhúng → "Video này không xem được trong ứng dụng".
- **E1.3** (bước 5): video đã có trong danh sách của trẻ → "Video đã có trong danh sách", không thêm trùng. Nếu video từng bị xóa → khôi phục lại.
- **E1.4** (bước 3): mất mạng hoặc server lỗi → "Không kết nối được, thử lại sau".

### UC2.2. Xem danh sách video của từng trẻ

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Phụ huynh đã đăng nhập. |
| **Hậu điều kiện** | Không thay đổi dữ liệu. |

**Luồng chính**
1. Phụ huynh chọn một trẻ → "Video của con".
2. Hệ thống hiện danh sách: ảnh thu nhỏ, tiêu đề, tên kênh, ngày thêm; video mới thêm ở trên cùng.
3. Video bị máy trẻ báo "không phát được" (UC3, Q3-5) hiện dấu **"⚠ Không xem được"**; video này bị ẩn khỏi máy trẻ.

**Luồng thay thế**
- **A2.1** (bước 2): danh sách trống → hiện hướng dẫn ngắn hai cách thêm video.

### UC2.3. Xóa video

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Video đang có trong danh sách của trẻ. |
| **Hậu điều kiện** | Video không còn trong danh sách của trẻ; lịch sử xem và báo cáo cũ vẫn giữ nguyên. |

**Luồng chính**
1. Phụ huynh bấm nút xóa ở một video.
2. Hệ thống hỏi xác nhận "Xóa video này khỏi danh sách của <tên trẻ>?".
3. Phụ huynh xác nhận → hệ thống **xóa mềm** (ghi `RemovedAt`), video biến mất khỏi danh sách.
4. Máy trẻ không còn thấy video từ lần tải danh sách kế tiếp (khi mở app, khi quay về danh sách).

**Luồng thay thế**
- **A3.1** (bước 2): phụ huynh bấm Hủy → không xóa.
- **A3.2** (bước 4): trẻ đang xem đúng video đó → xem nốt lần đó, sau đó video biến mất khỏi danh sách.

### Quy tắc nghiệp vụ
- **BR2.1**: Danh sách video thuộc **từng trẻ** (không dùng chung giữa các con), đúng bảng `AllowedVideo(ChildId, …)`.
- **BR2.2**: Mỗi video chỉ xuất hiện **một lần** trong danh sách của một trẻ.
- **BR2.3**: Chỉ nhận **video lẻ** (link `watch?v=`, `youtu.be/`, `shorts/`). Không nhận kênh, không nhận playlist (hướng phát triển – xem tổng quan).
- **BR2.4**: Phụ huynh chỉ xem/sửa được danh sách của **con mình** (server kiểm tra trẻ thuộc tài khoản đang đăng nhập).
- **BR2.5**: Xóa video **không làm mất** lịch sử xem và báo cáo đã có (xóa mềm).

## 2. Yêu cầu phi chức năng liên quan
- Kiểm tra link và hiện xem trước trong ≤ 3 giây khi mạng bình thường.
- Không dùng YouTube Data API key ở bước này (oEmbed không cần key).
- Giao diện tiếng Việt; ảnh thu nhỏ đủ to để phụ huynh nhận ra video.

## 3. Thiết kế kỹ thuật

### Màn hình (mockup – làm trên Figma)
- Danh sách video của một trẻ (có dấu ⚠ cho video lỗi, nút xóa, nút "Thêm video").
- Màn thêm video: ô dán link, khung xem trước, chọn trẻ, nút "Thêm".
- Hộp thoại xác nhận xóa.

### API liên quan (bản nháp – chốt ở bước thiết kế API chung)
| Phương thức | Đường dẫn | Mô tả | Quyền |
|---|---|---|---|
| GET | `/api/videos/lookup?url=` | Tách mã video, gọi oEmbed, trả tiêu đề/ảnh/kênh để xem trước | Token phụ huynh |
| GET | `/api/children/{id}/videos` | Danh sách video của một trẻ | Token phụ huynh |
| POST | `/api/videos` | Thêm video cho một hoặc nhiều trẻ (gửi link + danh sách ChildId) | Token phụ huynh |
| DELETE | `/api/children/{id}/videos/{videoId}` | Xóa video khỏi danh sách | Token phụ huynh |
| POST | `/api/devices/me/videos/{videoId}/unplayable` | Máy trẻ báo video không phát được (từ UC3, Q3-5) | Token thiết bị |

### Bảng CSDL liên quan
- `AllowedVideo` (Id, ChildId, YoutubeVideoId, Title, ChannelTitle, ThumbnailUrl, AddedAt, **UnplayableAt** _(đã duyệt ở UC3)_, **RemovedAt** (xóa mềm)).
- Ràng buộc duy nhất (ChildId, YoutubeVideoId) cho BR2.2.

### Đã có từ thử nghiệm kỹ thuật
- Đã thử oEmbed 2026-12-21: các dạng `watch?v=`, `youtu.be/`, `shorts/` → 200; mã sai → 400 (ghi trong tổng quan).

## 4. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

## 5. Tiêu chí chấp nhận
> (UT) unit test, (TB) thử trên thiết bị, (API) gọi API.

- [x] AC1. Tách đúng mã video từ các dạng link `watch?v=`, `youtu.be/`, `shorts/`, link có thêm `&t=`, `&list=`, `?si=` — (UT) · 2026-12-22: 27 test `YoutubeUrlParserTests` đạt
- [x] AC2. Link không phải YouTube / mã sai → báo "Link không hợp lệ", không lưu gì — (UT) + (API) · 2026-12-22: 400 + câu tiếng Việt, danh sách vẫn trống (test + gọi thật)
- [ ] AC3. Dán link hợp lệ → hiện xem trước đúng tiêu đề và ảnh trong ≤ 3 giây — (TB) · 2026-12-22: **đạt một phần** – API xem trước với YouTube thật trả đúng tiêu đề/ảnh trong 0,26 giây; còn thử trên app
- [ ] AC4. Chia sẻ từ app YouTube → SafeEyes Kids mở màn thêm video với đúng video đó — (TB)
- [x] AC5. Thêm trùng video cho cùng một trẻ → báo "đã có", danh sách không bị trùng — (API) · 2026-12-22: `AlreadyExists`, danh sách 1 dòng (test + MySQL)
- [ ] AC6. Danh sách của trẻ A không hiện video của trẻ B — (API) + (TB) · 2026-12-22: **đạt một phần** – phần API đạt (test); còn thử trên app
- [x] AC7. Phụ huynh khác gọi API danh sách video của con mình → bị từ chối (403/404) — (API) · 2026-12-22: xem/thêm/xóa đều 404 (test)
- [ ] AC8. Xóa video → máy trẻ không còn thấy video ở lần tải danh sách kế tiếp — (TB) · 2026-12-22: **đạt một phần** – API máy trẻ không còn trả video đã xóa (test); còn thử trên app
- [ ] AC9. Xóa video → báo cáo cũ vẫn hiện đúng tiêu đề video — (API) · 2026-12-22: **đạt một phần** – xóa mềm giữ nguyên dòng và tiêu đề trong MySQL; kiểm tra lại khi có API báo cáo (UC5)
- [ ] AC10. Video bị máy trẻ báo lỗi → phụ huynh thấy dấu "⚠ Không xem được" — (API) + (TB) · 2026-12-22: **đạt một phần** – API: máy báo → danh sách phụ huynh có `isUnplayable: true` (test); còn thử trên app
- [x] AC11. Unit test cho service thêm/xóa video ở server — (UT) · 2026-12-22: 17 test `VideoServiceTests` đạt

## 6. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q2-1 | Ai gọi oEmbed | Server: app gửi link, server tách mã, gọi oEmbed, lưu tiêu đề/ảnh/kênh | 2026-12-21 |
| Q2-2 | Thêm cho nhiều con cùng lúc | Cho chọn nhiều trẻ (ô đánh dấu), mặc định chọn trẻ đang mở | 2026-12-21 |
| Q2-3 | Giới hạn số video | Không giới hạn | 2026-12-21 |
| Q2-4 | Tự điền link từ bộ nhớ tạm | Có, chỉ khi là link YouTube; vẫn phải bấm "Thêm" | 2026-12-21 |
| Q2-5 | Xóa video và lịch sử xem | Xóa mềm: cột `RemovedAt`, video ẩn khỏi danh sách, báo cáo cũ giữ tiêu đề | 2026-12-21 |
| Q2-6 | Thêm lại video đã xóa | Cho thêm lại; khôi phục dòng cũ (xóa `RemovedAt`) | 2026-12-21 |
| Q2-7 | Video "⚠ Không xem được" trên máy trẻ | Ẩn khỏi máy trẻ; phụ huynh vẫn thấy để xóa | 2026-12-21 |
| (tổng quan Q5, Q14) | Cách thêm video | Chỉ video lẻ; làm cách 1 (dán link) và cách 2 (chia sẻ từ app YouTube) | 2026-12-21 |

## 7. Thay đổi so với đặc tả ban đầu
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-21 | `AllowedVideo` thêm cột đánh dấu "không xem được" | Phụ huynh biết video lỗi để xóa (UC3 Q3-5) | Bạn (2026-12-21) |
| 2026-12-21 | `AllowedVideo` thêm `RemovedAt` (xóa mềm) | Báo cáo cũ vẫn hiện tiêu đề video đã xóa | Bạn (2026-12-21) |
| 2026-12-21 | `AllowedVideo` thêm `ChannelTitle` | Hiện tên kênh để phụ huynh nhận ra video (oEmbed có sẵn) | Bạn (2026-12-21) |
| 2026-12-22 | Mã lỗi: link sai → 400; video riêng tư/không tồn tại/không cho nhúng → 422; không gọi được YouTube → 503 (kèm câu tiếng Việt của E1.1, E1.2, E1.4) | Đặc tả chưa quy định mã HTTP | Bạn (2026-12-22) |
| 2026-12-22 | `POST /api/videos` trả 200 kèm kết quả **từng bé**: `Added` / `Restored` / `AlreadyExists`. Có một bé không phải con mình → từ chối cả yêu cầu (404) | Thêm cho nhiều bé cùng lúc (Q2-2) cần báo riêng từng bé | Bạn (2026-12-22) |
| 2026-12-22 | Thêm lại video đã xóa (Q2-6): ngoài xóa `RemovedAt` còn xóa dấu ⚠, cập nhật tiêu đề/ảnh mới, đưa lên đầu danh sách | Phụ huynh chủ động thêm lại = muốn thử lại video | Bạn (2026-12-22) |
| 2026-12-22 | API báo lỗi video dùng `Id` của dòng `AllowedVideo` (không phải mã YouTube); máy chỉ báo được video của chính trẻ gắn với máy; báo nhiều lần giữ thời điểm đầu | Đặc tả chưa quy định | Bạn (2026-12-22) |
| 2026-12-22 | Nhận thêm link `m.youtube.com` và link dán thiếu `https://` | Link chia sẻ từ trình duyệt điện thoại có dạng này | Bạn (2026-12-22) |
