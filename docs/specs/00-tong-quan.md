# 00. Tổng quan và các quyết định nền tảng

> Trạng thái: ✅ Đã duyệt (trừ Q6 – tạm hoãn đến khi làm phần cảnh báo) · Ngày duyệt: 2026-12-20
> File này phải được chốt TRƯỚC khi viết đặc tả chi tiết từng Use Case, vì mọi UC đều phụ thuộc vào nó
> (ai dùng app, dùng trên máy nào, dữ liệu gắn với ai). Đổi những điều này về sau = sửa lại cả CSDL, API và app.

## 1. Tác nhân

| Tác nhân | Mô tả | Dùng chế độ |
|---|---|---|
| **Phụ huynh** | Tạo tài khoản, quản lý trẻ, danh sách video, giới hạn, xem báo cáo, nhận cảnh báo | Phụ huynh |
| **Trẻ em** | Chỉ xem video được phép, bị giám sát khoảng cách và thời gian | Trẻ em |
| **Hệ thống** (tác nhân phụ) | Bộ đếm giờ, DistanceMonitor, Firebase Cloud Messaging, YouTube player | — |

## 2. Danh sách Use Case

| Mã | Tên | Tác nhân chính | Ưu tiên làm |
|---|---|---|---|
| UC1 | Quản lý tài khoản và liên kết thiết bị của trẻ | Phụ huynh | 4 |
| UC2 | Quản lý danh sách video được phép | Phụ huynh | 2 |
| UC3 | Xem video có giám sát khoảng cách | Trẻ em | 1 (đã làm phần đo) |
| UC4 | Quản lý giới hạn thời gian và nhắc nghỉ mắt | Phụ huynh / Trẻ em | 3 |
| UC5 | Xem báo cáo thống kê | Phụ huynh | 5 |

### Use Case con (đã thống nhất 2026-12-21)

| Nhóm | Mã | Use Case con | Tác nhân |
|---|---|---|---|
| UC1 | UC1.1 | Đăng ký tài khoản | Phụ huynh |
| | UC1.2 | Đăng nhập / đăng xuất | Phụ huynh |
| | UC1.3 | Đặt / đổi mã PIN phụ huynh | Phụ huynh |
| | UC1.4 | Quản lý hồ sơ trẻ (thêm, sửa, xóa) | Phụ huynh |
| | UC1.5 | Tạo mã ghép đôi cho máy của trẻ | Phụ huynh |
| | UC1.6 | Ghép đôi máy của trẻ bằng mã | Phụ huynh (trên máy trẻ) |
| | UC1.7 | Xem / gỡ thiết bị đã liên kết | Phụ huynh |
| UC2 | UC2.1 | Thêm video: (1) dán link YouTube; (2) chia sẻ thẳng từ app YouTube sang SafeEyes Kids | Phụ huynh |
| | UC2.2 | Xem danh sách video của từng trẻ | Phụ huynh |
| | UC2.3 | Xóa video | Phụ huynh |
| UC3 | UC3.1 | Chọn video trong danh sách được phép | Trẻ em |
| | UC3.2 | Xem video (phát, dừng) | Trẻ em |
| | UC3.3 | Giám sát khoảng cách (≪include≫ của UC3.2) | Hệ thống |
| | UC3.4 | Hiệu chuẩn khoảng cách (tùy chọn) | Phụ huynh (trên máy trẻ) |
| | UC3.5 | Thoát chế độ Trẻ em bằng PIN (ghim màn hình) | Phụ huynh |
| | UC3.6 | Ghi nhận phiên xem và cảnh báo, gửi lên server | Hệ thống |
| UC4 | UC4.1 | Cài đặt giám sát (giới hạn ngày thường/cuối tuần, chu kỳ nghỉ mắt, ngưỡng khoảng cách) | Phụ huynh |
| | UC4.2 | Nhắc nghỉ mắt 20-20-20 | Hệ thống |
| | UC4.3 | Nhắc sắp hết giờ và khóa khi hết giờ | Hệ thống |
| | UC4.4 | Cho thêm thời gian xem (nhập PIN trên máy trẻ) | Phụ huynh |
| | UC4.5 | Gửi thông báo hết giờ cho phụ huynh (FCM) | Hệ thống |
| UC5 | UC5.1 | Xem báo cáo theo ngày | Phụ huynh |
| | UC5.2 | Xem báo cáo theo tuần (biểu đồ) | Phụ huynh |
| | UC5.3 | Xem chi tiết các lần cảnh báo | Phụ huynh |

Không làm: quên mật khẩu (hướng phát triển), quản trị viên hệ thống, xóa tài khoản, sửa thông tin video.

