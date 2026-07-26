# CivicReel AI Real PDF and OpenRouter Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax (`- [ ]`) for tracking.

**Goal:** Replace the frontend simulation with a real, synchronous PDF analysis and confirmation flow backed by ASP.NET Core, PdfPig, OpenRouter, and MySQL.

**Architecture:** `DocumentsController` delegates to one `DocumentAnalysisService`. The orchestrator uses focused file-storage, PDF-extraction, text-cleaning, OpenRouter, validation, and repository services. EF Core persists document metadata, per-page raw/cleaned text, immutable AI JSON, and a separate confirmed JSON. React calls two backend endpoints and keeps the current three-step UI.

**Tech Stack:** .NET 10, ASP.NET Core Web API, EF Core, MySql.EntityFrameworkCore 10.0.7, PdfPig 0.1.14 (with `UglyToad.PdfPig` namespaces), System.Text.Json, xUnit, React 19, Vite 8, Vitest, Docker Compose, MySQL.

## Global Constraints

- Implement only upload, extraction, cleaning, analysis, review, edit, and confirmation.
- Do not add OCR, translation, authentication, history screens, queues, workers, retries, cloud storage, or any video/audio feature.
- Keep `RawText`, `CleanedText`, `AnalysisJson`, and `ConfirmedAnalysisJson` separate.
- Never place the OpenRouter API key or MySQL password in tracked source or frontend code.
- Use TDD for behavior: write one test, run it and observe the expected failure, then add the minimum implementation and rerun.
- Configuration/generated migration files do not need a failing unit test, but their behavior must be verified by build, migration, or smoke commands.
- The workspace is not a Git repository. The user previously approved working directly here. Do not initialize Git or run commit commands unless the user asks later.
- After every task, run its focused tests. At the end, run all backend and frontend checks.

## Planned File Map

```text
CivicReelAI/
├── .env.example
├── .gitignore
├── docker-compose.yml
├── backend/
│   ├── CivicReelAI.slnx
│   ├── CivicReel.API/
│   │   ├── Configuration/
│   │   ├── Controllers/DocumentsController.cs
│   │   ├── Data/CivicReelDbContext.cs
│   │   ├── Data/Migrations/
│   │   ├── DTOs/
│   │   ├── Exceptions/
│   │   ├── Models/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   └── Program.cs
│   └── CivicReel.API.Tests/
│       ├── Controllers/
│       ├── Services/
│       ├── TestSupport/
│       └── CivicReel.API.Tests.csproj
└── frontend/
    ├── .env.example
    └── src/
        ├── api/documentsApi.js
        ├── api/documentsApi.test.js
        ├── App.jsx
        ├── App.test.jsx
        ├── steps/ProcessingStep.jsx
        └── steps/ReviewStep.jsx
```

## Task 1: Establish the backend solution, dependencies, and test harness

**Files:**

- Modify: `backend/CivicReelAI.slnx`
- Modify: `backend/CivicReel.API/CivicReel.API.csproj`
- Create: `backend/CivicReel.API.Tests/CivicReel.API.Tests.csproj`
- Create: `backend/CivicReel.API.Tests/SmokeTests.cs`
- Delete: `backend/CivicReel.API/WeatherForecast.cs`
- Delete: `backend/CivicReel.API/Controllers/WeatherForecastController.cs`

- [ ] Create the xUnit project and add both projects to the solution.

```powershell
dotnet new xunit -n CivicReel.API.Tests -o CivicReel.API.Tests
dotnet sln CivicReelAI.slnx add CivicReel.API/CivicReel.API.csproj
dotnet sln CivicReelAI.slnx add CivicReel.API.Tests/CivicReel.API.Tests.csproj
dotnet add CivicReel.API.Tests/CivicReel.API.Tests.csproj reference CivicReel.API/CivicReel.API.csproj
```

- [ ] Add runtime and design packages.

