# Dự án: Ứng dụng Android xem video an toàn hỗ trợ bảo vệ thị lực trẻ em

> Tài liệu này mô tả dự án cho AI agent hỗ trợ lập trình. Đặt file ở thư mục gốc của repo (Claude Code đọc `CLAUDE.md`; với agent khác có thể đổi tên thành `AGENTS.md`).

## 1. Bối cảnh

- Đây là **khóa luận tốt nghiệp** ngành Kỹ thuật phần mềm (ICTU), hướng đề tài **H01 – Phát triển ứng dụng**.
- Người làm: 1 sinh viên, thời gian **10 tuần**. Ưu tiên giải pháp **đơn giản, chạy ổn định, dễ trình bày** hơn là giải pháp phức tạp.
- Hội đồng chấm theo bộ CLO/PI của H01: phân tích yêu cầu (BPMN, Use Case), thiết kế (CSDL, kiến trúc SOA bằng UML, mockup Figma), thi công (CSDL MySQL, server Web API + client mobile, ≥ 5 UC, yêu cầu phi chức năng), triển khai (server ra ngoài localhost, file APK, dữ liệu thử nghiệm).

## 2. Sản phẩm làm gì

Một ứng dụng Android tạo **không gian xem video an toàn cho trẻ em**:

- Trẻ chỉ xem được **video YouTube nằm trong danh sách phụ huynh cho phép**.
- Trong lúc xem, **camera trước + AI có sẵn** ước lượng khoảng cách từ mắt đến màn hình. Khi trẻ ngồi **quá gần** (mặc định < 30 cm) trong vài giây, video **tự dừng** và app **nhắc bằng giọng nói tiếng Việt**. Trẻ lùi ra đủ xa thì video phát tiếp.
- **Giới hạn thời gian xem** và **nhắc nghỉ mắt theo quy tắc 20-20-20** (mỗi 20 phút, dừng video, nhìn xa ~6 m trong 20 giây).
- **Ghim ứng dụng** (Android screen pinning / lock task): trẻ không tự thoát app khi chưa có mã PIN phụ huynh.
- **Phụ huynh** quản lý danh sách video, cài giới hạn từ xa, nhận cảnh báo, xem báo cáo theo ngày/tuần.

## 3. Phạm vi

**Làm (bắt buộc):**
1. App Android, một app với hai chế độ: **Trẻ em** và **Phụ huynh**.
2. Server **ASP.NET Core Web API** + **MySQL**.
3. Module AI ước lượng khoảng cách, cài **2 phương pháp** để so sánh (mục 6).
4. 5 Use Case chính:
   - UC1. Quản lý tài khoản và liên kết thiết bị của trẻ
   - UC2. Quản lý danh sách video được phép
   - UC3. Xem video có giám sát khoảng cách
   - UC4. Quản lý giới hạn thời gian và nhắc nghỉ mắt
   - UC5. Xem báo cáo thống kê

**Tùy chọn (chỉ làm khi phần bắt buộc đã xong):** chế độ chạy nền giám sát ngoài app (foreground service + overlay); phát hiện tư thế đầu, chớp mắt, ánh sáng.

**Không làm:** iOS; TV/máy tính; chẩn đoán y khoa; lưu hoặc gửi hình ảnh camera lên server; huấn luyện mô hình AI riêng.

## 4. Công nghệ

| Phần | Công nghệ |
|---|---|
| Mobile | Kotlin, Jetpack Compose, CameraX, minSdk 29 (Android 10), targetSdk mới nhất |
| AI trên thiết bị | Google ML Kit Face Detection; MediaPipe Tasks – Face Landmarker (có điểm mống mắt) |
| Phát video | Thư viện `android-youtube-player` (dựa trên YouTube IFrame Player API) |
| Giọng nói | Android TextToSpeech, tiếng Việt |
| Server | ASP.NET Core Web API (.NET 10 LTS), Entity Framework Core 10, JWT |
| CSDL | MySQL 8 (MySql.EntityFrameworkCore – driver chính thức của MySQL) |
| Thông báo | Firebase Cloud Messaging |
| Triển khai | IIS hoặc Apache/Nginx reverse proxy, HTTPS; app đóng gói APK |

## 5. Kiến trúc

```
[App Android]
  ├─ Chế độ Trẻ em: YouTube Player ── DistanceMonitor (CameraX + AI) ── TTS/nhắc nhở
  ├─ Chế độ Phụ huynh: quản lý video, giới hạn, báo cáo
  └─ Lớp dữ liệu: Repository → Retrofit → Web API   (chỉ gửi SỐ LIỆU, không gửi ảnh)
[ASP.NET Core Web API]  →  [MySQL]
        └─ Firebase Cloud Messaging → máy phụ huynh
```

