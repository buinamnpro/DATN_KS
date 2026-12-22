# Thiết kế cơ sở dữ liệu (MySQL)

> Trạng thái: ✅ Đã duyệt
> Người duyệt: Bùi Nam · Ngày duyệt: 2026-12-21
> Nguồn: gom từ các đặc tả UC1–UC5 đã duyệt (mục "Bảng CSDL liên quan" và "Thay đổi"). Thay thế bản nháp ở CLAUDE.md mục 7.

## 1. Nguyên tắc chung
- **Hệ quản trị:** MySQL 8, truy cập bằng Entity Framework Core 10 (MySql.EntityFrameworkCore), tạo bảng bằng **migration** (code-first).
- **Khóa chính:** `Id INT AUTO_INCREMENT` cho mọi bảng.
- **Thời gian:** lưu `DATETIME` theo **UTC**; khi tổng hợp báo cáo mới đổi sang giờ Việt Nam UTC+7 (BR5.1). Riêng `TimeExtension.Date` là ngày theo giờ Việt Nam.
- **Bảng mã ký tự:** `utf8mb4` (tiêu đề video có tiếng Việt, emoji).
- **Không lưu hình ảnh** camera ở bất kỳ bảng nào; chỉ lưu con số (BR3.2).
- **Mật khẩu, PIN:** chỉ lưu chuỗi băm BCrypt (BR1.2).
- **Loại cảnh báo** lưu dạng chuỗi (`TooClose`, …) thay vì số, để đọc thẳng trong CSDL và báo cáo dễ hiểu.

## 2. Sơ đồ quan hệ (ERD)

```mermaid
erDiagram
    ParentAccount ||--o{ ParentDevice : "đăng nhập trên"
    ParentAccount ||--o{ ChildProfile : "quản lý"
    ChildProfile ||--o{ PairingCode : "có mã ghép đôi"
    ChildProfile ||--o{ Device : "dùng máy"
    ChildProfile ||--o{ AllowedVideo : "được xem"
    ChildProfile ||--o{ WatchSession : "có phiên xem"
    ChildProfile ||--o{ TimeExtension : "được cho thêm giờ"
    AllowedVideo ||--o{ WatchSession : "được xem trong"
    Device |o--o{ WatchSession : "phát trên"
    WatchSession ||--o{ AlertEvent : "phát sinh"

    ParentAccount {
        int Id PK
        varchar Email UK
        varchar PasswordHash
        varchar PinHash
        int FailedLoginCount
        datetime LockoutUntil
        datetime CreatedAt
    }
    ParentDevice {
        int Id PK
        int ParentId FK
        varchar FcmToken UK
        datetime CreatedAt
        datetime LastSeenAt
    }
    ChildProfile {
        int Id PK
        int ParentId FK
        varchar Name
        smallint BirthYear
        int WeekdayLimitMinutes
        int WeekendLimitMinutes
        int BreakIntervalMinutes
        int DistanceThresholdCm
        datetime CreatedAt
    }
    PairingCode {
        int Id PK
        int ChildId FK
        char Code
        datetime ExpiresAt
        datetime UsedAt
        datetime CreatedAt
    }
    Device {
        int Id PK
        int ChildId FK
        varchar DeviceName
        datetime CreatedAt
        datetime LastSeenAt
    }
    AllowedVideo {
        int Id PK
        int ChildId FK
        varchar YoutubeVideoId
        varchar Title
        varchar ChannelTitle
        varchar ThumbnailUrl
        datetime AddedAt
        datetime UnplayableAt
        datetime RemovedAt
    }
    WatchSession {
        int Id PK
        char ClientSessionId UK
        int ChildId FK
        int DeviceId FK
        int AllowedVideoId FK
        datetime StartAt
        datetime EndAt
        int WatchedSeconds
        decimal AvgDistanceCm
    }
    AlertEvent {
        int Id PK
        int SessionId FK
        varchar Type
        datetime OccurredAt
        decimal DistanceCm
        int DurationSeconds
    }
    TimeExtension {
        int Id PK
        int ChildId FK
        date Date
        int Minutes
        datetime CreatedAt
    }
```