```powershell
dotnet add CivicReel.API/CivicReel.API.csproj package MySql.EntityFrameworkCore --version 10.0.7
dotnet add CivicReel.API/CivicReel.API.csproj package Microsoft.EntityFrameworkCore.Design --version 10.0.7
dotnet add CivicReel.API/CivicReel.API.csproj package PdfPig --version 0.1.14
dotnet add CivicReel.API.Tests/CivicReel.API.Tests.csproj package Microsoft.AspNetCore.Mvc.Testing --version 10.0.7
```

- [ ] Replace the generated test with a smoke test that references the API assembly.

```csharp
namespace CivicReel.API.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApiAssembly_IsLoadable()
    {
        Assert.NotNull(typeof(Program).Assembly);
    }
}
```

- [ ] Add `public partial class Program;` after the top-level statements in `Program.cs`, remove WeatherForecast files, and run:

```powershell
dotnet test CivicReelAI.slnx
```

Expected: one passing backend smoke test and no “Unable to find a project to restore” warning.

## Task 2: Add MySQL persistence model and development infrastructure

**Files:**

- Create: `.env.example`
- Create: `.gitignore`
- Create: `docker-compose.yml`
- Create: `backend/CivicReel.API/Models/Document.cs`
- Create: `backend/CivicReel.API/Models/DocumentPage.cs`
- Create: `backend/CivicReel.API/Models/DocumentStatus.cs`
- Create: `backend/CivicReel.API/Models/PageExtractionStatus.cs`
- Create: `backend/CivicReel.API/Data/CivicReelDbContext.cs`
- Create (generated): `backend/CivicReel.API/Data/Migrations/*_InitialCreate.cs`
- Create (generated): `backend/CivicReel.API/Data/Migrations/CivicReelDbContextModelSnapshot.cs`
- Modify: `backend/CivicReel.API/Program.cs`
- Modify: `backend/CivicReel.API/appsettings.json`
- Test: `backend/CivicReel.API.Tests/Data/CivicReelDbContextTests.cs`

- [ ] Write a failing model test proving EF config defines one unique composite index for `(DocumentId, PageNumber)`. The real constraint will also be verified against MySQL in Task 11.

```csharp
[Fact]
public void Model_HasUniqueDocumentPageNumberIndex()
{
    using var db = TestDbContextFactory.CreateWithoutDatabase();
    var index = db.Model.FindEntityType(typeof(DocumentPage))!
        .GetIndexes()
        .Single(item => item.Properties.Select(property => property.Name)
            .SequenceEqual([nameof(DocumentPage.DocumentId), nameof(DocumentPage.PageNumber)]));

    Assert.True(index.IsUnique);
}
```

- [ ] Run the test and observe failure because the model/context does not exist.
- [ ] Implement the two entities and configure:

```csharp
builder.Entity<DocumentPage>()
    .HasIndex(page => new { page.DocumentId, page.PageNumber })
    .IsUnique();

builder.Entity<Document>()
    .Property(document => document.AnalysisJson)
    .HasColumnType("longtext");

builder.Entity<Document>()
    .Property(document => document.ConfirmedAnalysisJson)
    .HasColumnType("longtext");
```

- [ ] Keep status transitions explicit: `Processing`, `Analyzed`, `Confirmed`, `Failed`; page extraction status is `Success`, `Empty`, or `Failed`.
- [ ] Register `CivicReelDbContext` with `UseMySQL`.
- [ ] Add non-secret defaults to `appsettings.json`; keep the connection string out of this file.
- [ ] Add Compose configuration:

```yaml
services:
  mysql:
    image: mysql:8.4
    environment:
      MYSQL_DATABASE: civicreel_ai
      MYSQL_USER: ${MYSQL_USER}
      MYSQL_PASSWORD: ${MYSQL_PASSWORD}
      MYSQL_ROOT_PASSWORD: ${MYSQL_ROOT_PASSWORD}
    ports:
      - "3306:3306"
    volumes:
      - civicreel_mysql_data:/var/lib/mysql
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost"]
      interval: 5s
      timeout: 5s
      retries: 20

volumes:
  civicreel_mysql_data:
```

- [ ] Ignore `.env`, backend storage, `bin`, `obj`, frontend `node_modules`, and `dist`. Commit only `.env.example`.
- [ ] Generate the migration:

```powershell
dotnet ef migrations add InitialCreate --project CivicReel.API --output-dir Data/Migrations
dotnet test CivicReelAI.slnx
```

## Task 3: Validate and store uploaded PDF files

**Files:**

- Create: `backend/CivicReel.API/Configuration/DocumentUploadOptions.cs`
- Create: `backend/CivicReel.API/Exceptions/AppException.cs`
- Create: `backend/CivicReel.API/Services/IFileStorageService.cs`
- Create: `backend/CivicReel.API/Services/FileStorageService.cs`
- Modify: `backend/CivicReel.API/appsettings.json`
- Test: `backend/CivicReel.API.Tests/Services/FileStorageServiceTests.cs`

- [ ] Write failing tests proving that storage:

  - rejects missing files with code `file_required`;
  - rejects a non-`.pdf` extension with `invalid_pdf`;
  - rejects incompatible MIME with `invalid_pdf`;
  - rejects more than 20 MB with status 413 and `file_too_large`;
  - saves a valid file under a GUID filename and preserves its original filename only as metadata;
  - deletes the exact stored file when cleanup is requested.

- [ ] Run the focused tests and observe the missing service failure.
- [ ] Implement this interface:

```csharp
public interface IFileStorageService
{
    Task<StoredFile> SavePdfAsync(IFormFile file, CancellationToken cancellationToken);
    Task DeleteIfExistsAsync(string storedFileName, CancellationToken cancellationToken);
    string GetAbsolutePath(string storedFileName);
}
```

- [ ] Resolve the configured relative path against `IHostEnvironment.ContentRootPath`, use `Path.GetFullPath`, and reject any resolved path outside the configured storage root.
- [ ] Save as `${Guid.NewGuid():N}.pdf`; never expose the storage directory with static-file middleware.
- [ ] Register and configure the service, then run:

```powershell
dotnet test CivicReelAI.slnx --filter FileStorageServiceTests
```

## Task 4: Extract and clean text page by page

**Files:**

- Create: `backend/CivicReel.API/Services/IPdfTextExtractionService.cs`
- Create: `backend/CivicReel.API/Services/PdfTextExtractionService.cs`
- Create: `backend/CivicReel.API/Services/IPdfTextCleaningService.cs`
- Create: `backend/CivicReel.API/Services/PdfTextCleaningService.cs`
- Create: `backend/CivicReel.API/DTOs/PdfPageText.cs`
- Test: `backend/CivicReel.API.Tests/TestSupport/PdfFixtureFactory.cs`
- Test: `backend/CivicReel.API.Tests/Services/PdfTextExtractionServiceTests.cs`
- Test: `backend/CivicReel.API.Tests/Services/PdfTextCleaningServiceTests.cs`

- [ ] Write a failing extraction test with a generated two-page PDF and literal expectations:

```csharp
var pages = service.Extract(path);
Assert.Collection(
    pages,
    page => { Assert.Equal(1, page.PageNumber); Assert.Contains("Trang một", page.RawText); },
    page => { Assert.Equal(2, page.PageNumber); Assert.Contains("Trang hai", page.RawText); });
```

- [ ] Add failing tests for malformed/encrypted PDFs, more than 50 pages, and a document with no usable text. Expected app codes are `invalid_pdf`, `too_many_pages`, and `pdf_has_no_text`.
- [ ] Implement PdfPig extraction without concatenating pages. Preserve an `Empty`/`Failed` status and short warning per page.
- [ ] Write failing cleaning tests proving Unicode/newline/whitespace normalization while preserving agency names, dates, numbers, regulations, headings, and lists.
- [ ] Implement conservative technical cleaning. Repeated header/footer detection may remove a line only when it appears on multiple pages and the original raw text remains stored.
- [ ] Run:

```powershell
dotnet test CivicReelAI.slnx --filter "PdfTextExtractionServiceTests|PdfTextCleaningServiceTests"
```

## Task 5: Define and validate the AI analysis contract

**Files:**