- Mobile theo **MVVM** (ViewModel + StateFlow), DI bằng Hilt.
- **`DistanceMonitor` là module độc lập**: đầu vào là khung hình camera, đầu ra là `Flow<DistanceReading>` (khoảng cách cm, phương pháp, độ tin cậy, thời điểm). Không phụ thuộc vào giao diện, để sau này dùng lại cho chế độ chạy nền.
- Server theo **kiến trúc phân lớp gọn**: `Controller → Service → DbContext (EF Core) → MySQL` (đã chốt 2026-12-21).
  - **Controller**: nhận request HTTP, kiểm tra dữ liệu vào, trả JSON qua **DTO** (không trả entity, để không lộ `PasswordHash`).
  - **Service**: toàn bộ logic nghiệp vụ (các BR trong đặc tả). Mỗi service có **interface** (`IAuthService`…) và được tiêm qua **Dependency Injection** → unit test độc lập được.
  - **Data**: `DbContext` + entity + migration (code-first). **Không viết lớp Repository riêng**: `DbContext` của EF Core vốn đã là Repository + Unit of Work, bọc thêm chỉ lặp code (YAGNI).
  - **SOA**: 6 nhóm dịch vụ RESTful – Auth, Children, Devices, Videos, Sessions, Reports; Firebase là dịch vụ bên ngoài.
  - Không dùng: Clean Architecture nhiều project, microservices, Docker, Redis, hàng đợi tin nhắn (quá nặng cho 1 người/10 tuần).
  - Cấu trúc thư mục: `/server/SafeEyes.Api/{Controllers,Services,Data,Dtos}`, `Program.cs`, `appsettings*.json`; test ở `/server/SafeEyes.Api.Tests`.

## 6. Ước lượng khoảng cách (phần "điểm mới" của đề tài)

Dùng mô hình camera lỗ kim: `D = f_px × W_thật / w_px`.

- **Phương pháp A – theo khuôn mặt (ML Kit):** dùng khoảng cách giữa hai mắt (hoặc bề rộng khung mặt) trên ảnh. Vì kích thước mặt mỗi người khác nhau, cần **hiệu chuẩn 1 lần**: trẻ ngồi đúng 30 cm, lưu `k = 30 × w_px`, sau đó `D = k / w_px`.
- **Phương pháp B – theo mống mắt (MediaPipe Face Landmarker):** đường kính mống mắt người gần như cố định (~11,7 mm), dùng các điểm mống mắt (landmark 468–477) để đo `w_px`; `f_px` lấy từ thông số camera (CameraCharacteristics) hoặc hiệu chuẩn.
- Làm mượt kết quả (trung bình trượt ~1 giây); chỉ cảnh báo khi ngồi gần **liên tục ≥ 3 giây** để tránh báo nhầm.
- Ghi log mỗi lần đo (khoảng cách của từng phương pháp, thời điểm) ra file CSV trên máy để phục vụ thực nghiệm so sánh: 60 lượt đo ở 20–60 cm, so với thước thật, tính sai số trung bình (MAE).

**Tiết kiệm pin:** độ phân giải phân tích thấp (~320×240), chỉ phân tích 2–5 khung hình/giây, dừng camera khi video tạm dừng hoặc app ra nền.

## 7. Dữ liệu

Thiết kế CSDL đã duyệt (9 bảng, ERD, từ điển dữ liệu): **`docs/specs/01-thiet-ke-csdl.md`** – đây là nguồn chính, đổi CSDL phải sửa file đó trước.

`ParentAccount`, `ParentDevice`, `ChildProfile`, `PairingCode`, `Device`, `AllowedVideo`, `WatchSession`, `AlertEvent` [TooClose | NoFace | Break | TimeLimit], `TimeExtension`.

## 8. API (bản nháp)

- `POST /api/auth/register`, `POST /api/auth/login`
- `POST /api/children`, `GET /api/children`, `PUT /api/children/{id}/settings`
- `POST /api/devices/pair` (trẻ nhập mã ghép đôi do phụ huynh tạo)
- `GET/POST/DELETE /api/children/{id}/videos`
- `POST /api/sessions`, `POST /api/sessions/{id}/alerts`
- `GET /api/children/{id}/reports?from=&to=`

## 9. Yêu cầu phi chức năng

- **Quyền riêng tư:** hình ảnh camera chỉ xử lý trong bộ nhớ, **không lưu, không gửi đi**. Server chỉ nhận số liệu.
- **YouTube:** chỉ phát qua trình phát chính thức; khi cảnh báo thì **dừng video**, không vẽ lớp che lên trình phát; tuân thủ điều khoản YouTube API.
- Độ trễ từ lúc ngồi quá gần đến lúc dừng video: ≤ 3–4 giây (gồm 3 giây chống báo nhầm).
- Hao pin khi xem video có giám sát: mục tiêu ≤ 3%/giờ (đo và ghi lại số liệu thực tế).
- Giao diện và giọng nói tiếng Việt; chữ to, đơn giản cho trẻ.
- Bảo mật API: JWT, HTTPS, mật khẩu băm (BCrypt), mã PIN phụ huynh lưu dạng băm.

