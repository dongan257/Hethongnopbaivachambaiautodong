# Hệ thống nộp bài và chấm bài tự động

Project hiện thực năm chức năng đầu tiên của đề tài:

1. Tra cứu danh sách bài tập.
2. Nộp bài cho một bài tập.
3. Lưu submission với trạng thái `Submitted`.
4. Gửi yêu cầu chấm qua RabbitMQ.
5. Worker nhận yêu cầu, chấm mô phỏng và gửi kết quả sang RabbitMQ.

API dùng ASP.NET Core Minimal API, dữ liệu dùng SQLite. Bản ghi submission và thông điệp outbox được lưu trong cùng giao dịch; dịch vụ nền gửi outbox sang hàng đợi RabbitMQ với publisher confirms. Nếu RabbitMQ tạm thời không hoạt động, submission vẫn được lưu và outbox sẽ thử gửi lại. Cơ chế này bảo đảm gửi ít nhất một lần; consumer về sau cần xử lý lặp dựa trên `messageId`.

Worker đọc `grading.submissions`, gửi kết quả vào `grading.results`, và chuyển thông điệp không hợp lệ vào `grading.submissions.dead`. Worker chỉ xác nhận yêu cầu sau khi kết quả đã được RabbitMQ xác nhận; nếu gửi kết quả lỗi, yêu cầu được đưa lại vào hàng đợi. Consumer chức năng sau cần xử lý lặp theo `submissionId`.

Quy tắc hiện tại trả điểm mô phỏng cố định `8` để thể hiện luồng xử lý. API hiện chỉ nhận URL repository nên Worker không tải hoặc chạy mã nguồn, cũng không coi độ dài URL là nội dung bài làm. Kết quả mới nằm trong queue; phần lưu điểm, nhận xét và trạng thái sẽ được triển khai ở chức năng tiếp theo.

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

Mở một cửa sổ PowerShell khác để chạy Worker:

```powershell
$env:RabbitMq__Password = '<mật-khẩu-trong-file-.env>'
dotnet run --project src\HeThongNopBai.GradingWorker
```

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

Tài liệu gRPC Chương 5 minh họa dịch vụ chấm gọi đồng bộ bằng gRPC và quy tắc dựa trên độ dài `answerText`. Đề tài này giữ luồng bất đồng bộ RabbitMQ như sơ đồ; do yêu cầu nộp bài hiện chỉ có URL repository, Worker dùng quy tắc mô phỏng cố định thay vì giả vờ chấm nội dung chưa được cung cấp.

## Kiểm thử

```powershell
dotnet test
```