- Create: `backend/CivicReel.API/DTOs/Analysis/DocumentAnalysisResult.cs`
- Create: `backend/CivicReel.API/DTOs/Analysis/EvidenceItem.cs`
- Create: `backend/CivicReel.API/Services/IAnalysisResponseValidator.cs`
- Create: `backend/CivicReel.API/Services/AnalysisResponseValidator.cs`
- Test: `backend/CivicReel.API.Tests/Services/AnalysisResponseValidatorTests.cs`

- [ ] Define the camel-case contract:

```csharp
public sealed record DocumentAnalysisResult(
    string Topic,
    string Objective,
    string PrimaryAudience,
    string SecondaryAudience,
    string CoreMessage,
    string CallToAction,
    IReadOnlyList<string> MandatoryInformation,
    IReadOnlyList<string> UnclearOrMissingInformation,
    IReadOnlyList<EvidenceItem> Evidence);

public sealed record EvidenceItem(
    string Field,
    int PageNumber,
    string Quote,
    string Reason);
```

- [ ] Write failing tests for malformed JSON, missing required properties, blank required strings, an unknown evidence field, out-of-range pages, and a quote absent from that page's cleaned text.
- [ ] Allow only these evidence fields: `topic`, `objective`, `primaryAudience`, `secondaryAudience`, `coreMessage`, `callToAction`, `mandatoryInformation`, `unclearOrMissingInformation`.
- [ ] Normalize whitespace only for quote matching; keep the exact AI quote in the DTO.
- [ ] Return the parsed result plus canonical camel-case JSON from the validator.
- [ ] Run:

```powershell
dotnet test CivicReelAI.slnx --filter AnalysisResponseValidatorTests
```

## Task 6: Call OpenRouter with strict structured output

**Files:**

- Create: `backend/CivicReel.API/Configuration/OpenRouterOptions.cs`
- Create: `backend/CivicReel.API/Services/IOpenRouterAnalysisService.cs`
- Create: `backend/CivicReel.API/Services/OpenRouterAnalysisService.cs`
- Modify: `backend/CivicReel.API/appsettings.json`
- Modify: `backend/CivicReel.API/Program.cs`
- Test: `backend/CivicReel.API.Tests/Services/OpenRouterAnalysisServiceTests.cs`
- Test: `backend/CivicReel.API.Tests/TestSupport/RecordingHttpMessageHandler.cs`

- [ ] Write a failing test that captures the HTTP request and checks observable contract behavior: bearer key, configured model, temperature, page markers, strict JSON schema, and `provider.require_parameters = true`.
- [ ] Build AI input only in memory:

```text
--- PAGE 1 ---
<cleaned page 1>

--- PAGE 2 ---
<cleaned page 2>
```

- [ ] Send to `POST https://openrouter.ai/api/v1/chat/completions` with model `openai/gpt-oss-120b`, low temperature, Vietnamese instructions, and `response_format.type = json_schema`.
- [ ] Add tests for a normal `choices[0].message.content`, an upstream non-success response (`openrouter_error`, 502), malformed response (`invalid_ai_response`, 422), and timeout (`openrouter_timeout`, 504).
- [ ] Read `OpenRouter:ApiKey` only from backend configuration. Configure:

```powershell
dotnet user-secrets init --project CivicReel.API
dotnet user-secrets set "OpenRouter:ApiKey" "YOUR_LOCAL_KEY" --project CivicReel.API
```

Do not run the second command on the user's behalf because the real key is private.

- [ ] Run:

```powershell
dotnet test CivicReelAI.slnx --filter OpenRouterAnalysisServiceTests
```

## Task 7: Orchestrate analysis and persistence

**Files:**

- Create: `backend/CivicReel.API/Repositories/IDocumentRepository.cs`
- Create: `backend/CivicReel.API/Repositories/DocumentRepository.cs`
- Create: `backend/CivicReel.API/Services/IDocumentAnalysisService.cs`
- Create: `backend/CivicReel.API/Services/DocumentAnalysisService.cs`
- Create: `backend/CivicReel.API/DTOs/AnalyzeDocumentResponse.cs`
- Create: `backend/CivicReel.API/DTOs/ConfirmAnalysisRequest.cs`
- Create: `backend/CivicReel.API/DTOs/ConfirmAnalysisResponse.cs`
- Test: `backend/CivicReel.API.Tests/Services/DocumentAnalysisServiceTests.cs`

