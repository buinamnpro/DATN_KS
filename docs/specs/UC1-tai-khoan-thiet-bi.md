# UC1. Quản lý tài khoản và liên kết thiết bị của trẻ

> Trạng thái: ✅ Đã duyệt
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Phụ thuộc: không. Được dùng bởi: UC2, UC3, UC4, UC5 (mọi UC cần tài khoản, hồ sơ trẻ, máy trẻ đã ghép đôi).

## 1. Đặc tả Use Case (dùng cho báo cáo khóa luận)

### Tổng quan UC1

| Mục | Nội dung |
|---|---|
| **Tên Use Case** | Quản lý tài khoản và liên kết thiết bị của trẻ |
| **Mã** | UC1 (gồm UC1.1 – UC1.7) |
| **Tác nhân chính** | Phụ huynh |
| **Tác nhân phụ** | Server |
| **Mô tả** | Phụ huynh tạo tài khoản, đặt mã PIN, tạo hồ sơ cho từng con và liên kết máy Android riêng của con bằng mã ghép đôi. Máy của trẻ không bao giờ biết mật khẩu phụ huynh. |
| **Tiền điều kiện** | Đã cài app trên điện thoại phụ huynh và máy của trẻ; có mạng. |
| **Hậu điều kiện** | Phụ huynh có tài khoản và PIN; mỗi trẻ có hồ sơ; máy của trẻ đã gắn với đúng hồ sơ trẻ. |
| **Điểm kích hoạt** | Mở app lần đầu. |

| Mã | Use Case con | Tác nhân |
|---|---|---|
| UC1.1 | Đăng ký tài khoản | Phụ huynh |
| UC1.2 | Đăng nhập / đăng xuất | Phụ huynh |
| UC1.3 | Đặt / đổi mã PIN phụ huynh | Phụ huynh |
| UC1.4 | Quản lý hồ sơ trẻ (thêm, sửa, xóa) | Phụ huynh |
| UC1.5 | Tạo mã ghép đôi cho máy của trẻ | Phụ huynh |
| UC1.6 | Ghép đôi máy của trẻ bằng mã | Phụ huynh (trên máy trẻ) |
| UC1.7 | Xem / gỡ thiết bị đã liên kết | Phụ huynh |

**Màn hình đầu tiên khi mở app lần đầu:** chọn **"Máy của bố mẹ"** (→ UC1.1/UC1.2) hoặc **"Máy của con"** (→ UC1.6).

### UC1.1. Đăng ký tài khoản

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Chưa có tài khoản; đã chọn "Máy của bố mẹ". |
| **Hậu điều kiện** | Tài khoản được tạo (mật khẩu lưu dạng băm BCrypt); phụ huynh đã đăng nhập. |

**Luồng chính**
1. Phụ huynh bấm "Đăng ký", nhập email, mật khẩu, nhập lại mật khẩu.
2. Hệ thống kiểm tra: email đúng định dạng, chưa được dùng; mật khẩu ≥ 8 ký tự; hai lần nhập khớp.
3. Hệ thống tạo tài khoản và đăng nhập luôn.
4. Hệ thống chuyển sang **đặt PIN** (UC1.3), rồi **tạo hồ sơ trẻ đầu tiên** (UC1.4).

**Ngoại lệ**
- **E1.1** (bước 2): email đã có tài khoản → "Email này đã được đăng ký".
- **E1.2** (bước 2): mật khẩu yếu / không khớp → báo lỗi ngay dưới ô nhập.

### UC1.2. Đăng nhập / đăng xuất

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã có tài khoản. |
| **Hậu điều kiện** | Đăng nhập: app lưu token, điện thoại được ghi vào `ParentDevice` để nhận thông báo. Đăng xuất: xóa token trên máy, điện thoại không nhận thông báo nữa. |

**Luồng chính – đăng nhập**
1. Phụ huynh nhập email, mật khẩu.
2. Hệ thống kiểm tra, cấp token (JWT) và đăng ký FCM token của điện thoại.
3. Hệ thống mở màn hình chính phụ huynh (danh sách các con).

**Luồng chính – đăng xuất**
1. Phụ huynh bấm "Đăng xuất" → xác nhận.
2. Hệ thống xóa dòng `ParentDevice` của điện thoại này, xóa token trên máy, về màn đăng nhập.

**Luồng thay thế**
- **A2.1**: token hết hạn (sau 30 ngày) → app tự về màn đăng nhập.

**Ngoại lệ**
- **E2.1**: sai email hoặc mật khẩu → "Email hoặc mật khẩu chưa đúng" (không nói rõ sai phần nào).
- **E2.2**: sai 5 lần liên tiếp → "Tài khoản tạm khóa, thử lại sau 5 phút".

