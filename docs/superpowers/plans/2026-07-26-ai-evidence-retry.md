# AI Evidence Validation and Retry Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Chấp nhận các trích dẫn chỉ khác biểu diễn kỹ thuật và tự yêu cầu OpenRouter tạo lại kết quả đúng một lần khi bằng chứng không hợp lệ.

**Architecture:** `AnalysisResponseValidator` tiếp tục là nơi duy nhất quyết định bằng chứng có khớp nguồn hay không, nhưng chuẩn hóa Unicode, khoảng trắng, chữ hoa thường và một số dấu câu tương đương trước khi so sánh. `DocumentAnalysisService` bắt riêng lỗi `invalid_ai_evidence` và điều phối một lần gọi OpenRouter bổ sung với hướng dẫn sửa; mọi lỗi khác vẫn đi theo luồng hiện tại.

**Tech Stack:** ASP.NET Core Web API, C#/.NET 10, xUnit, OpenRouter API, UglyToad.PdfPig, MySQL.

## Global Constraints

- Không dùng so khớp mờ hoặc độ tương đồng theo phần trăm.
- Không xóa dấu tiếng Việt, không xóa toàn bộ dấu câu và không thay đổi từ ngữ.
- Chỉ retry với mã lỗi `invalid_ai_evidence`.
- Mỗi lượt phân tích được gọi OpenRouter tối đa hai lần: một lần ban đầu và một lần sửa.
- Không thay đổi database, model lưu trữ, frontend hoặc phạm vi nghiệp vụ.
- API key tiếp tục chỉ được sử dụng ở backend.
- Thư mục `.git` hiện rỗng và chưa phải Git repository hợp lệ; chỉ chạy các bước commit sau khi metadata Git được khôi phục.

---

### Task 1: Chuẩn hóa trích dẫn an toàn

**Files:**
- Modify: `backend/CivicReel.API.Tests/Services/AnalysisResponseValidatorTests.cs`
- Modify: `backend/CivicReel.API/Services/AnalysisResponseValidator.cs`

**Interfaces:**
- Consumes: `IAnalysisResponseValidator.Validate(string json, IReadOnlyList<PdfPageText> pages)`.
- Produces: cùng interface hiện tại; không làm thay đổi caller.

- [ ] **Step 1: Viết test thất bại cho chữ hoa thường**

Thêm test sau vào `AnalysisResponseValidatorTests`:

```csharp
[Fact]
public void Validate_MatchesEvidenceIgnoringLetterCase()
{
    var json = JsonNode.Parse(ValidJson)!.AsObject();
    json["evidence"]![0]!["quote"] =
        "không lái xe sau khi uống rượu bia.";

    var validated = validator.Validate(json.ToJsonString(), pages);

    Assert.Single(validated.Result.Evidence);
}
```

- [ ] **Step 2: Viết test thất bại cho Unicode và dấu câu kỹ thuật**

Thêm một test sử dụng chuỗi Unicode dạng decomposed, ngoặc kép cong và gạch dài:

```csharp
[Fact]
public void Validate_MatchesEquivalentUnicodeQuotesAndDashes()
{
    const string pageText =
        "Thông điệp: “Không tái phạm – hãy chấp hành pháp luật”.";
    var sourcePages = new[]
    {
        new PdfPageText(
            1,
            pageText,
            pageText.Normalize(NormalizationForm.FormD),
            PageExtractionStatus.Success,
            null),
    };
    var json = JsonNode.Parse(ValidJson)!.AsObject();
    json["evidence"]![0]!["quote"] =
        "\"Không tái phạm - hãy chấp hành pháp luật\"";

    var validated = validator.Validate(json.ToJsonString(), sourcePages);

    Assert.Single(validated.Result.Evidence);
}
```

Thêm `using System.Text;` ở đầu file test.

- [ ] **Step 3: Thêm test bảo vệ việc không chấp nhận câu diễn đạt lại**

```csharp
[Fact]
public void Validate_RejectsParaphrasedEvidence()
{
    var json = JsonNode.Parse(ValidJson)!.AsObject();
    json["evidence"]![0]!["quote"] =
        "Sau khi dùng rượu bia thì không được điều khiển phương tiện.";

    var exception = Assert.Throws<AppException>(
        () => validator.Validate(json.ToJsonString(), pages));

    Assert.Equal("invalid_ai_evidence", exception.Code);
}
```