- [ ] Write a failing happy-path test proving:

  - one document and all pages are saved before the AI call;
  - raw and cleaned page text remain distinct;
  - successful AI JSON is saved to `AnalysisJson`;
  - `ConfirmedAnalysisJson` stays null;
  - status becomes `Analyzed`.

- [ ] Implement `AnalyzeAsync(IFormFile, CancellationToken)` in this exact order: validate/store, extract, clean, create `Processing` record/pages, call OpenRouter, validate JSON/evidence, save AI JSON, return response.
- [ ] Write a failing AI-error test and implement: retain file and pages, set `Failed`, store only a short non-secret `ErrorMessage`, leave `AnalysisJson` null.
- [ ] Write a failing initial-persistence-error test and implement: delete the newly stored file if no document record could be created.
- [ ] Write confirmation tests:

  - unknown document returns 404 `document_not_found`;
  - only `Analyzed` or `Confirmed` may be confirmed;
  - edited JSON is stored only in `ConfirmedAnalysisJson`;
  - original `AnalysisJson` is unchanged;
  - status and `ConfirmedAt` are updated.

- [ ] Implement confirmation using the same analysis/evidence validator against stored page text.
- [ ] Run:

```powershell
dotnet test CivicReelAI.slnx --filter DocumentAnalysisServiceTests
```

## Task 8: Expose API endpoints, ProblemDetails, and development CORS

**Files:**

- Create: `backend/CivicReel.API/Controllers/DocumentsController.cs`
- Create: `backend/CivicReel.API/Exceptions/AppExceptionHandler.cs`
- Modify: `backend/CivicReel.API/Program.cs`
- Modify: `backend/CivicReel.API/CivicReel.API.http`
- Test: `backend/CivicReel.API.Tests/Controllers/DocumentsControllerTests.cs`

- [ ] Write failing controller tests for:

```http
POST /api/documents/analyze
Content-Type: multipart/form-data; boundary=...

file=<PDF>
```

Success body:

```json
{
  "documentId": "5fc2de8c-c6d1-4e53-9c04-a40847595f20",
  "originalFileName": "notice.pdf",
  "pageCount": 2,
  "analysis": {}
}
```

- [ ] Add `PUT /api/documents/{id}/confirmation` with the analysis object as its request body.
- [ ] Map `AppException` to RFC ProblemDetails with a stable `code` extension. Map unhandled failures to status 500 without stack traces or secrets.
- [ ] Configure `FormOptions.MultipartBodyLengthLimit` consistently with the 20 MB application limit.
- [ ] Add development-only CORS for `http://localhost:5173`.
- [ ] Register all services with simple scoped/singleton lifetimes appropriate to their dependencies.
- [ ] Run:

```powershell
dotnet test CivicReelAI.slnx --filter DocumentsControllerTests
dotnet build CivicReelAI.slnx
```

## Task 9: Replace frontend mock analysis with the real upload API

**Files:**

- Create: `frontend/.env.example`
- Create: `frontend/src/api/documentsApi.js`
- Create: `frontend/src/api/documentsApi.test.js`
- Modify: `frontend/src/App.jsx`
- Modify: `frontend/src/App.test.jsx`
- Modify: `frontend/src/steps/ProcessingStep.jsx`
- Modify: `frontend/src/steps/ProcessingStep.test.jsx`

- [ ] Write a failing API client test proving that `analyzeDocument(file)` sends `FormData` under key `file` and does not manually set multipart `Content-Type`.
- [ ] Implement:

```javascript
export async function analyzeDocument(file) {
  const body = new FormData()
  body.append('file', file)
  return request('/api/documents/analyze', { method: 'POST', body })
}
```

