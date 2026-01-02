# RealtimeChat

Ứng dụng chat realtime với .NET 9 (SignalR) và web Vite + React.
Giao diện đã Việt hóa theo phong cách Messenger/Zalo, giữ một số từ mượn phổ biến (Admin, Chat, Scam, Community).

## Tính năng
- Chat realtime (SignalR) và hiển thị trạng thái online.
- Direct chat và phòng Community chung.
- Admin dashboard (thống kê, top người gửi Scam, quản lý người dùng).
- Phát hiện Scam (ML.NET) + auto-ban + khiếu nại.
- Upload ảnh trong chat (lưu local trên server).

## Yêu cầu
- .NET SDK 9
- Node.js 18+
- Docker (tuỳ chọn, cho Postgres)

## Chạy nhanh
1) Chạy Postgres:
```
docker compose up -d
```

2) Chạy API:
```
dotnet run --project Chat.Api --launch-profile http
```

3) Chạy web:
```
cd chat-web
npm install
npm run dev
```

Truy cập:
- Web: http://localhost:5173
- API: http://localhost:5190

## Cấu hình
`Chat.Api/appsettings.json`:
- `ConnectionStrings:Default` (kết nối Postgres)
- `Jwt:Key` (nên đổi cho môi trường thật)
- `AdminSeed` (tài khoản Admin mặc định)
- `Scam` (threshold + auto-ban)

Optional cho web:
- `VITE_API_URL` để chỉ định địa chỉ API. Nếu không set, web sẽ dùng host hiện tại + port 5190.

## Admin
Đăng nhập bằng tài khoản Admin trong `Chat.Api/appsettings.json`:
- Email: `admin@local`
- Password: `Admin@12345`

Trang Admin: `http://localhost:5173/admin`

## Phát hiện Scam
API sử dụng ML.NET và file `Chat.Api/scam_model.zip`.

Train lại model:
```
cd ScamModel.Trainer
dotnet run
```
Copy `scam_model.zip` vào `Chat.Api/` và restart API.

Tự động ban:
- `Scam:AutoBanThreshold` (mặc định 5)
- `Scam:AutoBanMinutes` (mặc định 60)

## Upload ảnh
Endpoint: `POST /api/uploads/image` (multipart/form-data, field name `file`).
File được lưu vào `Chat.Api/uploads` và phục vụ qua `/uploads/...`.

Mặc định:
- Size tối đa: 5 MB
- Định dạng: jpg, jpeg, png, webp, gif

## Truy cập trong LAN
Chạy API trên tất cả interface (đã set trong launch profile):
```
dotnet run --project Chat.Api --launch-profile http
```
Vite đã `host: true` trong repo này.

Từ thiết bị khác trong cùng LAN:
```
http://<server-ip>:5173
```

Nếu không vào được, mở firewall cho port 5173 và 5190.

## Xử lý sự cố
- Nếu gặp lỗi thiếu column/table, restart API (có bootstrap schema).
- Reset DB (docker):
```
docker compose down -v
docker compose up -d
```
- Nếu `dotnet build` bị lock file, dừng API rồi build lại.
