# CivicReel AI — Thiết kế clip PoC đầu tiên

**Ngày:** 2026-07-29

**Trạng thái:** Đã được người dùng duyệt ngày 2026-07-29

## 1. Mục tiêu

Tạo một clip tuyên truyền ngắn để kiểm chứng VieNeu-TTS và Remotion có phù hợp với CivicReel AI hay không.

Nội dung đầu vào lấy từ bản `TA.pdf` đã xác nhận:

- DocumentId: `6295593d-7226-455c-9e6a-f0d24a4167f8`.
- Status: `Confirmed`.
- Chủ đề: Phòng, chống tác hại của ma túy.
- Đối tượng clip: Học sinh, sinh viên.

PoC hoạt động độc lập, chưa kết nối ASP.NET Core, MySQL hoặc OpenRouter.

## 2. Định dạng clip

- Thời lượng: 15 giây.
- Tỷ lệ: 9:16.
- Độ phân giải: 1080×1920.
- FPS: 30.
- Tổng số frame: 450.
- Đầu ra: MP4.
- Phong cách: tích cực, trẻ trung, gần gũi nhưng vẫn chính thống.
- Màu sắc: xanh sáng, trắng và xanh lá làm điểm nhấn.
- Cấu trúc: ba scene.
- Hình thức thể hiện: kết hợp video tư liệu, ảnh chuyển động và motion graphic.
- Âm thanh và chuyển động: có giọng đọc, caption, nhạc nền và chuyển cảnh.

## 3. Nội dung ba scene

### Scene 1 — 0 đến 5 giây

- Hình ảnh: video tư liệu học sinh/sinh viên.
- Xử lý hình ảnh: phủ gradient xanh nhẹ.
- Tiêu đề: **“ĐỪNG ĐÁNH ĐỔI TƯƠNG LAI”**.
- Lời đọc: “Ma túy hủy hoại sức khỏe và tương lai.”
- Từ khóa: “sức khỏe”, “tương lai”.

### Scene 2 — 5 đến 10 giây

- Hình ảnh: ảnh người trẻ, có hiệu ứng zoom/pan nhẹ.
- Chữ:
  - “Bản lĩnh không phải là dám thử.”
  - “Bản lĩnh là biết nói không.”
- Lời đọc: “Bản lĩnh là biết nói không, chủ động tránh xa ma túy.”
- Từ khóa: “bản lĩnh”, “nói không”, “tránh xa”.

### Scene 3 — 10 đến 15 giây

- Hình ảnh: motion graphic với biểu tượng khiên, nhóm bạn và hỗ trợ.
- Lời đọc: “Hãy bảo vệ bản thân, bạn bè và tìm người tin cậy khi gặp nguy cơ.”
- Dòng kết: **“CHỦ ĐỘNG TRÁNH XA MA TÚY”**.
- Dòng nhỏ: “Vì sức khỏe • Vì tương lai • Vì cộng đồng”.
- Từ khóa: “bảo vệ”, “người tin cậy”.

## 4. TTS

PoC sử dụng VieNeu-TTS v3 Turbo với các quyết định sau:

- Python >= 3.10.
- Chạy bằng CPU/ONNX.
- Không cần GPU cho PoC.
- Không voice cloning.
- Dùng giọng nam preset.
- Style: `tu_nhien`.
- Chưa khóa tên giọng. Cần tạo mẫu ngắn từ một số giọng nam để người dùng nghe và chọn.
- Xuất ba file WAV 48 kHz, mỗi scene một file.
- Khóa chính xác phiên bản package và model được sử dụng vì v3 Turbo đang early access.

Python script sẽ:

1. Đọc narration từ `video-plan.sample.json`.
2. Sinh `scene-01.wav`, `scene-02.wav` và `scene-03.wav`.
3. Đo thời lượng thật của từng file.
4. Ghi kết quả vào `audio-manifest.json`.
5. Báo lỗi nếu audio rỗng, không đọc được hoặc tổng thời lượng vượt ngân sách 15 giây của clip.

## 5. Caption

- Caption hiển thị theo cụm câu.
- Từ khóa được làm nổi bằng màu.
- Chưa yêu cầu timestamp chính xác từng từ.
- Thời gian caption dựa trên từng file WAV và `audio-manifest.json`.
- Chưa sử dụng WhisperX hoặc forced alignment.

## 6. Remotion

Project Node.js + React + TypeScript dự kiến đặt trong:

```text
render-worker/
```

Remotion sẽ:

1. Đọc `video-plan.sample.json`.
2. Đọc `audio-manifest.json`.
3. Dựng ba scene.
4. Ghép voice, caption, media, nhạc và transition.
5. Xuất `out/civicreel-poc.mp4`.

VieNeu-TTS không được gọi trong quá trình Remotion render từng frame. Audio phải được sinh trước và được Remotion đọc như media đầu vào.

Các component dự kiến:

- `CivicReelComposition`
- `SceneSequence`
- `OpeningScene`
- `ChoiceScene`
- `CallToActionScene`
- `PhraseCaption`
- `KeywordHighlight`
- `BackgroundMusic`
- `BrandMark`

## 7. Phạm vi không thực hiện

- Không kết nối ASP.NET Core.
- Không đọc MySQL.
- Không gọi OpenRouter.
- Không tự tạo VideoPlan bằng AI.
- Không xây render queue.
- Không tạo API TTS.
- Không xây timeline editor.
- Không voice cloning.
- Không căn timestamp từng từ.
- Không triển khai production.

## 8. Xử lý lỗi

PoC phải dừng và báo rõ khi:

- Không tải được VieNeu hoặc model.
- Không tìm thấy voice.
- Không tạo được WAV.
- Audio rỗng hoặc quá dài.
- Thiếu media.
- JSON sai cấu trúc.
- Remotion render thất bại.

PoC không được tự động thay voice, cắt lời hoặc thay media mà không báo.

## 9. Kiểm chứng

### Kiểm tra tự động

- JSON hợp lệ.
- Chuyển giây sang frame đúng.
- Tổng composition bằng 450 frame.
- Mỗi scene có media, narration và caption.
- Các file WAV tồn tại.
- Render được frame đại diện của mỗi scene.
- Render được MP4.
- Video có độ phân giải 1080×1920, tốc độ 30 FPS, thời lượng khoảng 15 giây và có audio.

### Kiểm tra thủ công

- Giọng nam tự nhiên và phù hợp với sinh viên.
- Caption dễ đọc.
- Caption xuất hiện đúng cụm.
- Nhạc không lấn voice.
- Chuyển cảnh mượt.
- Không có cảm giác như một slideshow đơn giản.
- Nội dung đúng tinh thần tài liệu.

## 10. Cấu trúc dự kiến

```text
CivicReelAI/
├── frontend/
├── backend/
└── render-worker/
    ├── video-plan.sample.json
    ├── audio-manifest.json
    ├── tts/
    ├── public/
    │   ├── audio/
    │   ├── images/
    │   ├── videos/
    │   └── music/
    ├── src/
    └── out/
```

Ở giai đoạn đặc tả này, `render-worker/` và các file bên trong mới là cấu trúc dự kiến; chưa được tạo hoặc triển khai.