## 3. Từ điển dữ liệu (dùng cho báo cáo khóa luận)

### 3.1. `ParentAccount` – Tài khoản phụ huynh (UC1)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK, tự tăng | Mã tài khoản |
| Email | VARCHAR(255) | NOT NULL, UNIQUE | Email đăng nhập |
| PasswordHash | VARCHAR(100) | NOT NULL | Mật khẩu đã băm BCrypt |
| PinHash | VARCHAR(100) | NULL | PIN 4 số đã băm BCrypt; NULL khi chưa đặt PIN |
| FailedLoginCount | INT | NOT NULL, mặc định 0 | Số lần sai mật khẩu liên tiếp (Q1-3) |
| LockoutUntil | DATETIME | NULL | Bị khóa đăng nhập đến lúc này (sai 5 lần → +5 phút) |
| CreatedAt | DATETIME | NOT NULL | Ngày tạo |

### 3.2. `ParentDevice` – Điện thoại phụ huynh nhận thông báo (UC1.2, UC4.5)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ParentId | INT | FK → ParentAccount, xóa theo | Chủ tài khoản |
| FcmToken | VARCHAR(255) | NOT NULL, UNIQUE | Mã nhận thông báo Firebase của điện thoại |
| CreatedAt | DATETIME | NOT NULL | Lần đăng nhập đầu trên máy này |
| LastSeenAt | DATETIME | NOT NULL | Lần dùng gần nhất |

### 3.3. `ChildProfile` – Hồ sơ trẻ và cài đặt giám sát (UC1.4, UC4.1)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ParentId | INT | FK → ParentAccount, xóa theo | Phụ huynh quản lý (không có chức năng xóa tài khoản – Q13) |
| Name | VARCHAR(50) | NOT NULL | Tên gọi của trẻ |
| BirthYear | SMALLINT | NOT NULL | Năm sinh (tuổi 4–12); dùng cho đo khoảng cách theo tuổi |
| WeekdayLimitMinutes | INT | NOT NULL, mặc định 60, 15–240 | Giới hạn xem thứ 2 – thứ 6 |
| WeekendLimitMinutes | INT | NOT NULL, mặc định 90, 15–240 | Giới hạn xem thứ 7, chủ nhật |
| BreakIntervalMinutes | INT | NOT NULL, mặc định 20, 10–40 | Chu kỳ nghỉ mắt |
| DistanceThresholdCm | INT | NOT NULL, mặc định 30, 25–45 | Ngưỡng ngồi quá gần |
| CreatedAt | DATETIME | NOT NULL | |

### 3.4. `PairingCode` – Mã ghép đôi máy của trẻ (UC1.5, UC1.6)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ChildId | INT | FK → ChildProfile, xóa theo | Trẻ sẽ được gắn với máy |
| Code | CHAR(6) | NOT NULL, có chỉ mục | Mã 6 số |
| ExpiresAt | DATETIME | NOT NULL | Hết hạn = lúc tạo + 10 phút |
| UsedAt | DATETIME | NULL | Thời điểm đã dùng; khác NULL là hết hiệu lực |
| CreatedAt | DATETIME | NOT NULL | |

### 3.5. `Device` – Máy của trẻ đã ghép đôi (UC1.6, UC1.7)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | Mã thiết bị (nằm trong token thiết bị) |
| ChildId | INT | FK → ChildProfile, xóa theo | Trẻ dùng máy này |
| DeviceName | VARCHAR(100) | NOT NULL | Tên máy, ví dụ "OPPO CPH2363" |
| CreatedAt | DATETIME | NOT NULL | Ngày ghép đôi |
| LastSeenAt | DATETIME | NOT NULL | Lần gọi server gần nhất |