- [ ] Parse ProblemDetails and expose its Vietnamese-friendly message while retaining the stable backend `code`.
- [ ] Write a failing App test: selecting a valid PDF and continuing shows the processing step until the pending request resolves, then renders the returned analysis and evidence.
- [ ] Replace `createMockAnalysis()` as runtime state with an empty analysis shape. Keep mock fixtures only in tests if useful.
- [ ] On upload failure, return to a usable upload state and show the backend message; do not simulate progress or success.
- [ ] Configure `VITE_API_BASE_URL=http://localhost:5289` in `.env.example`.
- [ ] Run:

```powershell
npm test -- src/api/documentsApi.test.js src/App.test.jsx src/steps/ProcessingStep.test.jsx
```

## Task 10: Persist user confirmation from the frontend

**Files:**

- Modify: `frontend/src/api/documentsApi.js`
- Modify: `frontend/src/api/documentsApi.test.js`
- Modify: `frontend/src/App.jsx`
- Modify: `frontend/src/App.test.jsx`
- Modify: `frontend/src/steps/ReviewStep.jsx`
- Modify: `frontend/src/steps/ReviewStep.test.jsx`
- Modify: `frontend/src/components/ActionButtons.jsx`

- [ ] Write a failing API test proving `confirmAnalysis(documentId, analysis)` sends JSON to `/api/documents/{id}/confirmation`.
- [ ] Write a failing UI test proving the screen becomes read-only only after the confirmation request succeeds.
- [ ] While confirmation is pending, disable duplicate submission and show a clear pending label.
- [ ] On failure, preserve all edits, keep the form editable, and show the ProblemDetails message.
- [ ] Remove “edit again” behavior after successful confirmation because the agreed endpoint marks the saved result final for this screen.
- [ ] Run:

```powershell
npm test -- src/api/documentsApi.test.js src/App.test.jsx src/steps/ReviewStep.test.jsx
```

## Task 11: Configure local secrets, migrate MySQL, and verify end to end

**Files:**

- Modify only if defects are found: files introduced in Tasks 1–10
- Do not create or commit: `.env`
- Do not write the OpenRouter key into any workspace file

- [ ] Ask the user to create root `.env` from `.env.example` and enter local MySQL passwords.
- [ ] Ask the user to set secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:CivicReelDb" "Server=localhost;Port=3306;Database=civicreel_ai;User=civicreel;Password=YOUR_PASSWORD" --project backend/CivicReel.API
dotnet user-secrets set "OpenRouter:ApiKey" "YOUR_OPENROUTER_KEY" --project backend/CivicReel.API
```

- [ ] Start and verify MySQL:

```powershell
docker compose up -d mysql
docker compose ps
dotnet ef database update --project backend/CivicReel.API
```

- [ ] Run every automated check:

```powershell
dotnet test backend/CivicReelAI.slnx
dotnet build backend/CivicReelAI.slnx
npm test -- --run
npm run lint
npm run build
```

- [ ] Start both applications:

```powershell
dotnet run --project backend/CivicReel.API
npm run dev --prefix frontend
```

- [ ] Smoke-test one real Vietnamese text-layer PDF: verify page count, editable analysis, evidence page/quote, original AI JSON, separate confirmed JSON, and final `Confirmed` status.
- [ ] Smoke-test one scan-only PDF and verify a 422 `pdf_has_no_text` response without OCR.
- [ ] Confirm the workspace contains no `.env`, API key, password, public PDF route, OCR package, worker, authentication, or video/audio code.

## Plan Review Checklist

- [x] Every requirement in the approved spec maps to a task.
- [x] Backend and frontend contracts use the same camel-case analysis shape.
- [x] Limits are consistent: PDF only, 20 MB, 50 pages, text layer required.
- [x] AI and confirmed JSON are stored separately.
- [x] Page boundaries, raw text, cleaned text, statuses, and warnings remain traceable.
- [x] Error status/code mapping and OpenRouter failures are covered.
- [x] No out-of-scope feature is included.
- [x] No secret value is included.
- [x] No unresolved placeholder exists except explicit user-entered secret examples.
- [x] Verification covers focused tests, full builds, MySQL migration, and real smoke tests.
