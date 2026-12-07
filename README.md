# Hệ thống nộp bài và chấm bài tự động

Project hiện thực bốn chức năng đầu tiên của đề tài:

1. Tra cứu danh sách bài tập.
2. Nộp bài cho một bài tập.
3. Lưu submission với trạng thái `Submitted`.
4. Gửi yêu cầu chấm qua RabbitMQ.

API dùng ASP.NET Core Minimal API, dữ liệu dùng SQLite. Bản ghi submission và thông điệp outbox được lưu trong cùng giao dịch; dịch vụ nền gửi outbox sang hàng đợi RabbitMQ với publisher confirms. Nếu RabbitMQ tạm thời không hoạt động, submission vẫn được lưu và outbox sẽ thử gửi lại. Cơ chế này bảo đảm gửi ít nhất một lần; consumer về sau cần xử lý lặp dựa trên `messageId`.

Project chỉ lưu URL repository, không tải hoặc chạy mã nguồn của sinh viên.

## Yêu cầu

- .NET 10 SDK
- Docker Desktop với Docker Compose

## Chạy RabbitMQ

```powershell
Copy-Item .env.example .env
```

Đổi `RABBITMQ_DEFAULT_PASS` trong `.env` thành mật khẩu riêng cho môi trường phát triển, sau đó chạy:

```powershell
docker compose up -d
$env:RabbitMq__Password = '<mật-khẩu-trong-file-.env>'
dotnet run --project src\HeThongNopBai.Api
```

RabbitMQ chỉ mở cổng trên máy cục bộ. Giao diện quản trị: `http://localhost:15672`.

## API hiện có

### Tra cứu bài tập

```http
GET /assignments
```

### Nộp bài

```http
POST /assignments/1/submissions
Content-Type: application/json

{
  "studentCode": "SV001",
  "repositoryUrl": "https://github.com/example/student-assignment"
}
```

API kiểm tra bài tập, mã sinh viên và URL HTTP/HTTPS; lưu bài nộp ở trạng thái `Submitted` cùng thông điệp outbox rồi trả về `202 Accepted`. `queueStatus: "Pending"` có nghĩa là yêu cầu đã được lưu bền vững và đang chờ dịch vụ nền gửi tới RabbitMQ.

## Kiểm thử

```powershell
dotnet test
```