**Hướng phát triển cho UC2.1 (chưa làm):**
- Tìm kiếm video ngay trong app — cần YouTube Data API key (đặt ở server); hạn mức miễn phí ~100 lần tìm/ngày.
- Thêm cả danh sách phát (playlist) bằng link — cần YouTube Data API key.
- Thêm cả kênh — KHÔNG làm: kênh đăng video mới thì trẻ xem được ngay khi phụ huynh chưa duyệt, trái mục đích "duyệt từng video".

**Ghi chú kỹ thuật UC2.1 (đã thử 2026-12-21):** kiểm tra link và lấy tiêu đề/ảnh qua oEmbed của YouTube (không cần key);
nhận được link dạng `youtube.com/watch?v=`, `youtu.be/`, `youtube.com/shorts/`; link sai → YouTube trả lỗi → báo "Link không hợp lệ".
oEmbed không đảm bảo video phát được trong app (giới hạn độ tuổi, chặn theo quốc gia) → UC3 phải xử lý lỗi trình phát.

## 3. Các quyết định cần chốt (câu hỏi còn mở)

> Mỗi câu có phương án đề xuất (⭐). Bạn trả lời bằng cách chọn phương án hoặc ghi ý khác.

- [x] **Q1. Mô hình thiết bị.**
  a) ⭐ Phụ huynh dùng điện thoại riêng (chế độ Phụ huynh); máy của trẻ chạy chế độ Trẻ em. Trên máy trẻ, phụ huynh nhập PIN để vào cài đặt nhanh.
  b) Chỉ dùng chung một máy, chuyển chế độ bằng PIN (không cần "từ xa", nhưng trái với mục 2 CLAUDE.md).

- [x] **Q2. Quan hệ dữ liệu.** Một phụ huynh có nhiều trẻ? Một trẻ có nhiều thiết bị?
  ⭐ 1 phụ huynh – nhiều trẻ; 1 trẻ – nhiều thiết bị (điện thoại + máy tính bảng); 1 thiết bị chỉ gắn 1 trẻ.

- [x] **Q3. Máy của trẻ đăng nhập thế nào?**
  ⭐ Phụ huynh tạo mã ghép đôi 6 số (hết hạn sau 10 phút) → nhập trên máy trẻ → server cấp token riêng cho thiết bị (không cần mật khẩu phụ huynh trên máy trẻ).

- [x] **Q4. Ghim ứng dụng.**
  a) ⭐ Screen pinning thường của Android (`startLockTask` không cần quyền đặc biệt): hệ thống hỏi xác nhận 1 lần; muốn thoát phải nhập PIN phụ huynh trong app. Trẻ lớn có thể tự gỡ ghim bằng thao tác hệ thống → ghi rõ là giới hạn.
  b) Device Owner (khóa chặt, không tự thoát được) nhưng phải cài bằng adb trên máy đã xóa tài khoản → khó cho người dùng thật, chỉ hợp để demo.

- [x] **Q5. Danh sách video.**
  a) ⭐ Chỉ video lẻ (dán link YouTube; lấy tiêu đề, ảnh qua oEmbed, không cần API key). Kênh để làm sau nếu dư thời gian.
  b) Cả video lẻ và cả kênh (cần YouTube Data API key đặt ở server).

- [ ] **Q6. Phương pháp đo dùng để cảnh báo thật.** _(Tạm hoãn: chạy cả A và B; chốt cách chọn con số cảnh báo khi làm đến phần này, dựa trên 60 lượt đo.)_
  ⭐ Mặc định "A theo tuổi" (thực nghiệm lần 1: MAE 1,17 cm, quyết định đúng 100%); chốt lại sau khi đo đủ 60 lượt. Hiệu chuẩn tay là tùy chọn trong cài đặt phụ huynh.

- [x] **Q7. Ngưỡng và thời gian cảnh báo.**
  ⭐ Ngưỡng mặc định 30 cm (phụ huynh chỉnh 25–45 cm); gần liên tục ≥ 3 giây → dừng video + giọng nói; lùi ra ≥ ngưỡng ~1 giây → phát tiếp.

- [x] **Q8. Giới hạn thời gian.**
  ⭐ Giới hạn theo ngày (phút); còn 5 phút thì nhắc; hết giờ thì dừng video, khóa xem đến hôm sau (phụ huynh nhập PIN để cho thêm). Nghỉ 20-20-20: mặc định 20 phút, phụ huynh chỉnh được.

- [x] **Q9. Cảnh báo gửi về máy phụ huynh (FCM).**
  ⭐ Không gửi mỗi lần "quá gần" (dễ bị spam). Chỉ gửi khi: hết giờ xem; quá gần ≥ 5 lần trong 1 phiên. Chi tiết từng lần vẫn lưu để xem trong báo cáo.