- [ ] **Step 4: Chạy test validator và xác nhận RED**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter AnalysisResponseValidatorTests
```

Working directory: `backend`

Expected: hai test tương đương kỹ thuật thất bại với `invalid_ai_evidence`; test diễn đạt lại vượt qua vì hành vi từ chối đã tồn tại.

- [ ] **Step 5: Cài đặt chuẩn hóa tối thiểu**

Trong `AnalysisResponseValidator.cs`, thêm `using System.Text;` và thay phép so sánh bằng:

```csharp
var normalizedPageText = NormalizeEvidenceText(page.CleanedText);
var normalizedQuote = NormalizeEvidenceText(evidence.Quote);
if (!normalizedPageText.Contains(
        normalizedQuote,
        StringComparison.OrdinalIgnoreCase))
{
    throw InvalidEvidence(
        $"Trích dẫn AI không khớp với nội dung trang {evidence.PageNumber}.");
}
```

Đổi tên `NormalizeWhitespace` thành `NormalizeEvidenceText` và triển khai:

```csharp
private static string NormalizeEvidenceText(string value)
{
    var normalized = value
        .Normalize(NormalizationForm.FormC)
        .Replace('\u2018', '\'')
        .Replace('\u2019', '\'')
        .Replace('\u201C', '"')
        .Replace('\u201D', '"')
        .Replace('\u2010', '-')
        .Replace('\u2011', '-')
        .Replace('\u2012', '-')
        .Replace('\u2013', '-')
        .Replace('\u2014', '-')
        .Replace('\u2015', '-');

    return Whitespace().Replace(normalized, " ").Trim();
}
```

- [ ] **Step 6: Chạy lại test validator và xác nhận GREEN**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter AnalysisResponseValidatorTests
```

Expected: tất cả test `AnalysisResponseValidatorTests` vượt qua.

- [ ] **Step 7: Commit Task 1 khi Git hoạt động**

```powershell
git add backend/CivicReel.API/Services/AnalysisResponseValidator.cs backend/CivicReel.API.Tests/Services/AnalysisResponseValidatorTests.cs
git commit -m "fix: normalize AI evidence safely"
```

---

### Task 2: Cho phép OpenRouter nhận hướng dẫn sửa

**Files:**
- Modify: `backend/CivicReel.API/Services/IOpenRouterAnalysisService.cs`
- Modify: `backend/CivicReel.API/Services/OpenRouterAnalysisService.cs`
- Modify: `backend/CivicReel.API.Tests/Services/OpenRouterAnalysisServiceTests.cs`
- Modify: `backend/CivicReel.API.Tests/Services/DocumentAnalysisServiceTests.cs`

**Interfaces:**
- Produces:

```csharp
Task<string> AnalyzeAsync(
    IReadOnlyList<PdfPageText> pages,
    CancellationToken cancellationToken,
    string? retryInstruction = null);
```

- Existing callers remain source-compatible nhờ tham số tùy chọn.

- [ ] **Step 1: Viết test thất bại cho retry instruction**

Thêm vào `OpenRouterAnalysisServiceTests`:

```csharp
[Fact]
public async Task AnalyzeAsync_IncludesRetryInstructionWhenProvided()
{
    var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
        JsonResponse("""{"choices":[{"message":{"content":"{\"topic\":\"test\"}"}}]}""")));
    var service = CreateService(handler);

    await service.AnalyzeAsync(
        pages,
        CancellationToken.None,
        "Trích dẫn trang 4 không khớp; hãy tạo lại JSON.");

    var body = JsonNode.Parse(handler.Body!)!;
    var prompt = body["messages"]![1]!["content"]!.GetValue<string>();
    Assert.Contains("Trích dẫn trang 4 không khớp", prompt);
    Assert.Contains("sao chép nguyên văn", prompt);
}
```

- [ ] **Step 2: Chạy test OpenRouter và xác nhận lỗi biên dịch RED**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter OpenRouterAnalysisServiceTests
```

Expected: build thất bại vì `AnalyzeAsync` chưa nhận tham số thứ ba.

- [ ] **Step 3: Mở rộng interface và implementation**

Đổi chữ ký trong interface và class thành:

```csharp
public async Task<string> AnalyzeAsync(
    IReadOnlyList<PdfPageText> pages,
    CancellationToken cancellationToken,
    string? retryInstruction = null)
