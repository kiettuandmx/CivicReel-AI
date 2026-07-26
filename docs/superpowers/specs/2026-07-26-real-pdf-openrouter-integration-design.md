# CivicReel AI Real PDF and OpenRouter Integration Design

**Date:** 2026-07-26  
**Status:** Approved in conversation; awaiting review of the written spec

## 1. Purpose

Replace the frontend-only simulation with a real end-to-end analysis flow:

```text
PDF upload
→ server-side validation and storage
→ per-page PdfPig extraction
→ per-page C# technical cleaning
→ OpenRouter analysis
→ backend JSON validation
→ MySQL persistence
→ frontend editing
→ user confirmation
```

This increment ends when the user’s edited analysis is validated and saved as confirmed.

## 2. Scope

### Included

- Upload one real PDF from the React frontend.
- Validate PDF extension, MIME type, file size, structure, and page count.
- Store the original PDF on the backend file system.
- Extract text from every page with UglyToad.PdfPig.
- Preserve page boundaries and extraction warnings.
- Clean extracted text with a dedicated C# service.
- Send cleaned Vietnamese text to OpenRouter.
- Use `openai/gpt-oss-120b` as the configured model.
- Require a strict structured JSON response.
- Validate the AI response and its page evidence.
- Store document metadata, page text, AI JSON, and confirmed JSON in MySQL.
- Replace mock frontend analysis with backend data.
- Save the user-edited result separately from the original AI result.
- Add relevant backend and frontend tests.
- Provide MySQL through Docker Compose for development.

### Excluded

- OCR and scanned-PDF recognition.
- Translation to or from English.
- User accounts, authentication, and authorization.
- Document history screens.
- Background workers, queues, or polling.
- Retry API for failed analyses.
- Cloud object storage.
- Video scripts, storyboards, images, video, speech, music, sound effects, captions, transitions, rendering, FFmpeg, video workers, and audio workers.

## 3. Technology Decisions

- Backend: ASP.NET Core Web API targeting .NET 10.
- Database: MySQL in Docker for development.
- ORM: Entity Framework Core with `MySql.EntityFrameworkCore`.
- PDF extraction: `UglyToad.PdfPig`.
- AI gateway: OpenRouter chat completions API.
- Model: `openai/gpt-oss-120b`.
- JSON parsing and validation: `System.Text.Json`.
- File storage: backend-local configurable directory.
- Frontend: existing React and Vite application.

Implementation package versions should align on the .NET 10 generation:

- `MySql.EntityFrameworkCore` 10.0.7.
- `Microsoft.EntityFrameworkCore.Design` 10.0.7.
- `PdfPig` 0.1.14 (the NuGet package; its C# namespaces remain `UglyToad.PdfPig`).

## 4. Processing Architecture

The API follows:

```text
Controller
→ DocumentAnalysisService
   → FileStorageService
   → PdfTextExtractionService
   → PdfTextCleaningService
   → OpenRouterAnalysisService
   → DocumentRepository
→ CivicReelDbContext
→ MySQL
```

### `DocumentsController`

- Accepts the uploaded file.
- Delegates business logic to the orchestrator.
- Converts known failures to HTTP responses.
- Does not parse PDFs, call OpenRouter, or write database records directly.

### `IDocumentAnalysisService`

- Coordinates the complete synchronous workflow.
- Owns stage ordering and cleanup decisions.
- Produces the response returned to the frontend.

### `IFileStorageService`

- Saves the PDF under a generated GUID filename.
- Preserves the original filename as metadata only.
- Prevents path traversal and name collisions.
- Deletes a newly saved file when persistence fails before a document record exists.

### `IPdfTextExtractionService`

- Opens the PDF with PdfPig.
- Reads pages in their original order.
- Returns one extraction result per page.
- Records `Success`, `Empty`, or `Failed` plus an optional warning.
- Does not perform OCR.

### `IPdfTextCleaningService`

- Normalizes Unicode and newline characters.
- Removes invalid control characters and excess whitespace.
- Removes excessive blank lines.
- Detects repeated headers and footers conservatively.
- Preserves titles, lists, agency names, dates, figures, regulations, and official wording.
- Cleans each page independently while retaining page numbers.

### `IOpenRouterAnalysisService`

- Builds the numbered-page prompt from cleaned page text.
- Sends Vietnamese content directly to OpenRouter.
- Requests strict JSON Schema output.
- Deserializes the response.
- Does not expose the API key outside the backend.

### `IDocumentRepository`

- Persists document and page entities.
- Retrieves a document for confirmation.
- Saves the confirmed JSON and status.

## 5. Synchronous Data Flow

The analysis endpoint completes all processing in one HTTP request:

1. Receive `multipart/form-data`.
2. Validate presence, `.pdf` extension, compatible MIME type, and 20 MB limit.
3. Open the PDF with PdfPig.
4. Reject encrypted, malformed, textless, or over-50-page files.
5. Save the file under a GUID filename.
6. Extract `RawText` for every page.
7. Produce `CleanedText` for every page.
8. Save the document and its page rows with `Processing` status.
9. Build a temporary page-marked string in memory:

   ```text
   --- PAGE 1 ---
   Cleaned page 1

   --- PAGE 2 ---
   Cleaned page 2
   ```

10. Call OpenRouter.
11. Validate response structure, allowed evidence fields, page numbers, and quotes.
12. Save the original response as `AnalysisJson`.
13. Set document status to `Analyzed`.
14. Return the document ID and analysis DTO to the frontend.

The frontend displays a real waiting state while the request remains active. There is no worker, queue, or polling API.

## 6. Database Design

The first version uses two application tables.

### `Documents`

| Column | Purpose |
|---|---|
| `Id` | GUID document identifier |
| `OriginalFileName` | User-supplied filename for display |
| `StoredFileName` | Generated physical filename |
| `ContentType` | Uploaded MIME type |
| `FileSize` | File size in bytes |
| `PageCount` | Parsed PDF page count |
| `Status` | `Processing`, `Analyzed`, `Confirmed`, or `Failed` |
| `AnalysisJson` | Immutable original AI result |
| `ConfirmedAnalysisJson` | User-edited confirmed result |
| `ErrorMessage` | Short diagnostic message for a failed analysis |
| `CreatedAt` | UTC creation time |
| `AnalyzedAt` | UTC analysis completion time |
| `ConfirmedAt` | UTC user confirmation time |

### `DocumentPages`

| Column | Purpose |
|---|---|
| `Id` | GUID page-row identifier |
| `DocumentId` | Foreign key to `Documents` |
| `PageNumber` | One-based PDF page number |
| `RawText` | Original PdfPig extraction |
| `CleanedText` | C#-cleaned page text |
| `ExtractionStatus` | `Success`, `Empty`, or `Failed` |
| `Warning` | Optional page extraction warning |

The database has a unique index on `(DocumentId, PageNumber)`.

`RawText` and `CleanedText` are stored only per page. The system does not persist duplicate document-wide concatenations. `AnalysisJson` and `ConfirmedAnalysisJson` use `LONGTEXT`; the backend validates them with `System.Text.Json`.

The physical PDF is not stored as a database blob.

## 7. AI Response Contract

OpenRouter must return:

```json
{
  "topic": "Chủ đề tuyên truyền",
  "objective": "Mục tiêu tuyên truyền",
  "primaryAudience": "Đối tượng chính",
  "secondaryAudience": "Đối tượng phụ",
  "coreMessage": "Thông điệp cốt lõi",
  "callToAction": "Lời kêu gọi hành động",
  "mandatoryInformation": [
    "Thông tin bắt buộc giữ nguyên"
  ],
  "unclearOrMissingInformation": [
    "Thông tin chưa rõ hoặc còn thiếu"
  ],
  "evidence": [
    {
      "field": "coreMessage",
      "pageNumber": 3,
      "quote": "Đoạn trích nguyên văn tiếng Việt",
      "reason": "Lý do đoạn này hỗ trợ kết quả phân tích"
    }
  ]
}
```

### AI rules

- Analyze Vietnamese directly and respond in Vietnamese.
- Do not translate the source document.
- Preserve official names, dates, figures, regulations, and mandatory information.
- Treat audiences as AI suggestions, not final truth.
- Use exact source wording for evidence quotes.
- Do not invent page numbers or evidence.
- Use low randomness for stable extraction.

### Backend validation

- Every required top-level property must be present.
- Arrays must not be `null`.
- Evidence `field` must match an approved analysis field.
- `pageNumber` must exist in the uploaded document.
- `quote` and `reason` must be non-empty.
- The quoted text must be found in the corresponding page’s `RawText` or normalized `CleanedText`.
- Invalid structured output causes the analysis request to fail; it is not silently accepted.

The original validated result is serialized into `AnalysisJson`.

## 8. API Design

### Analyze a document

```http
POST /api/documents/analyze
Content-Type: multipart/form-data
```

Form field:

```text
file: PDF
```

Successful response:

```json
{
  "documentId": "guid",
  "originalFileName": "tuyen-truyen.pdf",
  "pageCount": 12,
  "analysis": {
    "topic": "...",
    "objective": "...",
    "primaryAudience": "...",
    "secondaryAudience": "...",
    "coreMessage": "...",
    "callToAction": "...",
    "mandatoryInformation": [],
    "unclearOrMissingInformation": [],
    "evidence": []
  }
}
```

### Confirm an edited analysis

```http
PUT /api/documents/{id}/confirmation
Content-Type: application/json
```

The body uses the same analysis shape. Evidence remains linked to allowed fields and valid pages.

Successful response:

```json
{
  "documentId": "guid",
  "status": "Confirmed",
  "confirmedAt": "UTC timestamp"
}
```

Confirmation is allowed only when the document status is `Analyzed` or `Confirmed`.

## 9. Failure Handling

Use ASP.NET Core Problem Details with a stable machine-readable error code.

| HTTP status | Cases |
|---|---|
| `400` | Missing file, invalid extension/MIME, encrypted or malformed PDF |
| `413` | File exceeds 20 MB |
| `422` | No text layer, over 50 pages, invalid AI JSON or invalid evidence |
| `404` | Confirmation targets an unknown document |
| `409` | Confirmation targets a document not ready for confirmation |
| `502` | OpenRouter rejects the request or returns an upstream error |
| `504` | OpenRouter request times out |
| `500` | Unexpected storage or MySQL failure |

If PDF extraction and cleaning were saved but OpenRouter fails:

- Keep the PDF and page rows.
- Set status to `Failed`.
- Save a short non-secret error message.
- Do not create `AnalysisJson`.

If persistence fails before a document row exists:

- Delete the newly stored PDF.
- Return a server error.

API keys, connection strings, prompts containing document text, and full upstream responses must not be written to normal logs.

## 10. Configuration and Secrets

### `appsettings.json`

Contains non-secret values:

```json
{
  "OpenRouter": {
    "BaseUrl": "https://openrouter.ai/api/v1",
    "Model": "openai/gpt-oss-120b",
    "TimeoutSeconds": 120
  },
  "DocumentUpload": {
    "MaxFileSizeBytes": 20971520,
    "MaxPageCount": 50,
    "StoragePath": "storage/documents"
  }
}
```

### .NET User Secrets

Contains:

- `OpenRouter:ApiKey`
- `ConnectionStrings:CivicReelDb`

The OpenRouter key never enters the frontend, committed configuration, API response, or application log.

### Docker Compose

Development Docker Compose defines:

- MySQL database `civicreel_ai`.
- Host port `3306`.
- Persistent named volume.
- Health check.
- Credentials from a local `.env`.

Commit `.env.example`, not `.env`.

### CORS

Development CORS allows only the configured Vite development origin. Production CORS is not selected in this increment.

## 11. Frontend Changes

- Replace `createMockAnalysis()` with an API call.
- Send the selected `File` in `FormData`.
- Keep the real processing screen visible until the request resolves.
- Map the backend analysis DTO into editable React state.
- Display backend evidence and page numbers.
- Show Problem Details messages near the upload flow.
- Preserve the selected file after an analysis error so the user can retry.
- Send the edited analysis to the confirmation endpoint.
- Enter read-only confirmed state only after confirmation succeeds.
- Do not store or display the OpenRouter key.

## 12. Testing Strategy

### Backend tests

- File validation accepts valid PDFs and rejects invalid files.
- File-size and page-count limits are enforced.
- PdfPig extraction returns one result per page in order.
- Textless PDFs are rejected without OCR.
- Cleaning preserves dates, figures, agency names, and official wording.
- OpenRouter requests contain the configured model and strict JSON Schema.
- Valid, malformed, missing-field, invalid-page, invalid-quote, upstream-error, and timeout responses are covered.
- Original and confirmed JSON are stored separately.
- Confirmation rejects unknown, failed, or processing documents.
- Newly stored files are removed when initial persistence fails.

### Frontend tests

- Upload sends a `FormData` PDF request.
- The real waiting state remains until the request resolves.
- Backend analysis replaces mock content.
- Problem Details errors are shown.
- Confirmation sends edited data.
- Read-only confirmation appears only after the API succeeds.

### Final verification

Run:

```powershell
dotnet test
dotnet build
npm test
npm run lint
npm run build
```

Then run a development smoke test using:

- MySQL Docker container.
- A real PDF with a text layer.
- A real OpenRouter call.
- A confirmation update.

The smoke test output must not expose the API key or connection-string password.

## 13. Success Criteria

- A user can upload a real Vietnamese PDF with a text layer.
- PdfPig extracts and stores every page separately.
- Raw and cleaned text remain distinct.
- OpenRouter analyzes the cleaned content through `openai/gpt-oss-120b`.
- The backend rejects invalid AI JSON and invalid evidence.
- MySQL stores the document, pages, original analysis, and confirmed analysis.
- The frontend displays, edits, and confirms the real result.
- Failed requests show actionable errors without exposing secrets.
- No OCR, authentication, translation, media generation, or background worker is introduced.

## 14. References

- [OpenRouter structured outputs](https://openrouter.ai/docs/guides/features/structured-outputs)
- [OpenRouter models API](https://openrouter.ai/docs/guides/overview/models)
- [OpenRouter quickstart](https://openrouter.ai/docs/quickstart)
- [MySQL EF Core provider](https://www.nuget.org/packages/MySql.EntityFrameworkCore/)
- [PdfPig releases](https://github.com/UglyToad/PdfPig/releases)