### UC1.3. Đặt / đổi mã PIN phụ huynh

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (trên điện thoại phụ huynh) |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | PIN mới lưu dạng băm trên server; máy trẻ nhận bản băm mới ở lần tải cài đặt kế tiếp (UC3 A5.2). |

**Luồng chính**
1. Phụ huynh vào "Mã PIN" (hoặc được đưa đến ngay sau đăng ký).
2. Đổi PIN: hệ thống yêu cầu nhập **mật khẩu tài khoản** trước (quên PIN vẫn đổi được).
3. Phụ huynh nhập PIN **4 số**, nhập lại lần 2.
4. Hệ thống lưu và báo "Đã lưu mã PIN".

**Ngoại lệ**
- **E3.1** (bước 3): hai lần nhập không khớp → nhập lại.
- **E3.2** (bước 3): PIN quá dễ đoán (`0000`, `1234`, 4 số giống nhau) → "Mã PIN quá dễ đoán, hãy chọn mã khác".

### UC1.4. Quản lý hồ sơ trẻ

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | Hồ sơ trẻ được thêm / sửa / xóa; hồ sơ mới có cài đặt mặc định (UC4.1). |

**Luồng chính – thêm**
1. Phụ huynh bấm "Thêm con", nhập **tên gọi** và **năm sinh**.
2. Hệ thống kiểm tra tuổi trong khoảng **4–12** (quyết định Q11), lưu hồ sơ với cài đặt mặc định.

**Luồng thay thế**
- **A4.1 – sửa**: đổi tên, năm sinh.
- **A4.2 – xóa**: hệ thống cảnh báo sẽ xóa hết video, lịch sử xem và gỡ mọi máy của trẻ; phụ huynh **gõ lại tên trẻ** để xác nhận → xóa hẳn; các máy của trẻ về màn chọn ban đầu.

**Quy tắc**: năm sinh dùng để ước lượng khoảng cách theo tuổi (phương pháp A theo tuổi, bảng khoảng cách hai mắt theo tuổi).

### UC1.5. Tạo mã ghép đôi cho máy của trẻ

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (trên điện thoại phụ huynh) |
| **Tiền điều kiện** | Đã có hồ sơ trẻ. |
| **Hậu điều kiện** | Có một mã 6 số còn hạn 10 phút, gắn với hồ sơ trẻ. |

**Luồng chính**
1. Phụ huynh mở hồ sơ trẻ → "Thêm máy của con".
2. Hệ thống tạo mã **6 số ngẫu nhiên**, hạn **10 phút**, dùng **1 lần**, và hiện mã kèm đồng hồ đếm ngược.
3. Phụ huynh nhập mã này trên máy của trẻ (UC1.6). Khi ghép đôi xong, màn hình phụ huynh tự báo "Đã liên kết máy <tên máy>".

**Luồng thay thế**
- **A5.1**: mã hết hạn → bấm "Tạo mã mới". Tạo mã mới thì mã cũ của trẻ đó hết hiệu lực.

### UC1.6. Ghép đôi máy của trẻ bằng mã

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh (thao tác trên máy của trẻ) |
| **Tiền điều kiện** | Có mã ghép đôi còn hạn (UC1.5); máy trẻ có mạng. |
| **Hậu điều kiện** | Máy trẻ có token thiết bị riêng, gắn với một trẻ; app vào chế độ Trẻ em. |

**Luồng chính**
1. Trên máy trẻ, mở app → chọn **"Máy của con"**.
2. Nhập mã 6 số.
3. Server kiểm tra mã → tạo bản ghi thiết bị (tên máy, ví dụ "OPPO CPH2363") → cấp **token thiết bị**; đánh dấu mã đã dùng.
4. App lưu token, hiện "Đây là máy của <tên trẻ>".
5. App xin **quyền camera**, hướng dẫn bật **"Yêu cầu mã PIN trước khi bỏ ghim"** (UC3 A5.1), gợi ý **hiệu chuẩn** (UC3.4, có thể bỏ qua).
6. App vào chế độ Trẻ em, ghim màn hình.

**Ngoại lệ**
- **E6.1** (bước 3): mã sai / hết hạn / đã dùng → "Mã không đúng hoặc đã hết hạn, nhờ bố mẹ tạo mã mới".
- **E6.2** (bước 3): sai 5 lần → "Thử lại sau 1 phút".
- **E6.3** (bước 3): máy này đã ghép với một trẻ khác → ghép đôi mới thay thế liên kết cũ (một máy chỉ gắn một trẻ – quyết định Q2).