```

Thay nội dung user prompt bằng helper:

```csharp
content = BuildPagePrompt(pages, retryInstruction),
```

Đổi helper thành:

```csharp
private static string BuildPagePrompt(
    IReadOnlyList<PdfPageText> pages,
    string? retryInstruction)
{
    var pageContent = string.Join(
        "\n\n",
        pages.Select(page =>
            $"--- PAGE {page.PageNumber} ---\n{page.CleanedText}"));

    if (string.IsNullOrWhiteSpace(retryInstruction))
    {
        return pageContent;
    }

    return
        $"{pageContent}\n\n"
        + "--- YÊU CẦU SỬA KẾT QUẢ ---\n"
        + $"{retryInstruction}\n"
        + "Hãy tạo lại toàn bộ JSON. Mọi quote phải được sao chép nguyên văn "
        + "từ đúng trang, không diễn đạt lại và không ghép các đoạn rời nhau.";
}
```

Cập nhật chữ ký fake trong `DocumentAnalysisServiceTests` để nhận tham số tùy
chọn nhưng chưa thay đổi hành vi:

```csharp
public Task<string> AnalyzeAsync(
    IReadOnlyList<PdfPageText> pages,
    CancellationToken cancellationToken,
    string? retryInstruction = null)
```

- [ ] **Step 4: Chạy test OpenRouter và xác nhận GREEN**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter OpenRouterAnalysisServiceTests
```

Expected: tất cả test `OpenRouterAnalysisServiceTests` vượt qua.

- [ ] **Step 5: Commit Task 2 khi Git hoạt động**

```powershell
git add backend/CivicReel.API/Services/IOpenRouterAnalysisService.cs backend/CivicReel.API/Services/OpenRouterAnalysisService.cs backend/CivicReel.API.Tests/Services/OpenRouterAnalysisServiceTests.cs backend/CivicReel.API.Tests/Services/DocumentAnalysisServiceTests.cs
git commit -m "feat: support OpenRouter correction instructions"
```

---

### Task 3: Retry đúng một lần khi bằng chứng không hợp lệ

**Files:**
- Modify: `backend/CivicReel.API/Services/DocumentAnalysisService.cs`
- Modify: `backend/CivicReel.API.Tests/Services/DocumentAnalysisServiceTests.cs`

**Interfaces:**
- Consumes: chữ ký `IOpenRouterAnalysisService.AnalyzeAsync` từ Task 2.
- Produces: hành vi retry nội bộ; API controller và response DTO giữ nguyên.

- [ ] **Step 1: Nâng fake OpenRouter thành hàng đợi phản hồi**

Trong `FakeOpenRouterService`, thay một phản hồi đơn bằng:

```csharp
public Queue<string> Responses { get; } = new();
public List<string?> RetryInstructions { get; } = [];
public int CallCount => RetryInstructions.Count;
```

Giữ `Json` để các test hiện tại không phải thay đổi toàn bộ. Trong
`AnalyzeAsync`, ghi nhận hướng dẫn và ưu tiên lấy từ queue:

```csharp
RetryInstructions.Add(retryInstruction);
BeforeReturn?.Invoke();
if (Exception is not null)
{
    return Task.FromException<string>(Exception);
}

return Task.FromResult(
    Responses.Count > 0 ? Responses.Dequeue() : Json);
```

- [ ] **Step 2: Viết test thất bại cho lần retry thành công**

```csharp
[Fact]
public async Task AnalyzeAsync_RetriesOnceWhenEvidenceIsInvalid()
{
    var invalidJson = AiJson.Replace(
        "Không lái xe sau khi uống rượu bia.",
        "Nội dung không tồn tại.");
    var repository = new FakeDocumentRepository();
    var openRouter = new FakeOpenRouterService();
    openRouter.Responses.Enqueue(invalidJson);
    openRouter.Responses.Enqueue(AiJson);
    var service = CreateService(repository, openRouter);

    var response = await service.AnalyzeAsync(
        CreatePdf(),
        CancellationToken.None);

    Assert.Equal(2, openRouter.CallCount);
    Assert.Null(openRouter.RetryInstructions[0]);
    Assert.Contains(
        "Trích dẫn AI không khớp",
        openRouter.RetryInstructions[1]);
    Assert.Equal(DocumentStatus.Analyzed, repository.Document!.Status);
    Assert.Equal("An toàn giao thông", response.Analysis.Topic);
}
```

- [ ] **Step 3: Viết test không retry lỗi JSON**

```csharp
[Fact]
public async Task AnalyzeAsync_DoesNotRetryInvalidJson()
{
    var repository = new FakeDocumentRepository();
    var openRouter = new FakeOpenRouterService { Json = "{not-json" };
    var service = CreateService(repository, openRouter);

    var exception = await Assert.ThrowsAsync<AppException>(
        () => service.AnalyzeAsync(CreatePdf(), CancellationToken.None));

    Assert.Equal("invalid_ai_response", exception.Code);
    Assert.Equal(1, openRouter.CallCount);
    Assert.Equal(DocumentStatus.Failed, repository.Document!.Status);
}
```