- [x] **Q10. Mất mạng.**
  ⭐ Video cần mạng nên không xem được; nhưng danh sách video + cài đặt lưu sẵn trên máy, phiên xem và cảnh báo xếp hàng gửi lại khi có mạng.

- [x] **Q11. Độ tuổi người dùng.**
  ⭐ Trẻ 4–12 tuổi (giao diện chữ to, ít chữ, nhiều hình).

- [x] **Q12. Triển khai server.**
  Bạn có sẵn VPS/hosting/tên miền chưa? ⭐ Nếu chưa: VPS rẻ (Ubuntu) + Nginx + HTTPS (Let's Encrypt), hoặc nền tảng miễn phí có hỗ trợ .NET + MySQL.

## 4. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q1 | Mô hình thiết bị | Phụ huynh dùng điện thoại riêng; máy trẻ chạy chế độ Trẻ em | 2026-12-20 |
| Q5 | Danh sách video | Tạm thời chỉ thêm tay video lẻ (dán link) | 2026-12-20 |
| Q7 | Ngưỡng và thời gian cảnh báo | Đồng ý: 30 cm (chỉnh 25–45), gần ≥ 3 giây thì dừng + giọng nói, lùi ra ~1 giây thì phát tiếp | 2026-12-20 |
| Q11 | Độ tuổi | 4–12 tuổi | 2026-12-20 |
| Q12 | Triển khai server | Tạm chạy local; triển khai ra ngoài localhost tính sau (bắt buộc trước tuần 9 theo CLO) | 2026-12-20 |
| Q2 | Quan hệ dữ liệu | Tình huống A: 1 phụ huynh – nhiều trẻ; 1 trẻ có thể dùng nhiều máy, giới hạn thời gian tính CHUNG cho các máy; 1 máy chỉ gắn 1 trẻ (không hỗ trợ anh em dùng chung máy) | 2026-12-20 |
| Q8 | Giới hạn thời gian | 8a: phụ huynh chọn được giới hạn riêng cho ngày thường và cuối tuần. 8b: thời gian nghỉ mắt và lúc video bị dừng vì ngồi gần KHÔNG tính vào giờ xem. 8c: tắt app > 5 phút thì bộ đếm nghỉ mắt 20 phút bắt đầu lại | 2026-12-20 |
| Q9 | Thông báo cho phụ huynh | Chỉ gửi thông báo khi trẻ hết giờ xem; các sự kiện khác (ngồi gần, nghỉ mắt) xem trong báo cáo | 2026-12-20 |
| Q10 | Mất mạng | Không xử lý gì đặc biệt cho người dùng: trình phát YouTube tự hiện trạng thái tải như bình thường | 2026-12-20 |
| Q3 | Máy của trẻ đăng nhập | Bé có máy riêng (Android). Ghép đôi 1 lần bằng mã 6 số do phụ huynh tạo (hết hạn 10 phút, dùng 1 lần); server cấp token riêng cho máy, máy trẻ không biết mật khẩu phụ huynh. Không làm chế độ "Cho con xem" trên máy bố mẹ. iPad/iOS ngoài phạm vi | 2026-12-20 |
| Q4 | Ghim ứng dụng | Dùng ghim màn hình (screen pinning) của Android: Home/Back bị vô hiệu; thoát bằng nút "Thoát" + PIN phụ huynh; app hướng dẫn phụ huynh bật "Yêu cầu mã PIN trước khi bỏ ghim" để thao tác gỡ ghim của hệ thống cũng đòi mã khóa máy | 2026-12-20 |
| Q13 | Danh sách Use Case con | Đồng ý 24 UC con như bảng ở mục 2; không làm quên mật khẩu, admin, xóa tài khoản, sửa video; cho thêm giờ chỉ bằng PIN trên máy trẻ | 2026-12-21 |
| Q14 | Cách thêm video (UC2.1) | Làm cách 1 (dán link) và cách 2 (chia sẻ từ app YouTube); tìm kiếm và playlist để hướng phát triển; không làm thêm cả kênh | 2026-12-21 |

## 5. Thay đổi
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-21 | Server đổi từ .NET 8 + Pomelo sang **.NET 10 LTS + MySql.EntityFrameworkCore** (sửa CLAUDE.md mục 4 và `01-thiet-ke-csdl.md`) | .NET 8 hết hỗ trợ từ 11/2026; Pomelo chưa có bản cho EF Core 10; MySql.EntityFrameworkCore là driver chính thức, hỗ trợ EF Core 10 | Bùi Nam |
| 2026-12-21 | Kiến trúc server: **Controller → Service → DbContext**, bỏ lớp Repository riêng; service dùng interface + DI (sửa CLAUDE.md mục 5) | DbContext của EF Core đã đóng vai trò Repository + Unit of Work; giảm code lặp, vừa sức 1 người/10 tuần, vẫn unit test được | Bùi Nam |