### UC1.7. Xem / gỡ thiết bị đã liên kết

| Mục | Nội dung |
|---|---|
| **Tác nhân** | Phụ huynh |
| **Tiền điều kiện** | Đã đăng nhập. |
| **Hậu điều kiện** | Gỡ: token thiết bị hết hiệu lực; máy đó quay về màn chọn "Máy của bố mẹ / Máy của con". |

**Luồng chính**
1. Phụ huynh mở hồ sơ trẻ → "Máy của con".
2. Hệ thống hiện danh sách máy: tên máy, ngày ghép đôi, **lần hoạt động gần nhất**.
3. Phụ huynh bấm "Gỡ" ở một máy → xác nhận.
4. Hệ thống xóa thiết bị. Lần sau máy đó gọi server sẽ bị từ chối (401) → app xóa token, bỏ ghim màn hình, về màn chọn ban đầu.

**Luồng thay thế**
- **A7.1** (trên chính máy trẻ): Thoát bằng PIN (UC3.5) → "Cài đặt trên máy này" → "Gỡ liên kết máy này".

### Quy tắc nghiệp vụ
- **BR1.1**: Máy của trẻ **không bao giờ** nhận mật khẩu phụ huynh; chỉ có token thiết bị với quyền của trẻ: xem video, tải cài đặt, gửi phiên xem.
- **BR1.2**: Mật khẩu và PIN lưu dạng băm **BCrypt**; không bao giờ trả về dạng gốc.
- **BR1.3**: Mã ghép đôi 6 số, hạn 10 phút, dùng 1 lần; mỗi trẻ chỉ có một mã còn hiệu lực.
- **BR1.4**: Một phụ huynh có nhiều trẻ; một trẻ có thể có nhiều máy; một máy chỉ gắn một trẻ.
- **BR1.5**: Phụ huynh chỉ thấy và sửa được hồ sơ, máy của **con mình**.

## 2. Yêu cầu phi chức năng liên quan
- API dùng HTTPS khi triển khai; token JWT trong header `Authorization`.
- Không ghi mật khẩu, PIN, token ra log.
- Giao diện tiếng Việt; bàn phím số cho PIN và mã ghép đôi.

## 3. Thiết kế kỹ thuật

### Màn hình (mockup – làm trên Figma)
- Chọn loại máy (bố mẹ / con); đăng ký; đăng nhập; đặt PIN.
- Danh sách các con; thêm/sửa hồ sơ trẻ.
- Mã ghép đôi (mã to + đếm ngược); nhập mã trên máy trẻ; danh sách máy của con.

### API liên quan (bản nháp – chốt ở bước thiết kế API chung)
| Phương thức | Đường dẫn | Mô tả | Quyền |
|---|---|---|---|
| POST | `/api/auth/register` | Đăng ký | Không |
| POST | `/api/auth/login` | Đăng nhập, trả JWT | Không |
| POST | `/api/auth/logout` | Xóa `ParentDevice` của điện thoại này | Token phụ huynh |
| PUT | `/api/auth/pin` | Đặt / đổi PIN (đổi thì kèm mật khẩu) | Token phụ huynh |
| PUT | `/api/auth/fcm-token` | (từ UC4) đăng ký nhận thông báo | Token phụ huynh |
| GET / POST | `/api/children` | Danh sách / thêm hồ sơ trẻ | Token phụ huynh |
| PUT / DELETE | `/api/children/{id}` | Sửa / xóa hồ sơ trẻ | Token phụ huynh |
| POST | `/api/children/{id}/pairing-codes` | Tạo mã ghép đôi | Token phụ huynh |
| POST | `/api/devices/pair` | Máy trẻ gửi mã → nhận token thiết bị | Không |
| GET | `/api/children/{id}/devices` | Danh sách máy của trẻ | Token phụ huynh |
| DELETE | `/api/devices/{id}` | Gỡ máy | Token phụ huynh |
| DELETE | `/api/devices/me` | Gỡ liên kết ngay trên máy trẻ (A7.1, Q1-8) | Token thiết bị |

**Token thiết bị**: JWT có `DeviceId` và vai trò `Device`; mỗi lần gọi, server kiểm tra thiết bị còn tồn tại (để gỡ máy có hiệu lực ngay).

### Bảng CSDL liên quan
- `ParentAccount` (Id, Email, PasswordHash, **PinHash**, CreatedAt) – đổi tên `Pin` → `PinHash` cho rõ là bản băm.
- `ChildProfile` (Id, ParentId, Name, BirthYear, các cột cài đặt ở UC4).
- `Device` (Id, ChildId, **DeviceName**, CreatedAt, LastSeenAt).
- **Bảng mới `PairingCode`** (Id, ChildId, Code, ExpiresAt, UsedAt).
- `ParentDevice` (từ UC4).