### 3.6. `AllowedVideo` – Video được phép (UC2)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ChildId | INT | FK → ChildProfile, xóa theo | Trẻ được xem |
| YoutubeVideoId | VARCHAR(20) | NOT NULL | Mã video YouTube (11 ký tự) |
| Title | VARCHAR(255) | NOT NULL | Tiêu đề (từ oEmbed) |
| ChannelTitle | VARCHAR(255) | NOT NULL | Tên kênh (từ oEmbed) |
| ThumbnailUrl | VARCHAR(500) | NOT NULL | Ảnh thu nhỏ |
| AddedAt | DATETIME | NOT NULL | Ngày thêm |
| UnplayableAt | DATETIME | NULL | Máy trẻ báo không phát được (UC3 Q3-5); khác NULL → ẩn khỏi máy trẻ, hiện ⚠ cho phụ huynh |
| RemovedAt | DATETIME | NULL | Xóa mềm (Q2-5); khác NULL → ẩn khỏi danh sách |
| | | UNIQUE (ChildId, YoutubeVideoId) | Không trùng video trong một trẻ (BR2.2) |

### 3.7. `WatchSession` – Phiên xem (UC3.6)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ClientSessionId | CHAR(36) | NOT NULL, UNIQUE | Mã phiên do máy trẻ tạo (UUID) – gửi lại khi mất mạng **không bị trùng** (Q10) |
| ChildId | INT | FK → ChildProfile, xóa theo | |
| DeviceId | INT | FK → Device, NULL, **gỡ máy thì đặt NULL** | Máy đã phát; gỡ máy vẫn giữ lịch sử xem |
| AllowedVideoId | INT | FK → AllowedVideo, xóa theo | Video đã xem. Video chỉ bị xóa mềm nên thực tế chỉ xóa theo khi xóa hồ sơ trẻ |
| StartAt | DATETIME | NOT NULL | Bắt đầu phát |
| EndAt | DATETIME | NOT NULL | Rời màn hình video |
| WatchedSeconds | INT | NOT NULL | Thời gian xem thực (chỉ lúc đang phát – BR4.3) |
| AvgDistanceCm | DECIMAL(5,1) | NULL | Khoảng cách trung bình lúc phát và thấy mặt (Q3-8); NULL nếu không đo được |
| | | INDEX (ChildId, StartAt) | Truy vấn báo cáo theo ngày |

### 3.8. `AlertEvent` – Sự kiện cảnh báo (UC3.3, UC4.2, UC4.3)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| SessionId | INT | FK → WatchSession, xóa theo | Phiên xảy ra sự kiện |
| Type | VARCHAR(20) | NOT NULL | `TooClose` (ngồi gần), `NoFace` (không thấy mặt), `Break` (nghỉ mắt), `TimeLimit` (hết giờ) |
| OccurredAt | DATETIME | NOT NULL | Thời điểm bắt đầu sự kiện |
| DistanceCm | DECIMAL(5,1) | NULL | Khoảng cách nhỏ nhất (chỉ với `TooClose`) |
| DurationSeconds | INT | NULL | Video bị dừng bao lâu (với `TooClose`, `NoFace`, `Break`) |
| | | INDEX (SessionId, OccurredAt) | |

### 3.9. `TimeExtension` – Lần cho thêm giờ (UC4.4)
| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | INT | PK | |
| ChildId | INT | FK → ChildProfile, xóa theo | |
| Date | DATE | NOT NULL | Ngày áp dụng (giờ Việt Nam) – chỉ có hiệu lực trong ngày đó |
| Minutes | INT | NOT NULL (15, 30, 60) | Số phút cho thêm |
| CreatedAt | DATETIME | NOT NULL | Thời điểm cho thêm |
| | | INDEX (ChildId, Date) | |