## 10. Cấu trúc repo đề xuất

```
/android-app      # Kotlin, Gradle
/server           # ASP.NET Core Web API (.sln)
/docs             # BPMN, UML, ERD, mockup, kết quả thực nghiệm
/experiments      # CSV đo khoảng cách, script tính sai số
CLAUDE.md
```

## 11. Lộ trình 10 tuần (rút gọn)

1. Cài môi trường; **thử nghiệm sớm**: camera + ML Kit hiện khoảng cách, phát/dừng YouTube trong app; (tùy chọn) thử chạy nền 30 phút.
2–3. Khảo sát, BPMN, yêu cầu, Use Case (sinh viên tự làm tài liệu; agent hỗ trợ khi được hỏi).
4–5. Thiết kế CSDL, kiến trúc, API, mockup; tạo CSDL; khởi tạo hai project.
6. Web API; module AI 2 phương pháp.
7. Chế độ Trẻ em: phát video theo danh sách, dừng + nhắc khi ngồi gần, giới hạn thời gian, 20-20-20, ghim ứng dụng, đồng bộ phiên.
8. Chế độ Phụ huynh: quản lý video, giới hạn từ xa, báo cáo, FCM.
9. Triển khai server, APK, dữ liệu thử nghiệm (20 tài khoản, 100 video, 300 phiên, 500 cảnh báo), thực nghiệm đo khoảng cách và pin, kiểm thử.
10. Báo cáo, slide, video demo.

## 12. Cách làm việc với tôi (dành cho agent)

- Trả lời và viết comment giải thích bằng **tiếng Việt**; tên biến, hàm, class bằng **tiếng Anh**.
- Tôi là sinh viên đang học: khi viết code, **giải thích ngắn gọn vì sao làm vậy**, để tôi trình bày lại được khi bảo vệ.
- Làm theo **từng bước nhỏ**, mỗi bước chạy được rồi mới sang bước sau; đề xuất commit sau mỗi bước.
- **Hỏi tôi trước** khi: đổi công nghệ, thêm thư viện lớn, đổi cấu trúc CSDL đã thống nhất, hoặc làm phần nằm ngoài phạm vi ở mục 3.
- Giữ đúng phạm vi: không tự thêm tính năng "cho đẹp".
- Viết unit test cho phần tính khoảng cách (công thức, hiệu chuẩn, làm mượt) và cho các service của server.
- Không đưa khóa API, mật khẩu, chuỗi kết nối thật vào code; dùng `appsettings.Development.json` / `local.properties` và để chúng trong `.gitignore`.

## 13. Việc đầu tiên

Tạo **app thử nghiệm tối giản** trong `/android-app`:
1. Màn hình xin quyền camera, mở camera trước bằng CameraX.
2. Dùng ML Kit Face Detection, hiển thị khoảng cách ước lượng (cm) theo phương pháp A, có nút "Hiệu chuẩn ở 30 cm".
3. Bên dưới là trình phát YouTube với một video mẫu; khi khoảng cách < 30 cm liên tục 3 giây thì dừng video và đọc câu "Con ngồi xa màn hình ra một chút nhé"; khi ≥ 30 cm thì phát tiếp.
4. Ghi mỗi lần đo ra file CSV.

Tiêu chí đạt: sai số ≤ ~5 cm ở 30 cm sau hiệu chuẩn; video dừng/phát đúng; app chạy liên tục 30 phút không lỗi.

## 14. Quy trình làm theo đặc tả (bắt buộc với agent)

Đặc tả nằm ở `docs/specs/` (mẫu: `_template.md`; quyết định nền tảng: `00-tong-quan.md`; mỗi UC một file `UCx-*.md`).

1. **Chưa có đặc tả "✅ Đã duyệt" thì chưa code** chức năng đó (sửa lỗi nhỏ, thử nghiệm kỹ thuật thì được).
2. Trước khi code: đọc `00-tong-quan.md` và đặc tả của UC. Chỗ nào mơ hồ hoặc có nhiều cách hiểu → **ghi vào "Câu hỏi còn mở" và hỏi tôi**, không tự đoán. Hỏi gọn, có phương án đề xuất.
3. **Chỉ làm đúng đặc tả.** Thấy cần thêm/đổi gì → đề xuất, chờ tôi đồng ý, **sửa đặc tả trước** (ghi vào mục "Thay đổi"), rồi mới code.
4. Mỗi **tiêu chí chấp nhận** phải có cách kiểm tra (unit test / thử trên thiết bị / gọi API). Chỉ tích ✅ khi đã kiểm tra thật; báo lại cho tôi theo từng tiêu chí (đạt / đạt một phần / chưa làm).
5. Đặc tả viết bằng tiếng Việt, mục 1 theo **bảng đặc tả Use Case** để chép sang báo cáo khóa luận.
6. Code và đặc tả phải khớp nhau: đổi code làm lệch đặc tả thì cập nhật đặc tả trong cùng commit.
