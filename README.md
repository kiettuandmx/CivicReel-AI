# CivicReel AI

CivicReel AI chuyển tài liệu tuyên truyền dạng PDF có lớp chữ thành kết quả
phân tích có căn cứ để người dùng xem, chỉnh sửa và xác nhận.

## Chạy toàn bộ bằng Docker

Yêu cầu duy nhất là Docker Desktop trên Windows hoặc Docker Engine kèm Docker
Compose trên Linux.

1. Sao chép `.env.example` thành `.env`.
2. Thay các giá trị placeholder, bao gồm `OPENROUTER_API_KEY`.
3. Tại thư mục gốc của project, chạy:

   ```text
   docker compose up --build
   ```

4. Mở `http://localhost:5173`.

Backend: `http://localhost:5289`  
MySQL: `localhost:3306`

Không commit file `.env`.

## Dừng project

```text
docker compose down
```

Dữ liệu vẫn nằm trong Docker volumes. Chỉ dùng lệnh sau khi chủ động muốn xóa
cả database và các PDF đã lưu:

```text
docker compose down --volumes
```
