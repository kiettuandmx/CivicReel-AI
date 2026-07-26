# CivicReel AI - Thiết kế sửa lỗi đối chiếu bằng chứng AI

## 1. Bối cảnh

OpenRouter trả về các bằng chứng gồm `field`, `pageNumber`, `quote` và
`reason`. Backend phải kiểm tra `quote` thực sự xuất hiện trong
`CleanedText` của đúng trang để ngăn AI tạo bằng chứng không tồn tại.

Quy tắc hiện tại chỉ chuẩn hóa khoảng trắng rồi so sánh có phân biệt hoa
thường. Điều này làm một số trích dẫn hợp lệ bị từ chối khi PDF chứa khác
biệt kỹ thuật về Unicode, chữ hoa thường, dấu ngoặc kép hoặc dấu gạch.

## 2. Mục tiêu

- Chấp nhận trích dẫn chỉ khác nhau ở các biểu diễn kỹ thuật không làm thay
  đổi nội dung.
- Tiếp tục từ chối trích dẫn sai trang, diễn đạt lại hoặc không tồn tại.
- Khi AI trả bằng chứng không hợp lệ, cho phép OpenRouter tạo lại kết quả
  đúng một lần.
- Không thay đổi database và không mở rộng ra ngoài bước phân tích, chỉnh sửa,
  xác nhận tài liệu.

## 3. Phương án được chọn

Sử dụng hai lớp xử lý:

1. Chuẩn hóa an toàn trước khi đối chiếu.
2. Tự sửa `pageNumber` nếu quote khớp nguyên văn ở duy nhất một trang khác.
3. Retry OpenRouter tối đa một lần nếu và chỉ nếu bằng chứng vẫn không thể
   kiểm chứng chắc chắn.

Không sử dụng so khớp mờ theo phần trăm vì có thể chấp nhận câu gần nghĩa
nhưng không phải bằng chứng nguyên văn.

## 4. Quy tắc chuẩn hóa bằng chứng

Cả `CleanedText` của trang và `quote` của AI được chuẩn hóa giống nhau:

- Chuẩn hóa Unicode về Form C.
- Gom các khoảng trắng liên tiếp thành một khoảng trắng và loại bỏ khoảng
  trắng ở đầu, cuối.
- So sánh không phân biệt chữ hoa và chữ thường bằng quy tắc ordinal.
- Quy đổi các biến thể dấu ngoặc kép cong thành dấu ngoặc kép thẳng.
- Quy đổi các biến thể dấu gạch ngang thông dụng thành dấu gạch ngang ASCII.

Không xóa toàn bộ dấu câu, không bỏ dấu tiếng Việt và không thay đổi từ ngữ.
Vì vậy câu bị AI diễn đạt lại vẫn phải bị từ chối.

## 4.1. Tự sửa số trang có căn cứ

Nếu quote không xuất hiện ở trang AI khai báo, validator tìm quote đã chuẩn
hóa trên toàn bộ các trang:

- Nếu quote chỉ xuất hiện ở đúng một trang, backend thay `pageNumber` bằng số
  trang thực tế trước khi tạo `AnalysisJson`.
- Nếu quote xuất hiện ở nhiều trang, backend không tự chọn trang.
- Nếu quote không xuất hiện ở trang nào, backend không tự tạo hoặc sửa quote.

Việc sửa số trang không dùng suy luận hoặc so khớp mờ; trang thay thế phải
được chứng minh bằng phép khớp nguyên văn sau chuẩn hóa.

## 5. Luồng retry

1. `DocumentAnalysisService` gọi OpenRouter lần đầu.
2. `AnalysisResponseValidator` kiểm tra JSON và bằng chứng.
3. Nếu hợp lệ, hệ thống lưu `AnalysisJson` như hiện tại.
4. Nếu quote khớp duy nhất ở trang khác, validator tự sửa `pageNumber` và kết
   quả được xem là hợp lệ, không gọi lại OpenRouter.