Thêm `using CivicReel.API.Exceptions;` vào file test.

- [ ] **Step 4: Viết test không gọi lần thứ ba**

```csharp
[Fact]
public async Task AnalyzeAsync_StopsAfterOneEvidenceRetry()
{
    var invalidJson = AiJson.Replace(
        "Không lái xe sau khi uống rượu bia.",
        "Nội dung không tồn tại.");
    var repository = new FakeDocumentRepository();
    var openRouter = new FakeOpenRouterService();
    openRouter.Responses.Enqueue(invalidJson);
    openRouter.Responses.Enqueue(invalidJson);
    var service = CreateService(repository, openRouter);

    var exception = await Assert.ThrowsAsync<AppException>(
        () => service.AnalyzeAsync(CreatePdf(), CancellationToken.None));

    Assert.Equal("invalid_ai_evidence", exception.Code);
    Assert.Equal(2, openRouter.CallCount);
    Assert.Equal(DocumentStatus.Failed, repository.Document!.Status);
}
```

- [ ] **Step 5: Chạy test service và xác nhận RED**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter DocumentAnalysisServiceTests
```

Expected: test retry thành công thất bại vì service mới gọi OpenRouter một lần.

- [ ] **Step 6: Cài đặt helper retry tối thiểu**

Trong `DocumentAnalysisService`, thay hai dòng gọi AI và validator bằng:

```csharp
var validated = await AnalyzeWithEvidenceRetryAsync(
    cleanedPages,
    cancellationToken);
```

Thêm method:

```csharp
private async Task<ValidatedAnalysis> AnalyzeWithEvidenceRetryAsync(
    IReadOnlyList<PdfPageText> pages,
    CancellationToken cancellationToken)
{
    var aiJson = await openRouter.AnalyzeAsync(pages, cancellationToken);
    try
    {
        return validator.Validate(aiJson, pages);
    }
    catch (AppException exception)
        when (exception.Code == "invalid_ai_evidence")
    {
        var retryJson = await openRouter.AnalyzeAsync(
            pages,
            cancellationToken,
            exception.Message);
        return validator.Validate(retryJson, pages);
    }
}
```

Không thêm vòng lặp: cấu trúc hai lần gọi cố định chứng minh rõ ràng rằng không
thể phát sinh lần gọi thứ ba.

- [ ] **Step 7: Chạy test service và xác nhận GREEN**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore --filter DocumentAnalysisServiceTests
```

Expected: tất cả test `DocumentAnalysisServiceTests` vượt qua.

- [ ] **Step 8: Commit Task 3 khi Git hoạt động**

```powershell
git add backend/CivicReel.API/Services/DocumentAnalysisService.cs backend/CivicReel.API.Tests/Services/DocumentAnalysisServiceTests.cs
git commit -m "fix: retry invalid AI evidence once"
```

---

### Task 4: Kiểm tra hồi quy và chạy thử tài liệu thật

**Files:**
- Verify only; không tạo migration hoặc thay đổi frontend.

**Interfaces:**
- Consumes: toàn bộ hành vi từ Task 1-3.
- Produces: bằng chứng build, test và tích hợp thực tế.

- [ ] **Step 1: Chạy toàn bộ backend tests**

Run:

```powershell
dotnet test CivicReel.API.Tests/CivicReel.API.Tests.csproj --no-restore
```

Working directory: `backend`

Expected: không có test thất bại.

- [ ] **Step 2: Build backend**

Run:

```powershell
dotnet build CivicReel.API/CivicReel.API.csproj --no-restore
```

Working directory: `backend`

Expected: exit code 0, không có compiler error.

- [ ] **Step 3: Khởi động lại backend**

Dừng đúng PID đang lắng nghe cổng `5289`, sau đó chạy:

```powershell
dotnet run --no-build --project backend/CivicReel.API --urls http://127.0.0.1:5289
```

Không dừng MySQL hoặc frontend.

- [ ] **Step 4: Gửi lại tài liệu thật đã lưu**

Run:

```powershell
curl.exe --silent --show-error --max-time 250 `
  --write-out "`nHTTP_STATUS:%{http_code}`n" `
  --form "file=@backend/CivicReel.API/storage/documents/756fbfb0bdd64d1baef9daac07337b9f.pdf;type=application/pdf" `
  http://127.0.0.1:5289/api/documents/analyze