## 4. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

## 5. Tiêu chí chấp nhận
> (UT) unit test, (TB) thử trên thiết bị, (API) gọi API.

- [x] AC1. Đăng ký với email đã có → bị từ chối; mật khẩu trong CSDL là chuỗi băm BCrypt — (API) + (xem CSDL) _(2026-12-22: 409 kể cả khác chữ hoa/thường; MySQL lưu `$2a$11$…` 60 ký tự)_
- [x] AC2. Đăng nhập đúng → nhận token; sai → thông báo chung; sai 5 lần → bị khóa 5 phút — (API) + (UT) _(2026-12-22: 401 "Email hoặc mật khẩu chưa đúng"; lần 5 → 423; mật khẩu đúng lúc đang khóa vẫn bị từ chối; UT tua đồng hồ 5 phút)_
- [x] AC3. Gọi API cần đăng nhập mà không có token / token sai → 401 — (API) _(2026-12-22: thử 4 kiểu – không token, chuỗi linh tinh, ký bằng khóa khác, token hết hạn – đều 401)_
- [x] AC4. Đặt PIN → CSDL chỉ có bản băm; PIN dễ đoán bị từ chối — (API) + (UT) _(2026-12-22: MySQL lưu `$2a$11$…`; 1234/0000/4321 bị 400; đổi PIN thiếu/sai mật khẩu bị từ chối)_
- [ ] AC5. Đổi PIN trên máy phụ huynh → máy trẻ dùng PIN mới ở lần tải cài đặt kế tiếp — (TB)
- [x] AC6. Tạo hồ sơ trẻ ngoài độ tuổi 4–12 → bị từ chối — (API) _(2026-12-22: bé 2 tuổi → 400 "Ứng dụng dành cho trẻ từ 4 đến 12 tuổi"; UT biên 4/12 tuổi và đêm giao thừa giờ VN)_
- [x] AC7. Mã ghép đôi: đúng → ghép được; hết 10 phút / đã dùng / sai → bị từ chối — (API) + (UT) _(2026-12-22: mã đã dùng → 400; UT tua đồng hồ 10 phút, mã cũ hết hiệu lực khi tạo mã mới; sai 5 lần → 429 "Thử lại sau 1 phút")_
- [ ] AC8. Ghép đôi xong, máy trẻ vào chế độ Trẻ em của đúng trẻ, không cần mật khẩu phụ huynh — (TB)
- [ ] AC9. Gỡ máy trên điện thoại phụ huynh → máy trẻ bị từ chối ở lần gọi kế tiếp và về màn chọn ban đầu — (TB) + (API) _(2026-12-22: **phần API đạt** – gỡ máy hoặc xóa hồ sơ trẻ → máy gọi tiếp bị 401 (MySQL thật); phần "về màn chọn ban đầu" thử trên máy khi làm app)_
- [x] AC10. Phụ huynh A không xem/sửa/xóa được hồ sơ, máy của con phụ huynh B (403/404) — (API) _(2026-12-22: B xem danh sách rỗng; sửa/xóa con, tạo mã, xem máy, gỡ máy của A → 404; dữ liệu A không đổi)_
- [x] AC11. Token thiết bị không gọi được API của phụ huynh (ví dụ thêm video, sửa cài đặt) — (API) _(2026-12-22: token máy thật gọi xem/thêm hồ sơ, tạo mã, đổi PIN → 403; API video/cài đặt kiểm tra thêm khi làm UC2, UC4)_
- [x] AC12. Unit test cho service tài khoản, PIN, mã ghép đôi ở server — (UT) _(2026-12-22: AuthService, PinPolicy, ChildService, PairingService, DeviceService – 85 test đạt)_