5. Nếu lỗi vẫn có mã `invalid_ai_evidence`, service gọi OpenRouter thêm đúng
   một lần và truyền hướng dẫn sửa: tạo lại toàn bộ JSON, sao chép trích dẫn
   nguyên văn từ đúng trang, không diễn đạt lại.
6. Kết quả lần hai được validation lại bằng cùng quy tắc.
7. Nếu lần hai vẫn sai, hệ thống trả lỗi và đánh dấu tài liệu `Failed` như
   hiện tại.

Không retry đối với:

- `invalid_ai_response`.
- Lỗi mạng hoặc timeout.
- OpenRouter trả lỗi HTTP.
- Yêu cầu bị người dùng hủy.
- Các lỗi hệ thống hoặc database.

## 6. Thay đổi thành phần

- `AnalysisResponseValidator`: bổ sung chuẩn hóa Unicode và ký tự kỹ thuật,
  đồng thời so sánh không phân biệt hoa thường.
- `IOpenRouterAnalysisService` và `OpenRouterAnalysisService`: cho phép nhận
  hướng dẫn sửa tùy chọn ở lần retry.
- `DocumentAnalysisService`: điều phối tối đa hai lần gọi và chỉ retry với
  `invalid_ai_evidence`.
- Không thêm model, DTO lưu trữ, bảng hoặc cột database.
- Frontend giữ nguyên; người dùng chỉ nhận lỗi nếu cả hai lần đều thất bại.

## 7. Kiểm thử

Các test cần chứng minh:

- Trích dẫn khác chữ hoa thường vẫn hợp lệ.
- Trích dẫn có Unicode tương đương, dấu ngoặc hoặc dấu gạch khác dạng vẫn hợp
  lệ.
- Trích dẫn bị diễn đạt lại vẫn bị từ chối.
- Quote khớp duy nhất ở trang khác được sửa `pageNumber` trong cả result và
  canonical `AnalysisJson`.
- Quote xuất hiện ở nhiều trang khác nhau không được tự động gán trang.
- `DocumentAnalysisService` retry đúng một lần khi lần đầu có
  `invalid_ai_evidence`.
- Không retry với `invalid_ai_response` hoặc lỗi khác.
- Nếu lần retry vẫn sai, lỗi được trả về và không gọi OpenRouter lần thứ ba.
- Toàn bộ test backend hiện có tiếp tục vượt qua.

## 8. Tiêu chí hoàn thành

- Tài liệu có khác biệt kỹ thuật giống file “Quyết định 623…” không còn bị
  từ chối chỉ vì chữ hoa thường hoặc dạng dấu câu.
- Bằng chứng vẫn phải giữ nguyên từ ngữ; số trang lưu cuối cùng phải là trang
  backend đã đối chiếu được từ `CleanedText`.
- Mỗi lượt phân tích phát sinh tối đa một lần gọi OpenRouter bổ sung.
- Không thay đổi phạm vi nghiệp vụ hoặc cấu trúc dữ liệu đã thống nhất.

## 9. Neo bằng chứng theo mã nguồn

Kết quả thử nghiệm thực tế cho thấy AI vẫn có thể diễn đạt lại quote dù prompt
đã yêu cầu sao chép nguyên văn. Vì vậy OpenRouter không còn chịu trách nhiệm
viết `quote` hoặc khai báo `pageNumber`.

Backend tạo catalog nguồn từ từng dòng không trống trong `CleanedText`:

- Mã có dạng `P{pageNumber}-L{lineNumber}`, ví dụ `P1-L4`.
- Prompt gửi mỗi dòng kèm mã nguồn tương ứng.
- JSON trung gian của AI trả `field`, `sourceId` và `reason`.
- Backend tra `sourceId`, tự tạo `EvidenceItem` với đúng `pageNumber` và nguyên
  văn dòng nguồn làm `quote`.

JSON cuối cùng lưu trong `AnalysisJson` và trả frontend vẫn giữ cấu trúc
`field`, `pageNumber`, `quote`, `reason`; database và frontend không thay đổi.
Nếu AI trả mã nguồn không tồn tại, validation trả `invalid_ai_evidence` và
luồng retry một lần vẫn được sử dụng.
