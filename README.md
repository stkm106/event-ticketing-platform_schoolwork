# Event Ticketing & Community Platform

Đồ án nhóm: nền tảng (sàn) bán vé sự kiện và cộng đồng. ASP.NET Core 10 MVC + Web API, SQL Server, Entity Framework Core (Code-First).

## 1. Mô hình vai trò

Hệ thống là nền tảng trung gian: Organizer tạo sự kiện, Client mua vé, Admin quản trị và thu phí hoa hồng.

| Vai trò | Làm được | Không làm được |
|---|---|---|
| Client | Xem sự kiện, đặt vé và thanh toán, xem vé của tôi, yêu thích, theo dõi Organizer, bình luận, đăng ký chờ vé | Tạo sự kiện |
| Organizer | Tạo và quản lý sự kiện, tạo và gán Staff, xem báo cáo doanh thu (gộp, phí nền tảng, thực nhận), xuất Excel | Mua vé, bình luận |
| Staff | Soát vé các sự kiện được gán (do Organizer hoặc Admin tạo tài khoản) | Mọi việc khác |
| Admin | Quản lý người dùng và danh mục, duyệt/từ chối sự kiện, gỡ sự kiện vi phạm, kiểm duyệt bình luận, xem doanh thu nền tảng | |

Client và Organizer tách hoàn toàn. Muốn vừa mua vé vừa tổ chức thì phải đăng ký 2 tài khoản với 2 email khác nhau.

Phí hoa hồng nền tảng: 8% giá trị vé, Organizer chịu (khách chỉ trả giá vé). Phí được chốt vào `Order.PlatformFee` lúc tạo đơn, chỉ tính đơn đã thanh toán, vé miễn phí không có phí. Tỷ lệ cấu hình ở `Platform:CommissionRate` trong `appsettings.json`.

## 2. Yêu cầu cài đặt

| Công cụ | Ghi chú |
|---|---|
| Visual Studio 2022/2026 | Cài workload **ASP.NET and web development** |
| .NET 10 SDK | Đi kèm Visual Studio mới. Kiểm tra bằng `dotnet --version` |
| SQL Server LocalDB | Đi kèm workload ở trên. Không cần cài SQL Server riêng |
| Git | Để clone và đẩy code |

## 3. Chạy project lần đầu

1. Clone repo:
   ```
   git clone https://github.com/stkm106/event-ticketing-platform_schoolwork.git
   ```
2. Mở file `.slnx` bằng Visual Studio. Thư viện NuGet tự tải về khi mở (Restore).
3. Kiểm tra `Checkout/appsettings.json` có đoạn sau (thêm nếu thiếu):
   ```json
   {
     "ConnectionStrings": {
       "Default": "Server=(localdb)\\MSSQLLocalDB;Database=CheckoutDb;Trusted_Connection=True;TrustServerCertificate=True"
     },
     "Platform": {
       "CommissionRate": 0.08
     },
     "Booking": {
       "ReservationMinutes": 10,
       "MaxTicketsPerType": 5,
       "CancelBeforeHours": 24
     }
   }
   ```
4. Nhấn **F5** (profile `https`). Trình duyệt mở trang chủ.

**Không cần chạy lệnh migration thủ công.** Khi khởi động, `Program.cs` tự động:
- tạo database `CheckoutDb` và áp dụng toàn bộ migration trong thư mục `Migrations/` (`db.Database.Migrate()`),
- nạp dữ liệu mẫu (`SeedData.Initialize`) nếu database còn trống.

Gửi email (nhắc lịch, xác nhận đơn, báo hủy) cần cấu hình SMTP bằng User Secrets (mục `Email`), không commit mật khẩu vào `appsettings.json`.

## 4. Tài khoản test

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Admin | admin@test.com | Admin@123 |
| Organizer | organizer1@test.com | Organizer@123 |
| Organizer | organizer2@test.com | Organizer@123 |
| Client | client1@test.com | Client@123 |
| Client | client2@test.com | Client@123 |
| Staff (soát vé, thuộc organizer1) | staff@test.com | Staff@123 |

Dữ liệu mẫu: 5 danh mục, 10 sự kiện đang mở bán (của organizer1 và organizer2), thêm sự kiện ở các trạng thái Chờ duyệt, Bị từ chối, Nháp, Đã hủy. Staff được phân công sẵn cho sự kiện 4 (bắt đầu sau khoảng 1 giờ).

## 5. Thay đổi cấu trúc database (Migration)

Làm khi sửa file trong `Models/Entities/` hoặc `Data/ApplicationDbContext.cs`.

Mở **Tools → NuGet Package Manager → Package Manager Console**, ô *Default project* chọn `Checkout`:

```powershell
$ErrorActionPreference = 'Continue'
Add-Migration TenThayDoi
Update-Database
```

Quy tắc:
- **Báo cả nhóm trước khi thêm migration.** Mỗi đợt thay đổi chỉ một người tạo migration, vì hai người cùng tạo sẽ đụng nhau ở `ApplicationDbContextModelSnapshot.cs`.
- Mỗi người đặt tên migration khác nhau và mô tả được thay đổi.
- Commit cả thư mục `Migrations/` cùng code.

### Sau khi pull về mà schema DB đã đổi

Khi người khác đã đổi cấu trúc bảng (ví dụ bản tách Client/Organizer, thêm phí nền tảng), database cũ trên máy bạn sẽ lỗi kiểu "Invalid column name". Làm lại sạch:

```powershell
$ErrorActionPreference = 'Continue'
Drop-Database        # gõ Y khi được hỏi
Update-Database      # hoặc chỉ cần chạy lại app, database tự tạo mới kèm dữ liệu mẫu
```
Dừng app đang chạy (Shift+F5) trước khi Drop. Không chạy `Add-Migration` trong trường hợp này, vì migration đã có sẵn trong repo.

### Làm lại migration từ đầu (hiếm khi dùng)
Xóa thư mục `Migrations/`, chạy `Add-Migration InitialCreate` rồi `Update-Database`. Chỉ làm khi cả nhóm đồng ý, vì mọi người phải reset DB theo.

## 6. Lưu ý lúc commit

- Không commit file database (`*.db`, `*.db-shm`, `*.db-wal`).
- Trang của Organizer dùng policy `OrganizerOnly`, trang mua vé và cộng đồng dùng `Client`, trang quản trị dùng `AdminOnly`, soát vé dùng `StaffOnly`.
- Làm trên nhánh riêng, mở Pull Request vào `master`, build được và đã tự test trước khi tạo PR.