# CivicReel video PoC

PoC này dựng một video tuyên truyền độc lập dài 15 giây bằng VieNeu-TTS
v3 Turbo và Remotion. Quy trình không kết nối ASP.NET Core, MySQL,
OpenRouter hoặc hệ thống triển khai production.

## Cấu hình cố định

- Video: 1080×1920, 30 FPS, 450 frame.
- Scene: 135/135/180 frame, bắt đầu tại frame 0/135/270.
- Voice: Quang Sơn, style `tu_nhien`.
- VieNeu: `vieneu==3.2.3`, ONNX CPU INT8.
- Model revision:
  `75ff82a72f54d55ed389e1eeb12041d3c4bac7d4`.
- Đầu ra: H.264 MP4 với AAC audio.

## Tái tạo môi trường

Chạy từ thư mục `render-worker/`.

```bash
npm ci
python3.14 -c 'import sys; assert sys.version_info >= (3, 10), sys.version'
python3.14 -m venv tts/.venv
tts/.venv/bin/python -m pip install --upgrade pip
tts/.venv/bin/python -m pip install -r tts/requirements.lock.txt
```

Không đổi package, model, backend hoặc Python nếu VieNeu tải hay khởi tạo
thất bại. Lệnh TTS đầu tiên tải đúng model revision đã khóa vào
`tts/.models/`.

## Audition và chọn giọng

Sinh ba mẫu giọng nam đã định trước:

```bash
tts/.venv/bin/python -m tts.audition
```

Nghe các WAV trong `public/audio/voice-samples/`, sau đó chạy lựa chọn
tương tác:

```bash
tts/.venv/bin/python -m tts.select_voice
```

PoC hiện tại chỉ được tái tạo với lựa chọn `Quang Sơn` và style
`tu_nhien` trong `selected-voice.json`.

## Sinh narration

```bash
tts/.venv/bin/python -m tts.synthesize
```

Lệnh tạo `public/audio/scene-01.wav`, `scene-02.wav`, `scene-03.wav` và
ghi thời lượng đo được vào `audio-manifest.json`. Lệnh phải dừng nếu WAV
rỗng, sai 48 kHz hoặc vượt ngân sách scene/composition; không tự cắt,
tăng tốc hoặc đổi giọng.

## Media preflight và test

Đặt đúng media được khai báo trong `media-sources.json`, rồi chạy:

```bash
npm run preflight
tts/.venv/bin/python -m pytest tts/tests -v
npm test
npm run typecheck
```

## Render frame đại diện

```bash
npm run render:scene-01
npm run render:scene-02
npm run render:scene-03
```

Kết quả local:

- `out/scene-01.png` tại frame 75.
- `out/scene-02.png` tại frame 225.
- `out/scene-03.png` tại frame 375.

## Render và xác minh MP4

```bash
npm run render
npm run verify:output
```

Video được ghi vào `out/civicreel-poc.mp4`. Bộ xác minh dùng binary
`ffprobe` do Remotion CLI cung cấp, không phụ thuộc `ffprobe` của hệ
thống. Nó yêu cầu file không rỗng, H.264 video 1080×1920 ở 30 FPS, thời
lượng 14.9–15.1 giây và AAC audio stream.

## Checklist duyệt thủ công

Xem toàn bộ `out/civicreel-poc.mp4` từ đầu đến cuối trước khi chấp nhận:

- [ ] Giọng nam tự nhiên và phù hợp sinh viên.
- [ ] Caption dễ đọc và xuất hiện đúng cụm.
- [ ] Từ khóa được làm nổi đúng.
- [ ] Nhạc không lấn voice.
- [ ] Chuyển cảnh mượt.
- [ ] Có video, ảnh chuyển động và motion graphic.
- [ ] Không có cảm giác slideshow đơn giản.
- [ ] Nội dung đúng tinh thần tài liệu đã xác nhận.

Các file trong `out/`, media tải về, model và WAV được giữ local bằng
`.gitignore`; không commit các binary này.

## Kết quả duyệt PoC hiện tại

Ngày 29/07/2026, video đã được xem toàn bộ và Task 7 được duyệt ở mức
PoC kỹ thuật. Các hạn chế được chấp nhận cho phiên bản này:

- Video vẫn thiên về video tư liệu và thuyết trình.
- Chưa phải phim tình huống có nhân vật diễn và can ngăn.
- Đây là hướng nội dung và nguồn media cần xem xét cho phiên bản tiếp
  theo, không phải lỗi của render hiện tại.