## 4. Xóa dữ liệu
| Thao tác | Ảnh hưởng |
|---|---|
| Xóa hồ sơ trẻ (UC1.4) | Xóa theo: PairingCode, Device, AllowedVideo, WatchSession, AlertEvent, TimeExtension (Q1-6) |
| Gỡ máy (UC1.7) | Xóa dòng Device; `WatchSession.DeviceId` → NULL, lịch sử xem giữ nguyên |
| Xóa video (UC2.3) | **Không xóa dòng**, chỉ ghi `RemovedAt` (xóa mềm) |
| Đăng xuất (UC1.2) | Xóa dòng ParentDevice của điện thoại đó |
| Xóa tài khoản phụ huynh | Không làm (tổng quan Q13) |

## 5. Những thứ KHÔNG lưu trong CSDL (và lý do)
| Dữ liệu | Lưu ở đâu | Lý do |
|---|---|---|
| Hình ảnh camera | Không lưu ở đâu | Quyền riêng tư (BR3.2) |
| Hiệu chuẩn khoảng cách | Máy trẻ | Gắn với camera của máy (Q3-9) |
| Số lần sai PIN trên máy trẻ | Máy trẻ | PIN kiểm tra trên máy (Q3-6) |
| Số lần sai mã ghép đôi | Bộ nhớ server (giới hạn tần suất) | Chưa có thiết bị lúc nhập mã; không cần lưu lâu |
| Thời gian đã xem hôm nay | Tính từ `WatchSession` | Tránh lưu một số liệu ở hai nơi |
| Báo cáo ngày/tuần | Tính khi xem | Dữ liệu nhỏ, không cần bảng tổng hợp (UC5) |

## 6. Câu hỏi còn mở
> Mục này phải TRỐNG thì mới chuyển sang "✅ Đã duyệt".

_(Không còn câu hỏi.)_

**Đã trả lời:**
| # | Câu hỏi | Trả lời | Ngày |
|---|---|---|---|
| D-1 | Thêm `FailedLoginCount`, `LockoutUntil`, `ClientSessionId`, `WatchSession.DeviceId` | Đồng ý | 2026-12-21 |
| D-2 | Đặt tên bảng tiếng Việt? | Không: giữ tên tiếng Anh (khớp tên class C#, quy định CLAUDE.md mục 12); khóa luận ghi kèm tên tiếng Việt | 2026-12-21 |

## 7. Thay đổi so với bản nháp CLAUDE.md mục 7
| Bảng | Thay đổi | Theo quyết định |
|---|---|---|
| ParentAccount | `Pin` → `PinHash`; thêm `FailedLoginCount`, `LockoutUntil` | Q1-9, Q1-3 |
| ParentDevice | **Bảng mới** | Q4-10 |
| ChildProfile | `DailyLimitMinutes` → `WeekdayLimitMinutes` + `WeekendLimitMinutes` | 8a |
| PairingCode | **Bảng mới** (tách từ `Device.PairingCode`) | Q1-9 |
| Device | Bỏ `PairingCode`, `FcmToken`; thêm `DeviceName`, `CreatedAt` | Q1-9, Q9 |
| AllowedVideo | Bỏ `ChannelId`; thêm `ChannelTitle`, `UnplayableAt`, `RemovedAt` | Q14, Q2-5, Q3-5 |
| WatchSession | `VideoId` → `AllowedVideoId`; thêm `ClientSessionId`, `DeviceId` | D-1 |
| AlertEvent | Thêm loại `NoFace` | Q5-2 |
| TimeExtension | **Bảng mới** | Q4-9 |

## 8. Thay đổi sau khi duyệt
| Ngày | Thay đổi | Lý do |
|---|---|---|
| 2026-12-22 | Ghi rõ "xóa theo" cho `ChildProfile.ParentId` và `WatchSession.AllowedVideoId` (trước đó chưa ghi quy tắc xóa) | Khi tạo migration: xóa hồ sơ trẻ phải xóa được cả video lẫn phiên xem mà MySQL không chặn giữa chừng. Không đổi cột hay bảng |