```

Expected: HTTP 200 nếu lần đầu hoặc lần sửa có bằng chứng hợp lệ. Nếu OpenRouter
vẫn tạo bằng chứng sai ở cả hai lần, API được phép trả 422
`invalid_ai_evidence`, nhưng log/test phải chứng minh không có lần gọi thứ ba.

- [ ] **Step 5: Xác nhận CORS và frontend vẫn hoạt động**

Run:

```powershell
curl.exe --silent --output NUL --write-out "frontend=%{http_code}`n" http://127.0.0.1:5173/
curl.exe --silent --output NUL --write-out "backend=%{http_code}`n" `
  -X OPTIONS `
  -H "Origin: http://127.0.0.1:5173" `
  -H "Access-Control-Request-Method: POST" `
  http://127.0.0.1:5289/api/documents/analyze
```

Expected: frontend 200 và backend preflight 204.

- [ ] **Step 6: Commit kiểm tra cuối khi Git hoạt động**

Nếu không có thay đổi file mới thì không tạo commit rỗng. Nếu plan/spec chưa
được commit:

```powershell
git add docs/superpowers/specs/2026-07-26-ai-evidence-retry-design.md docs/superpowers/plans/2026-07-26-ai-evidence-retry.md
git commit -m "docs: specify AI evidence retry"
```

---

### Task 5: Tự sửa số trang khi quote khớp duy nhất

**Files:**
- Modify: `backend/CivicReel.API/Services/AnalysisResponseValidator.cs`
- Modify: `backend/CivicReel.API.Tests/Services/AnalysisResponseValidatorTests.cs`

**Behavior:**
- Nếu quote không nằm ở trang AI khai báo nhưng khớp duy nhất ở một trang
  khác, trả `ValidatedAnalysis` có `EvidenceItem.PageNumber` đã sửa.
- Serialize `CanonicalJson` từ result đã sửa.
- Nếu quote khớp nhiều trang hoặc không khớp trang nào, giữ lỗi
  `invalid_ai_evidence` để luồng retry hiện tại xử lý.

**TDD steps:**

- [ ] Đổi test báo trang thực tế thành test yêu cầu validator trả kết quả có
  số trang đã sửa và canonical JSON chứa số trang mới.
- [ ] Chạy `AnalysisResponseValidatorTests` và xác nhận test thất bại vì
  validator hiện còn ném exception.
- [ ] Tạo danh sách evidence đã kiểm chứng; dùng `evidence with {
  PageNumber = matchingPageNumbers[0] }` khi chỉ có một trang khớp.
- [ ] Tạo `result with { Evidence = validatedEvidence }` trước khi serialize.
- [ ] Thêm test chứng minh quote xuất hiện ở nhiều trang vẫn bị từ chối.
- [ ] Chạy test validator, toàn bộ backend test và build.
- [ ] Khởi động lại backend rồi gửi lại file Quyết định 623; yêu cầu HTTP 200
  và mọi evidence trả về phải có pageNumber khớp nội dung trang tương ứng.

---

### Task 6: Neo bằng chứng bằng sourceId

**Files:**
- Create: `backend/CivicReel.API/Services/EvidenceSourceCatalog.cs`
- Modify: `backend/CivicReel.API/Services/IAnalysisResponseValidator.cs`
- Modify: `backend/CivicReel.API/Services/AnalysisResponseValidator.cs`
- Modify: `backend/CivicReel.API/Services/OpenRouterAnalysisService.cs`
- Modify: `backend/CivicReel.API/Services/DocumentAnalysisService.cs`
- Modify tests của ba service tương ứng.

**Behavior:**
- Catalog đánh mã từng dòng không trống trong `CleanedText` theo dạng
  `P{page}-L{line}`.
- OpenRouter trả evidence trung gian gồm `field`, `sourceId`, `reason`.
- `ValidateAiResponse` ánh xạ `sourceId` thành `EvidenceItem` có trang và quote
  do backend lấy nguyên văn.
- `Validate` hiện tại tiếp tục kiểm tra dữ liệu người dùng chỉnh sửa khi xác
  nhận.
- `AnalysisJson` và response frontend giữ cấu trúc cũ.

**TDD steps:**

- [ ] Viết test catalog tạo sourceId ổn định từ nhiều trang.
- [ ] Viết test OpenRouter schema/prompt dùng `sourceId` và không yêu cầu AI
  trả `pageNumber` hoặc `quote`.
- [ ] Viết test validator ánh xạ sourceId thành quote/page chính xác và từ
  chối sourceId không tồn tại.
- [ ] Viết test DocumentAnalysisService dùng `ValidateAiResponse`.
- [ ] Cài đặt tối thiểu, chạy từng nhóm test đỏ–xanh.
- [ ] Chạy toàn bộ backend test, build và thử lại `download.pdf`.