## 6. Câu hỏi đã trả lời
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| Q1-1 | Xác minh email | Không (hướng phát triển) | 2026-12-21 |
| Q1-2 | Thời hạn đăng nhập | Token phụ huynh 30 ngày, không refresh token; token thiết bị không hết hạn, chỉ mất hiệu lực khi gỡ máy | 2026-12-21 |
| Q1-3 | Sai mật khẩu nhiều lần | Sai 5 lần liên tiếp → khóa đăng nhập 5 phút | 2026-12-21 |
| Q1-4 | Đổi PIN cần gì | Nhập mật khẩu tài khoản (không cần PIN cũ) | 2026-12-21 |
| Q1-5 | PIN dễ đoán | Chặn 4 số giống nhau và dãy tăng/giảm liên tiếp (`1234`, `4321`…) | 2026-12-21 |
| Q1-6 | Xóa hồ sơ trẻ | Xóa hẳn hồ sơ cùng video, phiên xem, cảnh báo, máy đã ghép; gõ lại tên trẻ để xác nhận | 2026-12-21 |
| Q1-7 | Sai mã ghép đôi | Sai 5 lần trên một máy → chờ 1 phút | 2026-12-21 |
| Q1-8 | Gỡ liên kết trên máy trẻ | Có, sau khi nhập PIN | 2026-12-21 |
| Q1-9 | Đổi bảng | Thêm bảng `PairingCode`; `Device` bỏ `PairingCode`, `FcmToken`, thêm `DeviceName`; `ParentAccount.Pin` → `PinHash` | 2026-12-21 |
| (tổng quan Q1, Q2, Q3, Q11) | Thiết bị, quan hệ dữ liệu, ghép đôi, độ tuổi | Phụ huynh dùng điện thoại riêng; 1 phụ huynh – nhiều trẻ, 1 trẻ – nhiều máy, 1 máy – 1 trẻ; ghép đôi mã 6 số hạn 10 phút dùng 1 lần; tuổi 4–12 | 2026-12-20 |
| (tổng quan Q13) | Không làm | Quên mật khẩu, admin, xóa tài khoản | 2026-12-21 |
| Q1-0 | Đăng nhập bằng Google | Không làm (cần thư viện + cấu hình Google Cloud, dễ lỗi khi demo bản APK release); ghi là hướng phát triển | 2026-12-21 |

## 7. Thay đổi so với đặc tả ban đầu
| Ngày | Thay đổi | Lý do | Người đồng ý |
|---|---|---|---|
| 2026-12-22 | Chi tiết kỹ thuật khi code UC1.1–1.2: mật khẩu tối đa **72 ký tự** (giới hạn của BCrypt); email so sánh không phân biệt hoa/thường; "nhập lại mật khẩu" kiểm tra trên app; bị khóa trả mã **423**, câu báo tính số phút còn lại; đúng mật khẩu 1 lần thì đếm sai lại từ 0. Đăng ký FCM token khi đăng nhập và API đăng xuất làm cùng UC4.5 (cần Firebase) | Đặc tả chưa quy định; chọn theo cách thông dụng | Bạn (2026-12-22) |
| 2026-12-22 | Chi tiết kỹ thuật khi code UC1.3: đặt PIN lần đầu không cần mật khẩu, đổi PIN thì cần; **nhập sai mật khẩu khi đổi PIN tính chung bộ đếm khóa với đăng nhập** (5 lần → khóa 5 phút); sai mật khẩu trả **403** (không dùng 401 vì app hiểu 401 là phải đăng nhập lại) | Chống đoán mật khẩu qua màn đổi PIN khi máy phụ huynh đang mở sẵn | Chờ bạn xác nhận |
| 2026-12-22 | Chi tiết kỹ thuật khi code UC1.4: "gõ lại tên để xác nhận xóa" do **app** kiểm tra (server chỉ nhận `DELETE`); hồ sơ của phụ huynh khác trả **404** (không lộ là hồ sơ có tồn tại); tuổi = năm nay **theo giờ Việt Nam** − năm sinh; tên bỏ khoảng trắng đầu/cuối, tối đa 50 ký tự; cài đặt giới hạn xem/sửa qua API riêng của UC4.1 | Đặc tả chưa quy định; chọn theo cách thông dụng | Bạn (2026-12-22) |
| 2026-12-22 | Chi tiết kỹ thuật khi code UC1.5–1.7: đếm "sai 5 lần" theo **địa chỉ IP** máy gọi, lưu trong bộ nhớ server (máy chưa có danh tính lúc nhập mã); bị chặn trả **429**; E6.3 làm bằng cách app gửi kèm **token thiết bị cũ** khi ghép lại → server xóa liên kết cũ; thêm API **`DELETE /api/devices/me`** cho A7.1; ghép đôi trả về tên + năm sinh trẻ; mã 6 số sinh bằng bộ sinh số ngẫu nhiên an toàn, không trùng mã đang còn hiệu lực | Đặc tả chưa quy định cách làm | Bạn (2026-12-22) |
| 2026-12-21 | Thêm bảng `PairingCode`; `Device` bỏ `PairingCode`, `FcmToken`, thêm `DeviceName`; `Pin` → `PinHash` (so với CLAUDE.md mục 7) | Mã tạo trước khi có thiết bị, cần hạn dùng; máy trẻ không nhận thông báo | Bạn (2026-12-21) |
